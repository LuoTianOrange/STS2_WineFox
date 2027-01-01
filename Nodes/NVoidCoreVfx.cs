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
    public partial class NVoidCoreVfx : Node2D
    {
        public const string AttachmentId = "winefox_void_core_vfx";
        public const string NodeName = "WineFoxVoidCoreVfx";
        internal static bool DebugForcePreview { get; set; }

        private sealed class RenderState
        {
            public float Visibility;
            public float Elapsed;
            public float Scale = 1f;
            public float PulseBoost;
        }

        private NCreature? _creatureNode;
        private VoidCoreOrbNode? _orbNode;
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
            if (_orbNode != null && IsInstanceValid(_orbNode))
                _orbNode.QueueFreeSafely();
            _orbNode = null;
        }

        public static void PulseFor(Creature owner)
        {
            var node = owner.GetCreatureNode();
            if (node == null || !IsInstanceValid(node))
                return;

            if (node.GetNodeOrNull<NVoidCoreVfx>(NodeName) is { } vfx && IsInstanceValid(vfx))
                vfx._state.PulseBoost = 1f;
        }

        private void EnsureBuilt()
        {
            if (_orbNode != null && IsInstanceValid(_orbNode))
                return;

            var frontContainer = NCombatRoom.Instance?.CombatVfxContainer;
            if (frontContainer == null || !IsInstanceValid(frontContainer))
                return;

            _orbNode = new VoidCoreOrbNode(_state)
            {
                Name = "WineFoxVoidCoreOrb",
                Visible = false,
                ZIndex = 0,
            };
            frontContainer.AddChildSafely(_orbNode);
        }

        public override void _Process(double delta)
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
            {
                HideNode();
                return;
            }

            var entity = _creatureNode.Entity;
            var active = entity is { IsAlive: true } && entity.HasPower<VoidCorePower>();
            if (DebugForcePreview && entity is { IsAlive: true, IsPlayer: true })
                active = true;

            var dt = (float)delta;
            var targetVis = active ? 1f : 0f;
            var speed = active ? 3.2f : 2.6f;
            _state.Visibility = Mathf.MoveToward(_state.Visibility, targetVis, dt * speed);
            _state.PulseBoost = Mathf.Max(0f, _state.PulseBoost - dt * 2.2f);

            if (_state.Visibility <= 0.005f)
            {
                HideNode();
                return;
            }

            EnsureBuilt();
            if (_orbNode == null || !IsInstanceValid(_orbNode))
                return;

            _state.Elapsed += dt;
            _state.Scale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);

            var bob = Mathf.Sin(_state.Elapsed * 2.4f) * 7f * _state.Scale;
            var center = _creatureNode.VfxSpawnPosition + new Vector2(104f * _state.Scale, -48f * _state.Scale + bob);
            _orbNode.GlobalPosition = center;
            _orbNode.Visible = true;
            _orbNode.QueueRedraw();

            if (!active)
                return;

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.36f;
                SpawnVoidMote(center, _state.Scale);
            }
        }

        private void HideNode()
        {
            if (_orbNode != null && IsInstanceValid(_orbNode))
                _orbNode.Visible = false;
        }

        private static void SpawnVoidMote(Vector2 center, float scale)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !IsInstanceValid(container))
                return;

            var ang = (float)GD.RandRange(0.0, Mathf.Tau);
            var dist = (float)GD.RandRange(42.0, 74.0) * scale;
            var pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
            var inward = (center - pos).Normalized() * (float)GD.RandRange(52.0, 96.0);

            PixelVfxPrimitives.SpawnPixelSpark(
                container,
                pos,
                inward,
                GD.Randf() < 0.6f ? new Color(0.68f, 0.34f, 1f, 0.90f) : new Color(0.46f, 0.86f, 1f, 0.84f),
                (float)GD.RandRange(0.75, 1.15),
                (float)GD.RandRange(0.38, 0.65),
                gravity: 0f,
                cross: false,
                flicker: true);
        }

        private sealed partial class VoidCoreOrbNode : Node2D
        {
            private readonly RenderState _state;
            private readonly Vector2[] _ringBuf = new Vector2[32];
            private readonly Vector2[] _hexPoly = new Vector2[6];
            private readonly Vector2[] _hexRim = new Vector2[7];
            private readonly Vector2[] _shardPoly = new Vector2[4];

            public VoidCoreOrbNode(RenderState state)
            {
                _state = state;
            }

            public override void _Draw()
            {
                var alpha = _state.Visibility;
                if (alpha <= 0.005f)
                    return;

                var sc = _state.Scale;
                var pulse = 1f + _state.PulseBoost * 0.24f + 0.03f * Mathf.Sin(_state.Elapsed * 3.1f);
                var r = 24f * sc * pulse;

                DrawSplitOrbit(r * 2.15f, r * 0.56f, -0.44f, _state.Elapsed * 2.8f, new Color(0.66f, 0.34f, 1f, 0.72f * alpha), 2.3f * sc, frontPass: false);
                DrawSplitOrbit(r * 1.92f, r * 0.52f, 0.58f, -_state.Elapsed * 3.3f, new Color(0.44f, 0.84f, 1f, 0.64f * alpha), 1.9f * sc, frontPass: false);
                DrawShards(r, alpha, frontPass: false);

                DrawCircle(Vector2.Zero, r * 1.42f, new Color(0.50f, 0.18f, 0.92f, (0.22f + _state.PulseBoost * 0.20f) * alpha));
                DrawCircle(Vector2.Zero, r, new Color(0.05f, 0.02f, 0.12f, 0.94f * alpha));

                DrawHex(r * 0.86f, _state.Elapsed * 1.1f, new Color(0.32f, 0.12f, 0.64f, 0.44f * alpha), new Color(0.82f, 0.64f, 1f, 0.82f * alpha), 1.5f * sc);
                DrawHex(r * 0.48f, -_state.Elapsed * 1.8f, new Color(0.86f, 0.74f, 1f, (0.48f + _state.PulseBoost * 0.35f) * alpha), new Color(1f, 1f, 1f, 0.92f * alpha), 1.3f * sc);
                DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 32, new Color(0.76f, 0.48f, 1f, 0.94f * alpha), 2.2f * sc, true);

                DrawSplitOrbit(r * 2.15f, r * 0.56f, -0.44f, _state.Elapsed * 2.8f, new Color(0.74f, 0.46f, 1f, 0.92f * alpha), 2.5f * sc, frontPass: true);
                DrawSplitOrbit(r * 1.92f, r * 0.52f, 0.58f, -_state.Elapsed * 3.3f, new Color(0.52f, 0.90f, 1f, 0.82f * alpha), 2.0f * sc, frontPass: true);
                DrawShards(r, alpha, frontPass: true);
            }

            private void DrawHex(float radius, float rot, Color fill, Color outline, float width)
            {
                for (var i = 0; i < 6; i++)
                {
                    var a = rot + Mathf.Tau * i / 6f;
                    var pt = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
                    _hexPoly[i] = pt;
                    _hexRim[i] = pt;
                }
                _hexRim[6] = _hexPoly[0];
                DrawColoredPolygon(_hexPoly, fill);
                DrawPolyline(_hexRim, outline, width, true);
            }

            private void DrawSplitOrbit(float rx, float ry, float roll, float phase, Color color, float width, bool frontPass)
            {
                var cosR = Mathf.Cos(roll);
                var sinR = Mathf.Sin(roll);
                var run = 0;

                for (var i = 0; i < _ringBuf.Length; i++)
                {
                    var a = phase + Mathf.Tau * i / (_ringBuf.Length - 1);
                    var sinA = Mathf.Sin(a);
                    var inPass = frontPass ? sinA >= -0.04f : sinA <= 0.04f;
                    if (inPass)
                    {
                        var lx = Mathf.Cos(a) * rx;
                        var ly = sinA * ry;
                        _ringBuf[run++] = new Vector2(lx * cosR - ly * sinR, lx * sinR + ly * cosR);
                    }
                    else
                    {
                        if (run >= 2)
                            DrawPolyline(_ringBuf[..run], color, width, true);
                        run = 0;
                    }
                }

                if (run >= 2)
                    DrawPolyline(_ringBuf[..run], color, width, true);
            }

            private void DrawShards(float radius, float alpha, bool frontPass)
            {
                for (var i = 0; i < 5; i++)
                {
                    var a = _state.Elapsed * (i % 2 == 0 ? 1.45f : -1.15f) + Mathf.Tau * i / 5f;
                    var sinA = Mathf.Sin(a);
                    var isFront = sinA >= 0f;
                    if (isFront != frontPass)
                        continue;

                    var dist = radius * (1.75f + (i % 3) * 0.34f);
                    var pos = new Vector2(Mathf.Cos(a) * dist, sinA * dist * 0.45f + Mathf.Cos(a * 2f + i) * 6f);
                    var sz = (4.2f + (i % 2) * 2.2f) * _state.Scale;
                    var spin = _state.Elapsed * 2.2f + i;
                    var dir = new Vector2(Mathf.Cos(spin), Mathf.Sin(spin));
                    var perp = new Vector2(-dir.Y, dir.X);

                    _shardPoly[0] = pos + dir * sz * 1.3f;
                    _shardPoly[1] = pos + perp * sz * 0.55f;
                    _shardPoly[2] = pos - dir * sz * 1.1f;
                    _shardPoly[3] = pos - perp * sz * 0.55f;

                    var da = isFront ? 0.92f : 0.52f;
                    DrawColoredPolygon(_shardPoly, new Color(0.68f, 0.42f, 1f, 0.78f * da * alpha));
                }
            }
        }
    }
}
