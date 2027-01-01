using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static partial class TerminalHorizonVfx
    {
        private const float EnterDuration = 0.40f;
        private const float CollapseDuration = 0.68f;
        private const int DiskRingCount = 7;
        private const int VortexArcCount = 16;
        private const int ShardCount = 28;
        private const int LightningCount = 3;
        private const int CrackSiteCount = 28;

        public static float ComputeSlashInterval(int hitCount)
        {
            return Mathf.Clamp(0.165f - Math.Max(1, hitCount) * 0.006f, 0.095f, 0.155f);
        }

        public static void Play(Creature caster, IReadOnlyList<Creature> targets, int hitCount = 3)
        {
            var room = NCombatRoom.Instance;
            var frontContainer = room?.CombatVfxContainer;
            var backContainer = room?.BackCombatVfxContainer ?? frontContainer;
            if (frontContainer == null || !GodotObject.IsInstanceValid(frontContainer))
                return;

            var targetPositions = new List<Vector2>();
            foreach (var target in targets)
            {
                var node = target.GetCreatureNode();
                if (node != null && GodotObject.IsInstanceValid(node))
                    targetPositions.Add(node.VfxSpawnPosition);
            }

            if (targetPositions.Count == 0)
            {
                var casterNode = caster.GetCreatureNode();
                if (casterNode == null || !GodotObject.IsInstanceValid(casterNode))
                    return;

                targetPositions.Add(casterNode.VfxSpawnPosition + new Vector2(460f, -40f));
            }

            var center = Vector2.Zero;
            var minX = float.MaxValue;
            var maxX = float.MinValue;
            foreach (var pos in targetPositions)
            {
                center += pos;
                if (pos.X < minX) minX = pos.X;
                if (pos.X > maxX) maxX = pos.X;
            }

            center /= targetPositions.Count;
            center += new Vector2(0f, -44f);

            var spanX = targetPositions.Count > 1 ? maxX - minX : 0f;
            var sphereRadius = Mathf.Clamp(106f + spanX * 0.12f, 106f, 146f);

            var clampedHits = Math.Clamp(hitCount, 1, 14);
            var interval = ComputeSlashInterval(clampedHits);
            var slashStart = 0.28f;
            var collapseStart = slashStart + clampedHits * interval + 0.14f;
            var totalDuration = collapseStart + CollapseDuration;

            var state = BuildRenderState(
                center,
                targetPositions,
                sphereRadius,
                clampedHits,
                slashStart,
                interval,
                collapseStart,
                totalDuration);

            var backLayer = new HorizonSingularityLayerNode(state, isFront: false)
            {
                GlobalPosition = center,
                ZIndex = 0,
            };

            if (backContainer != null && GodotObject.IsInstanceValid(backContainer))
                backContainer.AddChildSafely(backLayer);
            else
                frontContainer.AddChildSafely(backLayer);

            var frontLayer = new HorizonSingularityLayerNode(state, isFront: true)
            {
                GlobalPosition = center,
                ZIndex = 1,
            };
            frontContainer.AddChildSafely(frontLayer);

            var controller = new HorizonSingularityController(state, backLayer, frontLayer)
            {
                GlobalPosition = center,
            };
            frontContainer.AddChildSafely(controller);
        }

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
            public readonly float Roll;
            public readonly float Speed;
            public readonly float Phase;
            public readonly float Sweep;
            public readonly float Width;
            public readonly float Alpha;

            public VortexArcSpec(float radiusScale, float tiltX, float roll, float speed, float phase, float sweep, float width, float alpha)
            {
                RadiusScale = radiusScale;
                TiltX = tiltX;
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

        private readonly struct StraightCutData
        {
            public readonly Vector2 From;
            public readonly Vector2 To;
            public readonly float Width;
            public readonly float SpawnTime;
            public readonly float Duration;

            public StraightCutData(Vector2 from, Vector2 to, float width, float spawnTime, float duration)
            {
                From = from;
                To = to;
                Width = width;
                SpawnTime = spawnTime;
                Duration = duration;
            }
        }

        private sealed class HorizonRenderState
        {
            public Vector2 Center;
            public float Radius;
            public int HitCount;
            public float SlashStart;
            public float SlashInterval;
            public float CollapseStart;
            public float TotalDuration;
            public float Elapsed;
            public float EnterProgress;
            public float CollapseProgress;
            public bool IsCollapsing;
            public DiskRingSpec[] DiskRings = [];
            public VortexArcSpec[] VortexArcs = [];
            public ShardSpec[] Shards = [];
            public CrackSite[] Cracks = [];
            public StraightCutData[] Cuts = [];
        }

        private static HorizonRenderState BuildRenderState(
            Vector2 center,
            IReadOnlyList<Vector2> targetWorldPositions,
            float radius,
            int hitCount,
            float slashStart,
            float slashInterval,
            float collapseStart,
            float totalDuration)
        {
            var rng = new RandomNumberGenerator();
            rng.Randomize();

            var diskRings = new DiskRingSpec[DiskRingCount];
            for (var i = 0; i < DiskRingCount; i++)
            {
                var t = (float)i / Math.Max(1, DiskRingCount - 1);
                diskRings[i] = new DiskRingSpec(
                    radiusScale: Mathf.Lerp(1.12f, 1.94f, t) + rng.RandfRange(-0.04f, 0.04f),
                    tiltY: Mathf.Lerp(0.24f, 0.36f, t) + rng.RandfRange(-0.03f, 0.03f),
                    roll: -0.20f + rng.RandfRange(-0.08f, 0.08f),
                    speed: (i % 2 == 0 ? 1f : -0.82f) * rng.RandfRange(1.65f, 2.95f),
                    phase: rng.RandfRange(0f, Mathf.Tau),
                    sweep: rng.RandfRange(2.1f, 4.4f),
                    width: i < 2 ? rng.RandfRange(2.2f, 3.0f) : rng.RandfRange(1.2f, 2.0f),
                    alpha: Mathf.Lerp(0.96f, 0.56f, t));
            }

            var vortexArcs = new VortexArcSpec[VortexArcCount];
            for (var i = 0; i < VortexArcCount; i++)
            {
                var layer = (float)i / VortexArcCount;
                vortexArcs[i] = new VortexArcSpec(
                    radiusScale: Mathf.Lerp(1.22f, 2.45f, layer) + rng.RandfRange(-0.06f, 0.06f),
                    tiltX: rng.RandfRange(0.28f, 1.24f),
                    roll: rng.RandfRange(-0.85f, 0.85f),
                    speed: (i % 3 == 0 ? -1f : 1f) * rng.RandfRange(1.15f, 2.65f),
                    phase: rng.RandfRange(0f, Mathf.Tau),
                    sweep: rng.RandfRange(0.95f, 2.35f),
                    width: rng.RandfRange(1.15f, 2.4f),
                    alpha: Mathf.Lerp(0.88f, 0.44f, layer));
            }

            var shards = new ShardSpec[ShardCount];
            for (var i = 0; i < ShardCount; i++)
            {
                var layer = (float)i / ShardCount;
                shards[i] = new ShardSpec(
                    radiusScale: Mathf.Lerp(1.30f, 2.65f, layer) + rng.RandfRange(-0.10f, 0.10f),
                    tiltX: rng.RandfRange(0.22f, 1.18f),
                    roll: rng.RandfRange(-0.95f, 0.95f),
                    speed: (i % 2 == 0 ? 1f : -0.75f) * rng.RandfRange(0.45f, 1.15f),
                    phase: Mathf.Tau * i / ShardCount + rng.RandfRange(-0.2f, 0.2f),
                    size: rng.RandfRange(6.5f, 15.5f),
                    aspect: rng.RandfRange(0.28f, 0.56f),
                    spinSpeed: rng.RandfRange(-2.6f, 2.6f),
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
                    length: rng.RandfRange(0.16f, 0.44f),
                    threshold: rng.RandfRange(0f, 0.36f));
            }

            var cuts = new List<StraightCutData>();
            var localTargets = new List<Vector2>(targetWorldPositions.Count);
            foreach (var worldPos in targetWorldPositions)
                localTargets.Add(worldPos - center);

            for (var wave = 0; wave < hitCount; wave++)
            {
                var waveTime = slashStart + wave * slashInterval;
                var cutPerTarget = hitCount <= 4 ? 2 : 1;
                foreach (var lt in localTargets)
                {
                    for (var c = 0; c < cutPerTarget; c++)
                    {
                        var ang = rng.RandfRange(-Mathf.Pi, Mathf.Pi);
                        var halfLen = rng.RandfRange(85f, 165f);
                        var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        var jitter = new Vector2(rng.RandfRange(-24f, 24f), rng.RandfRange(-24f, 24f));
                        var pt = lt + jitter;
                        cuts.Add(new StraightCutData(
                            pt - dir * halfLen,
                            pt + dir * halfLen,
                            rng.RandfRange(2.4f, 4.8f),
                            waveTime + rng.RandfRange(0f, 0.032f),
                            rng.RandfRange(0.18f, 0.28f)));
                    }
                }
            }

            return new HorizonRenderState
            {
                Center = center,
                Radius = radius,
                HitCount = hitCount,
                SlashStart = slashStart,
                SlashInterval = slashInterval,
                CollapseStart = collapseStart,
                TotalDuration = totalDuration,
                DiskRings = diskRings,
                VortexArcs = vortexArcs,
                Shards = shards,
                Cracks = cracks,
                Cuts = [.. cuts],
            };
        }

        private sealed partial class HorizonSingularityController : Node2D
        {
            private readonly HorizonRenderState _state;
            private readonly HorizonSingularityLayerNode _backLayer;
            private readonly HorizonSingularityLayerNode _frontLayer;
            private float _moteTimer;
            private int _lastShakeWave = -1;
            private bool _collapseShook;
            private bool _pinpointSpawned;

            public HorizonSingularityController(
                HorizonRenderState state,
                HorizonSingularityLayerNode backLayer,
                HorizonSingularityLayerNode frontLayer)
            {
                _state = state;
                _backLayer = backLayer;
                _frontLayer = frontLayer;
            }

            public override void _Ready()
            {
                NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
                SpawnActivationBurst();
            }

            public override void _ExitTree()
            {
                if (IsInstanceValid(_backLayer))
                    _backLayer.QueueFreeSafely();
                if (IsInstanceValid(_frontLayer))
                    _frontLayer.QueueFreeSafely();
            }

            public override void _Process(double delta)
            {
                var dt = (float)delta;
                _state.Elapsed += dt;
                _state.EnterProgress = Mathf.Clamp(_state.Elapsed / EnterDuration, 0f, 1f);

                if (_state.Elapsed >= _state.SlashStart && _state.Elapsed < _state.CollapseStart)
                {
                    var wave = Math.Min(_state.HitCount - 1, (int)((_state.Elapsed - _state.SlashStart) / _state.SlashInterval));
                    if (wave > _lastShakeWave)
                    {
                        _lastShakeWave = wave;
                        NGame.Instance?.ScreenShake(ShakeStrength.VeryWeak, ShakeDuration.Short);
                    }
                }

                if (_state.Elapsed >= _state.CollapseStart)
                {
                    _state.IsCollapsing = true;
                    _state.CollapseProgress = Mathf.Clamp((_state.Elapsed - _state.CollapseStart) / CollapseDuration, 0f, 1f);

                    if (!_collapseShook)
                    {
                        _collapseShook = true;
                        NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Normal);
                    }

                    if (!_pinpointSpawned && _state.CollapseProgress >= 0.94f)
                    {
                        _pinpointSpawned = true;
                        NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
                        SpawnCollapsePinpointFlash();
                    }
                }

                if (_state.Elapsed >= _state.TotalDuration)
                {
                    if (!_pinpointSpawned)
                    {
                        _pinpointSpawned = true;
                        SpawnCollapsePinpointFlash();
                    }

                    if (IsInstanceValid(_backLayer))
                        _backLayer.QueueFreeSafely();
                    if (IsInstanceValid(_frontLayer))
                        _frontLayer.QueueFreeSafely();
                    this.QueueFreeSafely();
                    return;
                }

                if (IsInstanceValid(_backLayer))
                    _backLayer.QueueRedraw();
                if (IsInstanceValid(_frontLayer))
                    _frontLayer.QueueRedraw();

                if (!_state.IsCollapsing)
                {
                    _moteTimer -= dt;
                    if (_moteTimer <= 0f)
                    {
                        _moteTimer = 0.08f;
                        SpawnMonochromeMote(_state.Center, _state.Radius);
                    }
                }
            }

            private void SpawnActivationBurst()
            {
                var container = NCombatRoom.Instance?.CombatVfxContainer;
                if (container == null || !IsInstanceValid(container))
                    return;

                PixelVfxPrimitives.SpawnMuzzleFlash(
                    container,
                    _state.Center,
                    new Color(1f, 1f, 1f, 0.96f),
                    new Color(0.84f, 0.86f, 0.94f, 0.72f),
                    _state.Radius / 50f,
                    0.28f);
                PixelVfxPrimitives.SpawnGroundShockwave(
                    container,
                    _state.Center,
                    new Color(0.96f, 0.97f, 1f, 0.92f),
                    _state.Radius * 2.65f,
                    _state.Radius * 0.65f,
                    0.36f,
                    5.8f,
                    0.24f);
            }

            private void SpawnCollapsePinpointFlash()
            {
                var container = NCombatRoom.Instance?.CombatVfxContainer;
                if (container == null || !IsInstanceValid(container))
                    return;

                PixelVfxPrimitives.SpawnMuzzleFlash(
                    container,
                    _state.Center,
                    new Color(1f, 1f, 1f, 0.98f),
                    new Color(0.82f, 0.84f, 0.92f, 0.68f),
                    _state.Radius / 62f,
                    0.22f);
                PixelVfxPrimitives.SpawnGroundShockwave(
                    container,
                    _state.Center,
                    new Color(1f, 1f, 1f, 0.94f),
                    _state.Radius * 2.8f,
                    _state.Radius * 0.72f,
                    0.32f,
                    5.0f,
                    0.20f);

                for (var i = 0; i < 12; i++)
                {
                    var ang = Mathf.Tau * i / 12f + (float)GD.RandRange(-0.22, 0.22);
                    var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(120.0, 260.0);
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        _state.Center,
                        vel,
                        i % 2 == 0 ? Colors.White : new Color(0.76f, 0.78f, 0.86f, 0.92f),
                        1.4f,
                        0.34f,
                        gravity: 0f,
                        cross: true,
                        flicker: true);
                }
            }

            private static void SpawnMonochromeMote(Vector2 center, float radius)
            {
                var container = NCombatRoom.Instance?.CombatVfxContainer;
                if (container == null || !IsInstanceValid(container))
                    return;

                var ang = (float)GD.RandRange(0.0, Mathf.Tau);
                var dist = radius * (float)GD.RandRange(1.30, 2.25);
                var pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                var inward = (center - pos).Normalized();
                var tangent = new Vector2(-inward.Y, inward.X);
                var vel = (inward * 54f + tangent * 72f) * (float)GD.RandRange(0.7, 1.25);

                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    pos,
                    vel,
                    GD.Randf() < 0.65f ? new Color(1f, 1f, 1f, 0.92f) : new Color(0.74f, 0.76f, 0.82f, 0.82f),
                    (float)GD.RandRange(0.80, 1.35),
                    (float)GD.RandRange(0.36, 0.68),
                    gravity: 0f,
                    cross: false,
                    flicker: true);
            }
        }

        private sealed partial class HorizonSingularityLayerNode : Node2D
        {
            private readonly HorizonRenderState _state;
            private readonly bool _isFront;
            private readonly Vector2[] _arcBuf = new Vector2[40];
            private readonly Vector2[] _triBuf = new Vector2[3];
            private readonly Vector2[] _triRimBuf = new Vector2[4];
            private readonly Vector2[] _lightningBuf = new Vector2[8];

            public HorizonSingularityLayerNode(HorizonRenderState state, bool isFront)
            {
                _state = state;
                _isFront = isFront;
            }

            public override void _Draw()
            {
                var enterEase = 1f - Mathf.Pow(1f - _state.EnterProgress, 3f);
                var enterOvershoot = _state.EnterProgress < 1f
                    ? Mathf.Lerp(0.18f, 1f, enterEase) + Mathf.Sin(_state.EnterProgress * Mathf.Pi) * 0.14f
                    : 1f;

                var collapseScale = 1f;
                var orbitPull = 1f;
                var crackIntensity = 0f;
                var exitAlpha = 1f;

                if (_state.IsCollapsing)
                {
                    var p = Mathf.Clamp(_state.CollapseProgress, 0f, 1f);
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

                var hitPulse = 1f;
                if (!_state.IsCollapsing && _state.Elapsed >= _state.SlashStart)
                {
                    var localWave = (_state.Elapsed - _state.SlashStart) % _state.SlashInterval;
                    hitPulse = 1f + 0.085f * Mathf.Exp(-localWave * 22f);
                }

                var baseRadius = _state.Radius * enterOvershoot * collapseScale * hitPulse;
                var masterAlpha = exitAlpha;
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
                    DrawStraightCuts();
                    DrawEntranceFlashOverlay(sphereRadius, masterAlpha);
                    if (_state.IsCollapsing && crackIntensity > 0.01f)
                        DrawCollapseOverlay(sphereRadius, crackIntensity, masterAlpha);
                }
            }

            private void DrawVoidBackdrop(float radius, float orbitPull, float alpha)
            {
                var haloR = radius * Mathf.Lerp(1.6f, 2.55f, orbitPull);
                DrawCircle(Vector2.Zero, haloR, new Color(0.02f, 0.02f, 0.03f, 0.28f * alpha));
                DrawCircle(Vector2.Zero, haloR * 0.72f, new Color(0.01f, 0.01f, 0.02f, 0.40f * alpha));
                DrawCircle(Vector2.Zero, radius * 1.24f, new Color(0.92f, 0.94f, 1f, 0.10f * alpha));
                DrawCircle(Vector2.Zero, radius * 1.11f, new Color(1f, 1f, 1f, 0.16f * alpha));
            }

            private void DrawSingularityCore(float radius, float alpha, float crackIntensity)
            {
                DrawCircle(Vector2.Zero, radius * 1.015f, new Color(0.012f, 0.012f, 0.022f, 0.92f * alpha));
                DrawCircle(Vector2.Zero, radius * 0.94f, new Color(0.008f, 0.008f, 0.014f, 0.96f * alpha));
                DrawCircle(Vector2.Zero, radius * 0.84f, new Color(0.05f, 0.045f, 0.075f, 0.18f * alpha));

                var chordAngA = _state.Elapsed * 0.26f + 0.55f;
                var chordAngB = -_state.Elapsed * 0.19f + 2.15f;
                DrawInteriorChord(radius * 0.96f, chordAngA, 0.35f, alpha * 0.42f);
                DrawInteriorChord(radius * 0.96f, chordAngB, -0.28f, alpha * 0.34f);

                DrawArc(Vector2.Zero, radius * 1.02f, 0f, Mathf.Tau, 56, new Color(0.92f, 0.94f, 1f, 0.28f * alpha), 7.5f, true);
                DrawArc(Vector2.Zero, radius * 1.005f, 0f, Mathf.Tau, 56, new Color(1f, 1f, 1f, 0.55f * alpha), 4.0f, true);
                DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 60, new Color(1f, 1f, 1f, 0.98f * alpha), 2.2f, true);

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

                DrawLine(p0, p1, new Color(0.96f, 0.97f, 1f, alpha), 1.2f, true);

                var dotT = 0.5f + 0.38f * Mathf.Sin(_state.Elapsed * 1.7f + angle);
                var dotPos = p0.Lerp(p1, dotT);
                DrawCircle(dotPos, 1.9f, new Color(1f, 1f, 1f, alpha * 1.3f));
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
                var scaleFactor = Mathf.Clamp(radius / 95f, 0.55f, 1.55f);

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
                    DrawPolyline(_triRimBuf, new Color(1f, 1f, 1f, 0.92f * depthAlpha * alpha), 1.2f, true);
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

                    var boltAlpha = (pulse - 0.22f) / 0.78f * 0.48f * alpha;
                    var baseAng = Mathf.Tau * i / LightningCount + Mathf.Sin(seed) * 0.8f;
                    var startR = radius * 1.12f;
                    var endR = radius * 2.30f;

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

                    DrawPolyline(_lightningBuf, new Color(0.95f, 0.97f, 1f, boltAlpha), 1.3f, true);
                }
            }

            private void DrawForegroundSlashHairlines(float radius, float alpha)
            {
                var pulse = 0.55f + 0.45f * Mathf.Sin(_state.Elapsed * 3.4f);
                var lineAlpha = 0.24f * pulse * alpha;

                var a1 = -0.22f + Mathf.Sin(_state.Elapsed * 0.4f) * 0.04f;
                var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * (radius * 1.80f);
                DrawLine(-d1, d1, new Color(1f, 1f, 1f, lineAlpha), 1.15f, true);

                var a2 = 1.18f + Mathf.Cos(_state.Elapsed * 0.35f) * 0.05f;
                var d2 = new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * (radius * 1.30f);
                DrawLine(-d2, d2, new Color(1f, 1f, 1f, lineAlpha * 0.7f), 1.0f, true);
            }

            private void DrawStraightCuts()
            {
                var cuts = _state.Cuts;
                for (var i = 0; i < cuts.Length; i++)
                {
                    var cut = cuts[i];
                    var age = _state.Elapsed - cut.SpawnTime;
                    if (age < 0f || age > cut.Duration)
                        continue;

                    var t = age / cut.Duration;
                    var headT = Mathf.Clamp(t / 0.28f, 0f, 1f);
                    var tailT = Mathf.Clamp((t - 0.22f) / 0.78f, 0f, 1f);
                    var alpha = 1f - t * t;

                    var p0 = cut.From.Lerp(cut.To, tailT * tailT);
                    var p1 = cut.From.Lerp(cut.To, 1f - Mathf.Pow(1f - headT, 2.5f));
                    var w = cut.Width * Mathf.Lerp(1.1f, 0.22f, t);

                    DrawTaperedCut(p0, p1, w + 3.0f, new Color(0.02f, 0.02f, 0.03f, 0.75f * alpha));
                    DrawTaperedCut(p0, p1, w * 1.65f, new Color(0.84f, 0.89f, 0.96f, 0.45f * alpha));
                    DrawTaperedCut(p0, p1, w, new Color(1f, 1f, 1f, 0.98f * alpha));
                }
            }

            private void DrawTaperedCut(Vector2 p0, Vector2 p1, float halfWidth, Color color)
            {
                var diff = p1 - p0;
                var len = diff.Length();
                if (len < 0.5f)
                    return;

                var perp = new Vector2(-diff.Y, diff.X) / len * halfWidth;
                var mid = (p0 + p1) * 0.5f;
                DrawColoredPolygon([p0, mid + perp, p1, mid - perp], color);
            }

            private void DrawEntrancePillar(float radius, float alpha)
            {
                if (_state.EnterProgress >= 1f)
                    return;

                var fade = 1f - _state.EnterProgress;
                var pillarAlpha = fade * fade * alpha;
                var halfW = radius * Mathf.Lerp(0.16f, 0.02f, _state.EnterProgress);
                var topY = -radius * 3.8f;

                DrawLine(new Vector2(0f, topY), Vector2.Zero, new Color(0.92f, 0.95f, 1f, 0.42f * pillarAlpha), halfW * 3.2f, true);
                DrawLine(new Vector2(0f, topY), Vector2.Zero, new Color(1f, 1f, 1f, 0.95f * pillarAlpha), halfW, true);
            }

            private void DrawEntranceFlashOverlay(float radius, float alpha)
            {
                if (_state.EnterProgress >= 0.85f)
                    return;

                var t = _state.EnterProgress / 0.85f;
                var ringAlpha = (1f - t) * (1f - t) * alpha;
                var ringRx = radius * Mathf.Lerp(0.85f, 2.85f, t);
                var ringRy = ringRx * 0.24f;
                DrawSplitEllipseArc(ringRx, ringRy, -0.18f, 0f, Mathf.Tau, Mathf.Lerp(4.4f, 1.0f, t), ringAlpha * 0.95f, true, true);
                DrawSplitEllipseArc(ringRx, ringRy, -0.18f, 0f, Mathf.Tau, Mathf.Lerp(4.4f, 1.0f, t), ringAlpha * 0.75f, false, false);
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
                    DrawLine(center - seg, center + seg, crackColor, 1.85f, true);
                    DrawLine(center, center + perp, crackColor, 1.35f, true);
                    DrawCircle(center, 2.2f * localT, crackColor);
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
