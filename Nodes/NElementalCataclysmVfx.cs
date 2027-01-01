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
    public partial class NElementalCataclysmVfx : Node2D
    {
        public const string AttachmentId = "winefox_elemental_cataclysm_vfx";
        public const string NodeName = "WineFoxElementalCataclysmVfx";
        internal static bool DebugForcePreview { get; set; }

        private static readonly Color FlameOrange = new(1f, 0.44f, 0.14f, 1f);
        private static readonly Color VenomGreen = new(0.24f, 0.94f, 0.46f, 1f);
        private static readonly Color ThunderViolet = new(0.70f, 0.36f, 1f, 1f);
        private static readonly Color[] ElementColors = [FlameOrange, VenomGreen, ThunderViolet];

        private sealed class RenderState
        {
            public float Visibility;
            public float Elapsed;
            public float Scale = 1f;
            public float PulseBoost;
        }

        private NCreature? _creatureNode;
        private ElementalLayerNode? _backLayer;
        private ElementalLayerNode? _frontLayer;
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

            if (node.GetNodeOrNull<NElementalCataclysmVfx>(NodeName) is { } vfx && IsInstanceValid(vfx))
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

            _backLayer = new ElementalLayerNode(_state, isFront: false)
            {
                Name = "WineFoxElementalCataclysmBack",
                Visible = false,
                ZIndex = 0,
            };
            backContainer.AddChildSafely(_backLayer);

            _frontLayer = new ElementalLayerNode(_state, isFront: true)
            {
                Name = "WineFoxElementalCataclysmFront",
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
            var active = entity is { IsAlive: true } && entity.HasPower<ElementalCataclysmPower>();
            if (DebugForcePreview && entity is { IsAlive: true, IsPlayer: true })
                active = true;

            var dt = (float)delta;
            var targetVis = active ? 1f : 0f;
            var speed = active ? 3.2f : 2.6f;
            _state.Visibility = Mathf.MoveToward(_state.Visibility, targetVis, dt * speed);
            _state.PulseBoost = Mathf.Max(0f, _state.PulseBoost - dt * 2.4f);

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

            var anchor = _creatureNode.GlobalPosition + new Vector2(0f, -12f * _state.Scale);
            _backLayer.GlobalPosition = anchor;
            _frontLayer.GlobalPosition = anchor;
            _backLayer.Visible = true;
            _frontLayer.Visible = true;
            _backLayer.QueueRedraw();
            _frontLayer.QueueRedraw();

            if (!active)
                return;

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.30f;
                SpawnAmbientEmber(anchor, _state.Scale);
            }
        }

        private void HideLayers()
        {
            if (_backLayer != null && IsInstanceValid(_backLayer))
                _backLayer.Visible = false;
            if (_frontLayer != null && IsInstanceValid(_frontLayer))
                _frontLayer.Visible = false;
        }

        private static void SpawnAmbientEmber(Vector2 anchor, float scale)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !IsInstanceValid(container))
                return;

            var idx = (int)(GD.Randi() % 3);
            var col = ElementColors[idx];
            var ang = (float)GD.RandRange(0.0, Mathf.Tau);
            var r = (float)GD.RandRange(65.0, 128.0) * scale;
            var pos = anchor + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.34f - 28f * scale);
            var vel = new Vector2((float)GD.RandRange(-22.0, 22.0), (float)GD.RandRange(-85.0, -40.0));

            PixelVfxPrimitives.SpawnPixelSpark(
                container,
                pos,
                vel,
                col,
                (float)GD.RandRange(0.75, 1.25),
                (float)GD.RandRange(0.45, 0.85),
                gravity: -18f,
                cross: idx == 2,
                flicker: true);
        }

        private sealed partial class ElementalLayerNode : Node2D
        {
            private readonly RenderState _state;
            private readonly bool _isFront;
            private readonly Vector2[] _arcBuf = new Vector2[24];
            private readonly Vector2[] _trailBuf = new Vector2[10];

            public ElementalLayerNode(RenderState state, bool isFront)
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
                var boost = 1f + _state.PulseBoost * 0.35f;

                if (!_isFront)
                    DrawGroundSigil(sc, alpha, boost);

                DrawOrbitingOrbs(sc, alpha, boost);
            }

            private void DrawGroundSigil(float sc, float alpha, float boost)
            {
                var rx = 132f * sc * (1f + _state.PulseBoost * 0.08f);
                var ry = rx * 0.30f;
                var rot = _state.Elapsed * 0.85f;

                for (var i = 0; i < 3; i++)
                {
                    var col = ElementColors[i];
                    var start = rot + Mathf.Tau * i / 3f;
                    var sweep = Mathf.Tau / 3f * 0.72f;
                    for (var s = 0; s < _arcBuf.Length; s++)
                    {
                        var a = start + sweep * s / (_arcBuf.Length - 1);
                        _arcBuf[s] = new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    }

                    DrawPolyline(_arcBuf, new Color(col.R, col.G, col.B, 0.24f * alpha * boost), 7.5f * sc, true);
                    DrawPolyline(_arcBuf, new Color(col.R, col.G, col.B, 0.76f * alpha * boost), 2.4f * sc, true);
                }

                var innerRx = rx * 0.74f;
                var innerRy = ry * 0.74f;
                var triRot = -_state.Elapsed * 0.55f;
                var tri = new Vector2[4];
                for (var i = 0; i < 3; i++)
                {
                    var a = triRot + Mathf.Tau * i / 3f;
                    tri[i] = new Vector2(Mathf.Cos(a) * innerRx, Mathf.Sin(a) * innerRy);
                }
                tri[3] = tri[0];
                DrawPolyline(tri, new Color(0.95f, 0.90f, 0.80f, 0.34f * alpha * boost), 1.6f * sc, true);
            }

            private void DrawOrbitingOrbs(float sc, float alpha, float boost)
            {
                var rx = 122f * sc;
                var ry = 36f * sc;
                var centerY = -74f * sc;

                for (var i = 0; i < 3; i++)
                {
                    var col = ElementColors[i];
                    var baseAng = _state.Elapsed * 1.95f + Mathf.Tau * i / 3f;
                    var zSign = Mathf.Sin(baseAng);
                    var isFrontOrb = zSign >= 0f;
                    if (isFrontOrb != _isFront)
                        continue;

                    var yWave = Mathf.Sin(_state.Elapsed * 2.6f + i * 2.1f) * 14f * sc;
                    var depthScale = Mathf.Lerp(0.76f, 1.12f, (zSign + 1f) * 0.5f);
                    var depthAlpha = isFrontOrb ? 0.95f : 0.58f;

                    for (var k = 0; k < _trailBuf.Length; k++)
                    {
                        var backA = baseAng - k * 0.11f;
                        var ky = Mathf.Sin(_state.Elapsed * 2.6f + i * 2.1f - k * 0.14f) * 14f * sc;
                        _trailBuf[k] = new Vector2(Mathf.Cos(backA) * rx, centerY + Mathf.Sin(backA) * ry + ky);
                    }

                    DrawPolyline(_trailBuf, new Color(col.R, col.G, col.B, 0.44f * depthAlpha * alpha * boost), 4.6f * sc * depthScale, true);

                    var pos = _trailBuf[0];
                    var orbR = 8.2f * sc * depthScale * (1f + _state.PulseBoost * 0.25f);
                    DrawCircle(pos, orbR * 2.1f, new Color(col.R, col.G, col.B, 0.24f * depthAlpha * alpha * boost));
                    DrawCircle(pos, orbR, new Color(col.R, col.G, col.B, 0.92f * depthAlpha * alpha));
                    DrawCircle(pos, orbR * 0.48f, new Color(1f, 0.98f, 0.94f, 0.95f * depthAlpha * alpha));
                }
            }
        }
    }
}
