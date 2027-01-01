using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2_WineFox.Powers;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace STS2_WineFox.Nodes
{
    [RegisterNodeAttachment(typeof(NCreature), AttachmentId,
        NodeName = NodeName,
        DuplicatePolicy = NodeAttachmentDuplicatePolicy.ReuseExistingByName,
        SetupTiming = NodeAttachmentSetupTiming.AfterAdd)]
    public partial class NArcaneStasisVfx : Node2D
    {
        public const string AttachmentId = "winefox_arcane_stasis_vfx";
        public const string NodeName = "WineFoxArcaneStasisVfx";
        internal static bool DebugForcePreview { get; set; }

        private const float EnterDuration = 0.52f;
        private const float ExitDuration = 0.68f;
        private const int DiskRingCount = 7;
        private const int VortexArcCount = 16;
        private const int ShardCount = 24;
        private const int LightningCount = 3;
        private const int CrackSiteCount = 28;

        private readonly struct DiskRingSpec
        {
            public readonly float RadiusScale;
            public readonly float TiltY;
            public readonly float Roll;
            public readonly float Speed;
            public readonly float Phase;
            public readonly float Sweep;
            public readonly float Width;
            public readonly float Alpha;

            public DiskRingSpec(float radiusScale, float tiltY, float roll, float speed, float phase, float sweep, float width, float alpha)
            {
                RadiusScale = radiusScale;
                TiltY = tiltY;
                Roll = roll;
                Speed = speed;
                Phase = phase;
                Sweep = sweep;
                Width = width;
                Alpha = alpha;
            }
        }

        private readonly struct VortexArcSpec
        {
            public readonly float RadiusScale;
            public readonly float TiltX;
            public readonly float TiltY;
            public readonly float Roll;
            public readonly float Speed;
            public readonly float Phase;
            public readonly float Sweep;
            public readonly float Width;
            public readonly float Alpha;

            public VortexArcSpec(float radiusScale, float tiltX, float tiltY, float roll, float speed, float phase, float sweep, float width, float alpha)
            {
                RadiusScale = radiusScale;
                TiltX = tiltX;
                TiltY = tiltY;
                Roll = roll;
                Speed = speed;
                Phase = phase;
                Sweep = sweep;
                Width = width;
                Alpha = alpha;
            }
        }

        private readonly struct ShardSpec
        {
            public readonly float RadiusScale;
            public readonly float TiltX;
            public readonly float Roll;
            public readonly float Speed;
            public readonly float Phase;
            public readonly float Size;
            public readonly float Aspect;
            public readonly float SpinSpeed;
            public readonly float SpinPhase;
            public readonly bool Bright;

            public ShardSpec(float radiusScale, float tiltX, float roll, float speed, float phase, float size, float aspect, float spinSpeed, float spinPhase, bool bright)
            {
                RadiusScale = radiusScale;
                TiltX = tiltX;
                Roll = roll;
                Speed = speed;
                Phase = phase;
                Size = size;
                Aspect = aspect;
                SpinSpeed = spinSpeed;
                SpinPhase = spinPhase;
                Bright = bright;
            }
        }

        private readonly struct CrackSite
        {
            public readonly Vector2 Dir;
            public readonly float Dist;
            public readonly float Angle;
            public readonly float Length;
            public readonly float Threshold;

            public CrackSite(Vector2 dir, float dist, float angle, float length, float threshold)
            {
                Dir = dir;
                Dist = dist;
                Angle = angle;
                Length = length;
                Threshold = threshold;
            }
        }

        private sealed class StasisRenderState
        {
            public float Radius = 90f;
            public float Elapsed;
            public float EnterProgress;
            public float ExitProgress;
            public float Visibility;
            public bool IsExiting;
            public DiskRingSpec[] DiskRings = [];
            public VortexArcSpec[] VortexArcs = [];
            public ShardSpec[] Shards = [];
            public CrackSite[] Cracks = [];
        }

        private NCreature? _creatureNode;
        private SingularityLayerNode? _backLayer;
        private SingularityLayerNode? _frontLayer;
        private readonly StasisRenderState _state = new();

        private bool _wasActive;
        private bool _specsInitialized;
        private float _sparkTimer;

        public override void _Ready()
        {
            if (GetParent() is not NCreature creature)
            {
                SetProcess(false);
                return;
            }

            _creatureNode = creature;
        }

        public override void _ExitTree()
        {
            if (_backLayer != null && IsInstanceValid(_backLayer))
                _backLayer.QueueFreeSafely();
            if (_frontLayer != null && IsInstanceValid(_frontLayer))
                _frontLayer.QueueFreeSafely();
            _backLayer = null;
            _frontLayer = null;
        }

        private void EnsureSpecsInitialized()
        {
            if (_specsInitialized)
                return;

            _specsInitialized = true;
            var rng = new RandomNumberGenerator();
            rng.Randomize();

            var diskRings = new DiskRingSpec[DiskRingCount];
            for (var i = 0; i < DiskRingCount; i++)
            {
                var t = (float)i / Math.Max(1, DiskRingCount - 1);
                diskRings[i] = new DiskRingSpec(
                    radiusScale: Mathf.Lerp(1.12f, 1.88f, t) + rng.RandfRange(-0.04f, 0.04f),
                    tiltY: Mathf.Lerp(0.24f, 0.36f, t) + rng.RandfRange(-0.03f, 0.03f),
                    roll: -0.22f + rng.RandfRange(-0.08f, 0.08f),
                    speed: (i % 2 == 0 ? 1f : -0.82f) * rng.RandfRange(1.45f, 2.65f),
                    phase: rng.RandfRange(0f, Mathf.Tau),
                    sweep: rng.RandfRange(2.1f, 4.4f),
                    width: i < 2 ? rng.RandfRange(2.1f, 2.8f) : rng.RandfRange(1.15f, 1.9f),
                    alpha: Mathf.Lerp(0.95f, 0.56f, t));
            }

            var vortexArcs = new VortexArcSpec[VortexArcCount];
            for (var i = 0; i < VortexArcCount; i++)
            {
                var layer = (float)i / VortexArcCount;
                vortexArcs[i] = new VortexArcSpec(
                    radiusScale: Mathf.Lerp(1.22f, 2.38f, layer) + rng.RandfRange(-0.06f, 0.06f),
                    tiltX: rng.RandfRange(0.28f, 1.24f),
                    tiltY: rng.RandfRange(-0.65f, 0.65f),
                    roll: rng.RandfRange(-0.85f, 0.85f),
                    speed: (i % 3 == 0 ? -1f : 1f) * rng.RandfRange(0.95f, 2.35f),
                    phase: rng.RandfRange(0f, Mathf.Tau),
                    sweep: rng.RandfRange(0.95f, 2.35f),
                    width: rng.RandfRange(1.05f, 2.25f),
                    alpha: Mathf.Lerp(0.86f, 0.42f, layer));
            }

            var shards = new ShardSpec[ShardCount];
            for (var i = 0; i < ShardCount; i++)
            {
                var layer = (float)i / ShardCount;
                shards[i] = new ShardSpec(
                    radiusScale: Mathf.Lerp(1.30f, 2.55f, layer) + rng.RandfRange(-0.10f, 0.10f),
                    tiltX: rng.RandfRange(0.22f, 1.18f),
                    roll: rng.RandfRange(-0.95f, 0.95f),
                    speed: (i % 2 == 0 ? 1f : -0.75f) * rng.RandfRange(0.32f, 0.92f),
                    phase: Mathf.Tau * i / ShardCount + rng.RandfRange(-0.2f, 0.2f),
                    size: rng.RandfRange(5.5f, 13.5f),
                    aspect: rng.RandfRange(0.28f, 0.56f),
                    spinSpeed: rng.RandfRange(-2.2f, 2.2f),
                    spinPhase: rng.RandfRange(0f, Mathf.Tau),
                    bright: i % 3 == 0);
            }

            var cracks = new CrackSite[CrackSiteCount];
            for (var i = 0; i < CrackSiteCount; i++)
            {
                var ang = Mathf.Tau * i / CrackSiteCount + rng.RandfRange(-0.14f, 0.14f);
                var dist = Mathf.Sqrt(rng.RandfRange(0.04f, 0.92f));
                cracks[i] = new CrackSite(
                    dir: new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)),
                    dist: dist,
                    angle: rng.RandfRange(0f, Mathf.Tau),
                    length: rng.RandfRange(0.16f, 0.42f),
                    threshold: rng.RandfRange(0f, 0.36f));
            }

            _state.DiskRings = diskRings;
            _state.VortexArcs = vortexArcs;
            _state.Shards = shards;
            _state.Cracks = cracks;
        }

        private void EnsureLayersBuilt()
        {
            EnsureSpecsInitialized();

            if (_backLayer != null && IsInstanceValid(_backLayer)
                && _frontLayer != null && IsInstanceValid(_frontLayer))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            var frontContainer = NCombatRoom.Instance?.CombatVfxContainer;
            if (backContainer == null || frontContainer == null
                || !IsInstanceValid(backContainer) || !IsInstanceValid(frontContainer))
                return;

            _backLayer = new SingularityLayerNode(_state, isFront: false)
            {
                Name = "WineFoxArcaneStasisBack",
                Visible = false,
                ZIndex = 0,
            };
            backContainer.AddChildSafely(_backLayer);

            _frontLayer = new SingularityLayerNode(_state, isFront: true)
            {
                Name = "WineFoxArcaneStasisFront",
                Visible = false,
                ZIndex = 0,
            };
            frontContainer.AddChildSafely(_frontLayer);
        }

        public override void _Process(double delta)
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
            {
                HideLayers();
                return;
            }

            var entity = _creatureNode.Entity;
            var active = entity is { IsAlive: true } && entity.HasPower<ArcaneStasisPower>();
            if (DebugForcePreview && entity is { IsAlive: true, IsEnemy: true })
                active = true;

            var dt = (float)delta;

            if (active && !_wasActive)
            {
                EnsureLayersBuilt();
                _state.EnterProgress = 0f;
                _state.ExitProgress = 0f;
                _state.IsExiting = false;
                _state.Visibility = 1f;
                SpawnActivationBurst();
            }
            else if (!active && _wasActive)
            {
                _state.IsExiting = true;
                _state.ExitProgress = 0f;
            }

            _wasActive = active;

            if (active)
            {
                _state.IsExiting = false;
                _state.ExitProgress = 0f;
                _state.EnterProgress = Mathf.Min(1f, _state.EnterProgress + dt / EnterDuration);
                _state.Visibility = 1f;
            }
            else if (_state.IsExiting)
            {
                _state.ExitProgress += dt / ExitDuration;
                if (_state.ExitProgress >= 1f)
                {
                    _state.IsExiting = false;
                    _state.Visibility = 0f;
                    SpawnCollapsePinpointFlash();
                    HideLayers();
                    return;
                }

                _state.Visibility = 1f;
            }
            else
            {
                _state.Visibility = 0f;
                HideLayers();
                return;
            }

            EnsureLayersBuilt();
            if (_backLayer == null || !IsInstanceValid(_backLayer)
                || _frontLayer == null || !IsInstanceValid(_frontLayer))
                return;

            _state.Elapsed += dt;
            _state.Radius = ResolveSphereRadius();

            var center = _creatureNode.VfxSpawnPosition + new Vector2(0f, -6f);
            _backLayer.GlobalPosition = center;
            _frontLayer.GlobalPosition = center;
            _backLayer.Visible = true;
            _frontLayer.Visible = true;
            _backLayer.QueueRedraw();
            _frontLayer.QueueRedraw();

            if (!active)
                return;

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.24f;
                SpawnMonochromeMote(center, _state.Radius);
            }
        }

        private float ResolveSphereRadius()
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
                return 86f;

            var visualScale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);
            var hitboxSize = _creatureNode.Hitbox != null && IsInstanceValid(_creatureNode.Hitbox)
                ? _creatureNode.Hitbox.Size
                : Vector2.Zero;
            var maxDim = Mathf.Max(hitboxSize.X, hitboxSize.Y);
            if (maxDim < 40f)
                return 86f * visualScale;

            return Mathf.Clamp(maxDim * 0.43f, 70f, 150f);
        }

        private void HideLayers()
        {
            if (_backLayer != null && IsInstanceValid(_backLayer))
                _backLayer.Visible = false;
            if (_frontLayer != null && IsInstanceValid(_frontLayer))
                _frontLayer.Visible = false;
        }

        private void SpawnActivationBurst()
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || _creatureNode == null || !IsInstanceValid(_creatureNode))
                return;

            var center = _creatureNode.VfxSpawnPosition + new Vector2(0f, -6f);
            var radius = ResolveSphereRadius();
            PixelVfxPrimitives.SpawnMuzzleFlash(
                container,
                center,
                new Color(1f, 1f, 1f, 0.96f),
                new Color(0.84f, 0.86f, 0.94f, 0.72f),
                radius / 54f,
                0.26f);
            PixelVfxPrimitives.SpawnGroundShockwave(
                container,
                center,
                new Color(0.96f, 0.97f, 1f, 0.90f),
                radius * 2.55f,
                radius * 0.62f,
                0.34f,
                5.5f,
                0.24f);
        }

        private void SpawnCollapsePinpointFlash()
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || _creatureNode == null || !IsInstanceValid(_creatureNode))
                return;

            var center = _creatureNode.VfxSpawnPosition + new Vector2(0f, -6f);
            var radius = ResolveSphereRadius();
            PixelVfxPrimitives.SpawnMuzzleFlash(
                container,
                center,
                new Color(1f, 1f, 1f, 0.98f),
                new Color(0.82f, 0.84f, 0.92f, 0.64f),
                radius / 74f,
                0.18f);

            for (var i = 0; i < 8; i++)
            {
                var ang = Mathf.Tau * i / 8f + (float)GD.RandRange(-0.22, 0.22);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(95.0, 210.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    center,
                    vel,
                    i % 2 == 0 ? Colors.White : new Color(0.76f, 0.78f, 0.86f, 0.92f),
                    1.3f,
                    0.30f,
                    gravity: 0f,
                    cross: true,
                    flicker: true);
            }
        }

        private void SpawnMonochromeMote(Vector2 center, float radius)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !IsInstanceValid(container))
                return;

            var ang = (float)GD.RandRange(0.0, Mathf.Tau);
            var dist = radius * (float)GD.RandRange(1.25, 2.15);
            var pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
            var inward = (center - pos).Normalized();
            var tangent = new Vector2(-inward.Y, inward.X);
            var vel = (inward * 48f + tangent * 64f) * (float)GD.RandRange(0.7, 1.25);

            PixelVfxPrimitives.SpawnPixelSpark(
                container,
                pos,
                vel,
                GD.Randf() < 0.65f ? new Color(1f, 1f, 1f, 0.92f) : new Color(0.74f, 0.76f, 0.82f, 0.82f),
                (float)GD.RandRange(0.75, 1.25),
                (float)GD.RandRange(0.45, 0.85),
                gravity: 0f,
                cross: false,
                flicker: true);
        }

        private sealed partial class SingularityLayerNode : Node2D
        {
            private readonly StasisRenderState _state;
            private readonly bool _isFront;
            private readonly Vector2[] _arcBuf = new Vector2[40];
            private readonly Vector2[] _triBuf = new Vector2[3];
            private readonly Vector2[] _triRimBuf = new Vector2[4];
            private readonly Vector2[] _lightningBuf = new Vector2[8];

            public SingularityLayerNode(StasisRenderState state, bool isFront)
            {
                _state = state;
                _isFront = isFront;
            }

            public override void _Draw()
            {
                if (_state.Visibility <= 0.001f)
                    return;

                var enterEase = 1f - Mathf.Pow(1f - _state.EnterProgress, 3f);
                var enterOvershoot = _state.EnterProgress < 1f
                    ? Mathf.Lerp(0.18f, 1f, enterEase) + Mathf.Sin(_state.EnterProgress * Mathf.Pi) * 0.14f
                    : 1f;

                var collapseScale = 1f;
                var orbitPull = 1f;
                var crackIntensity = 0f;
                var exitAlpha = 1f;

                if (_state.IsExiting)
                {
                    var p = Mathf.Clamp(_state.ExitProgress, 0f, 1f);
                    if (p < 0.34f)
                    {
                        var crackT = p / 0.34f;
                        crackIntensity = crackT;
                        collapseScale = Mathf.Lerp(1f, 0.86f, crackT * crackT);
                        orbitPull = Mathf.Lerp(1f, 0.68f, crackT);
                    }
                    else
                    {
                        var shrinkT = (p - 0.34f) / 0.66f;
                        var shrinkEase = shrinkT * shrinkT;
                        crackIntensity = 1f - shrinkT * 0.45f;
                        collapseScale = Mathf.Lerp(0.86f, 0.06f, shrinkEase);
                        orbitPull = Mathf.Lerp(0.68f, 0.08f, shrinkEase);
                        exitAlpha = p > 0.84f ? Mathf.Clamp((1f - p) / 0.16f, 0f, 1f) : 1f;
                    }
                }

                var baseRadius = _state.Radius * enterOvershoot * collapseScale;
                var masterAlpha = _state.Visibility * exitAlpha;
                if (masterAlpha <= 0.005f || baseRadius <= 1f)
                    return;

                var breathe = 1f + 0.022f * Mathf.Sin(_state.Elapsed * 2.8f);
                var sphereRadius = baseRadius * breathe;

                if (!_isFront)
                {
                    DrawVoidBackdrop(sphereRadius, orbitPull, masterAlpha);
                    DrawOrbitalShards(sphereRadius * orbitPull, masterAlpha, frontPass: false);
                    DrawVortexArcs(sphereRadius * orbitPull, masterAlpha, frontPass: false);
                    DrawAccretionDisk(sphereRadius * orbitPull, masterAlpha, frontPass: false);
                    DrawOuterLightning(sphereRadius * orbitPull, masterAlpha);
                    DrawSingularityCore(sphereRadius, masterAlpha, crackIntensity);
                    DrawEntrancePillar(sphereRadius, masterAlpha);
                }
                else
                {
                    DrawAccretionDisk(sphereRadius * orbitPull, masterAlpha, frontPass: true);
                    DrawVortexArcs(sphereRadius * orbitPull, masterAlpha, frontPass: true);
                    DrawOrbitalShards(sphereRadius * orbitPull, masterAlpha, frontPass: true);
                    DrawForegroundSlashHairlines(sphereRadius, masterAlpha);
                    DrawEntranceFlashOverlay(sphereRadius, masterAlpha);
                    if (_state.IsExiting && crackIntensity > 0.01f)
                        DrawCollapseOverlay(sphereRadius, crackIntensity, masterAlpha);
                }
            }

            private void DrawVoidBackdrop(float radius, float orbitPull, float alpha)
            {
                var haloR = radius * Mathf.Lerp(1.6f, 2.45f, orbitPull);
                DrawCircle(Vector2.Zero, haloR, new Color(0.02f, 0.02f, 0.03f, 0.24f * alpha));
                DrawCircle(Vector2.Zero, haloR * 0.72f, new Color(0.01f, 0.01f, 0.02f, 0.36f * alpha));
                DrawCircle(Vector2.Zero, radius * 1.24f, new Color(0.92f, 0.94f, 1f, 0.10f * alpha));
                DrawCircle(Vector2.Zero, radius * 1.11f, new Color(1f, 1f, 1f, 0.16f * alpha));
            }

            private void DrawSingularityCore(float radius, float alpha, float crackIntensity)
            {
                DrawCircle(Vector2.Zero, radius * 1.015f, new Color(0.012f, 0.012f, 0.022f, 0.90f * alpha));
                DrawCircle(Vector2.Zero, radius * 0.94f, new Color(0.008f, 0.008f, 0.014f, 0.94f * alpha));
                DrawCircle(Vector2.Zero, radius * 0.84f, new Color(0.05f, 0.045f, 0.075f, 0.18f * alpha));

                var chordAngA = _state.Elapsed * 0.26f + 0.55f;
                var chordAngB = -_state.Elapsed * 0.19f + 2.15f;
                DrawInteriorChord(radius * 0.96f, chordAngA, 0.35f, alpha * 0.42f);
                DrawInteriorChord(radius * 0.96f, chordAngB, -0.28f, alpha * 0.34f);

                DrawArc(Vector2.Zero, radius * 1.02f, 0f, Mathf.Tau, 56, new Color(0.92f, 0.94f, 1f, 0.28f * alpha), 7.5f, true);
                DrawArc(Vector2.Zero, radius * 1.005f, 0f, Mathf.Tau, 56, new Color(1f, 1f, 1f, 0.55f * alpha), 4.0f, true);
                DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 60, new Color(1f, 1f, 1f, 0.98f * alpha), 2.1f, true);

                if (crackIntensity > 0.01f)
                    DrawCollapseCracks(radius, crackIntensity, alpha);
            }

            private void DrawInteriorChord(float radius, float angle, float offsetFraction, float alpha)
            {
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var perp = new Vector2(-dir.Y, dir.X);
                var offset = offsetFraction * radius;
                var halfChord = Mathf.Sqrt(Mathf.Max(0f, radius * radius - offset * offset));
                var mid = perp * offset;
                var p0 = mid - dir * halfChord;
                var p1 = mid + dir * halfChord;

                DrawLine(p0, p1, new Color(0.96f, 0.97f, 1f, alpha), 1.15f, true);

                var dotT = 0.5f + 0.38f * Mathf.Sin(_state.Elapsed * 1.7f + angle);
                var dotPos = p0.Lerp(p1, dotT);
                DrawCircle(dotPos, 1.8f, new Color(1f, 1f, 1f, alpha * 1.3f));
            }

            private void DrawAccretionDisk(float radius, float alpha, bool frontPass)
            {
                var rings = _state.DiskRings;
                var enterBoost = _state.EnterProgress < 1f ? Mathf.Lerp(1.65f, 1f, _state.EnterProgress) : 1f;

                for (var i = 0; i < rings.Length; i++)
                {
                    var ring = rings[i];
                    var rx = radius * ring.RadiusScale * enterBoost;
                    var ry = rx * ring.TiltY;
                    var start = ring.Phase + _state.Elapsed * ring.Speed;

                    DrawSplitEllipseArc(
                        rx,
                        ry,
                        ring.Roll,
                        start,
                        ring.Sweep,
                        ring.Width,
                        ring.Alpha * alpha,
                        frontPass,
                        drawGlow: i < 3);

                    if (i < 4)
                    {
                        DrawSplitEllipseArc(
                            rx * 1.05f,
                            ry * 1.05f,
                            ring.Roll,
                            start + Mathf.Pi,
                            ring.Sweep * 0.62f,
                            ring.Width * 0.72f,
                            ring.Alpha * 0.76f * alpha,
                            frontPass,
                            drawGlow: false);
                    }
                }
            }

            private void DrawVortexArcs(float radius, float alpha, bool frontPass)
            {
                var arcs = _state.VortexArcs;
                var enterSpread = _state.EnterProgress < 1f ? Mathf.Lerp(1.8f, 1f, _state.EnterProgress) : 1f;

                for (var i = 0; i < arcs.Length; i++)
                {
                    var arc = arcs[i];
                    var r = radius * arc.RadiusScale * enterSpread;
                    var cosRoll = Mathf.Cos(arc.Roll);
                    var sinRoll = Mathf.Sin(arc.Roll);
                    var cosTilt = Mathf.Cos(arc.TiltX);
                    var sinTilt = Mathf.Sin(arc.TiltX);
                    var start = arc.Phase + _state.Elapsed * arc.Speed;

                    const int segs = 22;
                    var runCount = 0;
                    for (var s = 0; s <= segs; s++)
                    {
                        var t = (float)s / segs;
                        var a = start + t * arc.Sweep;
                        var lx = Mathf.Cos(a) * r;
                        var lyRaw = Mathf.Sin(a) * r;
                        var ly = lyRaw * cosTilt;
                        var lz = lyRaw * sinTilt;

                        var inPass = frontPass ? lz >= -2f : lz <= 2f;
                        if (inPass)
                        {
                            var px = lx * cosRoll - ly * sinRoll;
                            var py = lx * sinRoll + ly * cosRoll;
                            _arcBuf[runCount++] = new Vector2(px, py);
                        }
                        else
                        {
                            FlushArcRun(runCount, arc.Width, arc.Alpha * alpha, drawGlow: i % 4 == 0);
                            runCount = 0;
                        }
                    }

                    FlushArcRun(runCount, arc.Width, arc.Alpha * alpha, drawGlow: i % 4 == 0);
                }
            }

            private void DrawSplitEllipseArc(
                float rx,
                float ry,
                float roll,
                float startAngle,
                float sweep,
                float width,
                float alpha,
                bool frontPass,
                bool drawGlow)
            {
                var cosR = Mathf.Cos(roll);
                var sinR = Mathf.Sin(roll);
                const int segs = 28;
                var runCount = 0;

                for (var s = 0; s <= segs; s++)
                {
                    var a = startAngle + sweep * s / segs;
                    var sinA = Mathf.Sin(a);
                    var inPass = frontPass ? sinA >= -0.05f : sinA <= 0.05f;
                    if (inPass)
                    {
                        var lx = Mathf.Cos(a) * rx;
                        var ly = sinA * ry;
                        _arcBuf[runCount++] = new Vector2(
                            lx * cosR - ly * sinR,
                            lx * sinR + ly * cosR);
                    }
                    else
                    {
                        FlushArcRun(runCount, width, alpha, drawGlow);
                        runCount = 0;
                    }
                }

                FlushArcRun(runCount, width, alpha, drawGlow);
            }

            private void FlushArcRun(int count, float width, float alpha, bool drawGlow)
            {
                if (count < 2)
                    return;

                var slice = _arcBuf[..count];
                if (drawGlow)
                    DrawPolyline(slice, new Color(0.86f, 0.90f, 1f, alpha * 0.28f), width * 2.5f, true);
                DrawPolyline(slice, new Color(1f, 1f, 1f, alpha), width, true);
            }

            private void DrawOrbitalShards(float radius, float alpha, bool frontPass)
            {
                var shards = _state.Shards;
                var scaleFactor = Mathf.Clamp(radius / 90f, 0.55f, 1.45f);

                for (var i = 0; i < shards.Length; i++)
                {
                    var s = shards[i];
                    var a = s.Phase + _state.Elapsed * s.Speed;
                    var r = radius * s.RadiusScale;
                    var lx = Mathf.Cos(a) * r;
                    var lyRaw = Mathf.Sin(a) * r;
                    var ly = lyRaw * Mathf.Cos(s.TiltX);
                    var lz = lyRaw * Mathf.Sin(s.TiltX);

                    var isFrontShard = lz >= 0f;
                    if (isFrontShard != frontPass)
                        continue;

                    var cosR = Mathf.Cos(s.Roll);
                    var sinR = Mathf.Sin(s.Roll);
                    var pos = new Vector2(lx * cosR - ly * sinR, lx * sinR + ly * cosR);

                    var spin = s.SpinPhase + _state.Elapsed * s.SpinSpeed;
                    var c = Mathf.Cos(spin);
                    var sn = Mathf.Sin(spin);
                    var len = s.Size * scaleFactor * (isFrontShard ? 1.05f : 0.78f);
                    var wid = len * s.Aspect;

                    _triBuf[0] = pos + new Vector2(len * c, len * sn);
                    _triBuf[1] = pos + new Vector2(-len * 0.65f * c - wid * sn, -len * 0.65f * sn + wid * c);
                    _triBuf[2] = pos + new Vector2(-len * 0.35f * c + wid * 0.85f * sn, -len * 0.35f * sn - wid * 0.85f * c);

                    var depthAlpha = isFrontShard ? 0.92f : 0.52f;
                    var fill = s.Bright
                        ? new Color(0.95f, 0.96f, 1f, 0.85f * depthAlpha * alpha)
                        : new Color(0.08f, 0.08f, 0.11f, 0.78f * depthAlpha * alpha);
                    DrawColoredPolygon(_triBuf, fill);

                    _triRimBuf[0] = _triBuf[0];
                    _triRimBuf[1] = _triBuf[1];
                    _triRimBuf[2] = _triBuf[2];
                    _triRimBuf[3] = _triBuf[0];
                    DrawPolyline(_triRimBuf, new Color(1f, 1f, 1f, 0.92f * depthAlpha * alpha), 1.15f, true);
                }
            }

            private void DrawOuterLightning(float radius, float alpha)
            {
                var stepTick = Mathf.FloorToInt(_state.Elapsed * 9f);
                for (var i = 0; i < LightningCount; i++)
                {
                    var seed = (stepTick + i * 17) * 0.73f;
                    var pulse = Mathf.Sin(_state.Elapsed * 7.5f + i * 2.1f);
                    if (pulse < 0.22f)
                        continue;

                    var boltAlpha = (pulse - 0.22f) / 0.78f * 0.45f * alpha;
                    var baseAng = Mathf.Tau * i / LightningCount + Mathf.Sin(seed) * 0.8f;
                    var startR = radius * 1.12f;
                    var endR = radius * 2.25f;

                    for (var k = 0; k < _lightningBuf.Length; k++)
                    {
                        var t = (float)k / (_lightningBuf.Length - 1);
                        var r = Mathf.Lerp(startR, endR, t);
                        var jitter = (k == 0 || k == _lightningBuf.Length - 1)
                            ? 0f
                            : Mathf.Sin(seed * 3.7f + k * 4.9f) * 0.16f;
                        var ang = baseAng + t * 0.42f + jitter;
                        _lightningBuf[k] = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.78f);
                    }

                    DrawPolyline(_lightningBuf, new Color(0.95f, 0.97f, 1f, boltAlpha), 1.25f, true);
                }
            }

            private void DrawForegroundSlashHairlines(float radius, float alpha)
            {
                var pulse = 0.55f + 0.45f * Mathf.Sin(_state.Elapsed * 3.4f);
                var lineAlpha = 0.22f * pulse * alpha;

                var a1 = -0.22f + Mathf.Sin(_state.Elapsed * 0.4f) * 0.04f;
                var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * (radius * 1.75f);
                DrawLine(-d1, d1, new Color(1f, 1f, 1f, lineAlpha), 1.1f, true);

                var a2 = 1.18f + Mathf.Cos(_state.Elapsed * 0.35f) * 0.05f;
                var d2 = new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * (radius * 1.25f);
                DrawLine(-d2, d2, new Color(1f, 1f, 1f, lineAlpha * 0.7f), 0.95f, true);
            }

            private void DrawEntrancePillar(float radius, float alpha)
            {
                if (_state.EnterProgress >= 1f)
                    return;

                var fade = 1f - _state.EnterProgress;
                var pillarAlpha = fade * fade * alpha;
                var halfW = radius * Mathf.Lerp(0.16f, 0.02f, _state.EnterProgress);
                var topY = -radius * 3.6f;

                DrawLine(new Vector2(0f, topY), Vector2.Zero, new Color(0.92f, 0.95f, 1f, 0.42f * pillarAlpha), halfW * 3.2f, true);
                DrawLine(new Vector2(0f, topY), Vector2.Zero, new Color(1f, 1f, 1f, 0.95f * pillarAlpha), halfW, true);
            }

            private void DrawEntranceFlashOverlay(float radius, float alpha)
            {
                if (_state.EnterProgress >= 0.85f)
                    return;

                var t = _state.EnterProgress / 0.85f;
                var ringAlpha = (1f - t) * (1f - t) * alpha;
                var ringRx = radius * Mathf.Lerp(0.85f, 2.75f, t);
                var ringRy = ringRx * 0.24f;
                DrawSplitEllipseArc(ringRx, ringRy, -0.18f, 0f, Mathf.Tau, Mathf.Lerp(4.2f, 1.0f, t), ringAlpha * 0.95f, true, true);
                DrawSplitEllipseArc(ringRx, ringRy, -0.18f, 0f, Mathf.Tau, Mathf.Lerp(4.2f, 1.0f, t), ringAlpha * 0.75f, false, false);
            }

            private void DrawCollapseCracks(float radius, float intensity, float alpha)
            {
                var cracks = _state.Cracks;
                for (var i = 0; i < cracks.Length; i++)
                {
                    var c = cracks[i];
                    if (intensity <= c.Threshold)
                        continue;

                    var localT = Mathf.Clamp((intensity - c.Threshold) / 0.35f, 0f, 1f);
                    var center = c.Dir * (c.Dist * radius * 0.86f);
                    var halfLen = radius * c.Length * 0.5f * localT;
                    var seg = new Vector2(Mathf.Cos(c.Angle), Mathf.Sin(c.Angle)) * halfLen;
                    var perp = new Vector2(-seg.Y, seg.X) * 0.45f;

                    var crackColor = new Color(1f, 1f, 1f, 0.92f * localT * alpha);
                    DrawLine(center - seg, center + seg, crackColor, 1.8f, true);
                    DrawLine(center, center + perp, crackColor, 1.3f, true);
                    DrawCircle(center, 2.1f * localT, crackColor);
                }
            }

            private void DrawCollapseOverlay(float radius, float crackIntensity, float alpha)
            {
                DrawArc(
                    Vector2.Zero,
                    radius * 1.02f,
                    0f,
                    Mathf.Tau,
                    48,
                    new Color(1f, 1f, 1f, (0.55f + 0.45f * crackIntensity) * alpha),
                    2.6f,
                    true);
            }
        }
    }
}
