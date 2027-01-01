using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
    public partial class NMirrorArrayVfx : Node2D
    {
        public const string AttachmentId = "winefox_mirror_array_vfx";
        public const string NodeName = "WineFoxMirrorArrayVfx";
        internal static bool DebugForcePreview { get; set; }

        private sealed class RenderState
        {
            public float Visibility;
            public float Elapsed;
            public float Scale = 1f;
            public bool ReadyForTurn = true;
            public float PulseBoost;
        }

        private NCreature? _creatureNode;
        private MirrorLayerNode? _backLayer;
        private MirrorLayerNode? _frontLayer;
        private readonly RenderState _state = new();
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

        public static void PulseFor(Creature owner)
        {
            var node = owner.GetCreatureNode();
            if (node == null || !IsInstanceValid(node))
                return;

            if (node.GetNodeOrNull<NMirrorArrayVfx>(NodeName) is { } vfx && IsInstanceValid(vfx))
                vfx._state.PulseBoost = 1f;
        }

        private void EnsureLayersBuilt()
        {
            if (_backLayer != null && IsInstanceValid(_backLayer)
                && _frontLayer != null && IsInstanceValid(_frontLayer))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            var frontContainer = NCombatRoom.Instance?.CombatVfxContainer;
            if (backContainer == null || frontContainer == null
                || !IsInstanceValid(backContainer) || !IsInstanceValid(frontContainer))
                return;

            _backLayer = new MirrorLayerNode(_state, isFront: false)
            {
                Name = "WineFoxMirrorArrayBack",
                Visible = false,
                ZIndex = 0,
            };
            backContainer.AddChildSafely(_backLayer);

            _frontLayer = new MirrorLayerNode(_state, isFront: true)
            {
                Name = "WineFoxMirrorArrayFront",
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
            var power = entity is { IsAlive: true } ? entity.GetPower<MirrorArrayPower>() : null;
            var active = power != null;
            var ready = power is { ConsumedThisTurn: false };
            if (DebugForcePreview && entity is { IsAlive: true, IsPlayer: true })
            {
                active = true;
                ready = true;
            }

            var dt = (float)delta;
            var targetVis = active ? 1f : 0f;
            var speed = active ? 3.2f : 2.6f;
            _state.Visibility = Mathf.MoveToward(_state.Visibility, targetVis, dt * speed);
            _state.ReadyForTurn = ready;
            _state.PulseBoost = Mathf.Max(0f, _state.PulseBoost - dt * 2.0f);

            if (_state.Visibility <= 0.005f)
            {
                HideLayers();
                return;
            }

            EnsureLayersBuilt();
            if (_backLayer == null || !IsInstanceValid(_backLayer)
                || _frontLayer == null || !IsInstanceValid(_frontLayer))
                return;

            _state.Elapsed += dt;
            _state.Scale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);

            var center = _creatureNode.VfxSpawnPosition + new Vector2(0f, -14f * _state.Scale);
            _backLayer.GlobalPosition = center;
            _frontLayer.GlobalPosition = center;
            _backLayer.Visible = true;
            _frontLayer.Visible = true;
            _backLayer.QueueRedraw();
            _frontLayer.QueueRedraw();

            if (!active || !ready)
                return;

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.42f;
                SpawnCrystalGlint(center, _state.Scale);
            }
        }

        private void HideLayers()
        {
            if (_backLayer != null && IsInstanceValid(_backLayer))
                _backLayer.Visible = false;
            if (_frontLayer != null && IsInstanceValid(_frontLayer))
                _frontLayer.Visible = false;
        }

        private static void SpawnCrystalGlint(Vector2 center, float scale)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !IsInstanceValid(container))
                return;

            var ang = (float)GD.RandRange(0.0, Mathf.Tau);
            var pos = center + new Vector2(Mathf.Cos(ang) * 124f * scale, Mathf.Sin(ang) * 42f * scale);
            var vel = new Vector2((float)GD.RandRange(-16.0, 16.0), (float)GD.RandRange(-38.0, -14.0));

            PixelVfxPrimitives.SpawnPixelSpark(
                container,
                pos,
                vel,
                GD.Randf() < 0.55f ? Colors.White : new Color(0.58f, 0.90f, 1f, 0.92f),
                (float)GD.RandRange(0.85, 1.30),
                (float)GD.RandRange(0.36, 0.65),
                gravity: 0f,
                cross: true,
                flicker: true);
        }

        private sealed partial class MirrorLayerNode : Node2D
        {
            private readonly RenderState _state;
            private readonly bool _isFront;
            private readonly Vector2[] _hexPoly = new Vector2[6];
            private readonly Vector2[] _hexRim = new Vector2[7];
            private readonly Vector2[] _mirrorPos = new Vector2[6];
            private readonly float[] _mirrorZ = new float[6];

            public MirrorLayerNode(RenderState state, bool isFront)
            {
                _state = state;
                _isFront = isFront;
            }

            public override void _Draw()
            {
                var alpha = _state.Visibility;
                if (alpha <= 0.005f)
                    return;

                var sc = _state.Scale;
                var readyFactor = _state.ReadyForTurn ? 1f : 0.48f;
                var boost = 1f + _state.PulseBoost * 0.45f;
                var rx = 136f * sc;
                var ry = 38f * sc;
                var baseRot = _state.Elapsed * 0.62f;

                for (var i = 0; i < 6; i++)
                {
                    var a = baseRot + Mathf.Tau * i / 6f;
                    var bob = Mathf.Sin(_state.Elapsed * 2.1f + i * 1.05f) * 8f * sc;
                    _mirrorPos[i] = new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry + bob);
                    _mirrorZ[i] = Mathf.Sin(a);
                }

                if (!_isFront && (_state.ReadyForTurn || _state.PulseBoost > 0.05f))
                {
                    var beamAlpha = (_state.ReadyForTurn ? 0.24f : 0.08f) * alpha * boost;
                    for (var i = 0; i < 6; i++)
                    {
                        var p0 = _mirrorPos[i];
                        var p1 = _mirrorPos[(i + 2) % 6];
                        DrawLine(p0, p1, new Color(0.56f, 0.88f, 1f, beamAlpha), 1.4f * sc, true);
                    }
                }

                for (var i = 0; i < 6; i++)
                {
                    var z = _mirrorZ[i];
                    var isFrontMirror = z >= 0f;
                    if (isFrontMirror != _isFront)
                        continue;

                    var pos = _mirrorPos[i];
                    var depthScale = Mathf.Lerp(0.74f, 1.08f, (z + 1f) * 0.5f);
                    var depthAlpha = (isFrontMirror ? 0.92f : 0.52f) * readyFactor * alpha;
                    var r = 17.5f * sc * depthScale * (1f + _state.PulseBoost * 0.16f);
                    var spin = Mathf.Sin(_state.Elapsed * 1.3f + i) * 0.22f + 0.52f;

                    for (var v = 0; v < 6; v++)
                    {
                        var va = spin + Mathf.Tau * v / 6f;
                        var pt = pos + new Vector2(Mathf.Cos(va) * r * 0.86f, Mathf.Sin(va) * r);
                        _hexPoly[v] = pt;
                        _hexRim[v] = pt;
                    }
                    _hexRim[6] = _hexPoly[0];

                    DrawColoredPolygon(_hexPoly, new Color(0.68f, 0.92f, 1f, 0.26f * depthAlpha * boost));
                    DrawPolyline(_hexRim, new Color(0.92f, 0.98f, 1f, 0.92f * depthAlpha * boost), 1.8f * sc, true);

                    DrawLine(
                        pos + new Vector2(-r * 0.36f, -r * 0.34f),
                        pos + new Vector2(r * 0.36f, r * 0.34f),
                        new Color(1f, 1f, 1f, 0.65f * depthAlpha * boost),
                        1.2f * sc,
                        true);

                    if (_state.ReadyForTurn && isFrontMirror)
                    {
                        var twinkle = 0.5f + 0.5f * Mathf.Sin(_state.Elapsed * 4.8f + i * 1.4f);
                        var gl = 5.5f * sc * twinkle;
                        var glintPos = pos + new Vector2(-r * 0.28f, -r * 0.38f);
                        DrawLine(glintPos - new Vector2(gl, 0f), glintPos + new Vector2(gl, 0f), new Color(1f, 1f, 1f, 0.88f * depthAlpha), 1.2f * sc, true);
                        DrawLine(glintPos - new Vector2(0f, gl), glintPos + new Vector2(0f, gl), new Color(1f, 1f, 1f, 0.88f * depthAlpha), 1.2f * sc, true);
                    }
                }
            }
        }
    }
}
