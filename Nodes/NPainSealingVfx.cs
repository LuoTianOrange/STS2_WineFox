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
    public partial class NPainSealingVfx : Node2D
    {
        public const string AttachmentId = "winefox_pain_sealing_vfx";
        public const string NodeName = "WineFoxPainSealingVfx";
        internal static bool DebugForcePreview { get; set; }

        private sealed class RenderState
        {
            public float Visibility;
            public float Elapsed;
            public float Scale = 1f;
            public float DeferPulse;
            public float ClearPulse;
            public float SettlePulse;
            public float DisplayDebtRatio;
            public int DeferredDamage;
        }

        private NCreature? _creatureNode;
        private PainSealingHaloNode? _backHaloNode;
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
            if (_backHaloNode != null && IsInstanceValid(_backHaloNode))
                _backHaloNode.QueueFreeSafely();
            _backHaloNode = null;
        }

        public static Vector2 ResolveHeartPosition(NCreature creatureNode)
        {
            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(creatureNode);
            return creatureNode.VfxSpawnPosition + new Vector2(0f, -26f * scale);
        }

        public static void PulseDeferFor(Creature owner)
        {
            if (FindFor(owner) is { } vfx)
                vfx._state.DeferPulse = 1f;
        }

        public static void PulseClearFor(Creature owner)
        {
            if (FindFor(owner) is { } vfx)
                vfx._state.ClearPulse = 1f;
        }

        public static void PulseSettleFor(Creature owner)
        {
            if (FindFor(owner) is { } vfx)
                vfx._state.SettlePulse = 1f;
        }

        private static NPainSealingVfx? FindFor(Creature owner)
        {
            var node = owner.GetCreatureNode();
            if (node == null || !IsInstanceValid(node))
                return null;

            return node.GetNodeOrNull<NPainSealingVfx>(NodeName) is { } vfx && IsInstanceValid(vfx)
                ? vfx
                : null;
        }

        private void EnsureBuilt()
        {
            if (_backHaloNode != null && IsInstanceValid(_backHaloNode))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            if (backContainer == null || !IsInstanceValid(backContainer))
                return;

            _backHaloNode = new PainSealingHaloNode(_state)
            {
                Name = "WineFoxPainSealingHaloBack",
                Visible = false,
                ZIndex = 0,
            };
            backContainer.AddChildSafely(_backHaloNode);
        }

        public override void _Process(double delta)
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
            {
                HideNode();
                return;
            }

            var entity = _creatureNode.Entity;
            var power = entity is { IsAlive: true } ? entity.GetPower<PainSealingPower>() : null;
            var active = power != null;
            if (DebugForcePreview && entity is { IsAlive: true, IsPlayer: true })
                active = true;

            var dt = (float)delta;
            var targetVis = active ? 1f : 0f;
            var speed = active ? 3.2f : 2.5f;
            _state.Visibility = Mathf.MoveToward(_state.Visibility, targetVis, dt * speed);
            _state.DeferPulse = Mathf.Max(0f, _state.DeferPulse - dt * 2.1f);
            _state.ClearPulse = Mathf.Max(0f, _state.ClearPulse - dt * 2.4f);
            _state.SettlePulse = Mathf.Max(0f, _state.SettlePulse - dt * 2.0f);
            _state.DeferredDamage = power?.TotalDeferredDamage ?? (DebugForcePreview ? 16 : 0);

            var targetDebtRatio = _state.DeferredDamage > 0
                ? Mathf.Clamp(0.18f + _state.DeferredDamage / 30f * 0.82f, 0f, 1f)
                : 0f;
            _state.DisplayDebtRatio = Mathf.MoveToward(_state.DisplayDebtRatio, targetDebtRatio, dt * 1.8f);

            if (_state.Visibility <= 0.005f)
            {
                HideNode();
                return;
            }

            EnsureBuilt();
            if (_backHaloNode == null || !IsInstanceValid(_backHaloNode))
                return;

            _state.Elapsed += dt;
            _state.Scale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);

            var bob = Mathf.Sin(_state.Elapsed * 1.6f) * 4.5f * _state.Scale;
            var center = ResolveHeartPosition(_creatureNode) + new Vector2(0f, bob);
            _backHaloNode.GlobalPosition = center;
            _backHaloNode.Visible = true;
            _backHaloNode.QueueRedraw();

            if (!active)
                return;

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                var hasDebt = _state.DeferredDamage > 0;
                _sparkTimer = hasDebt
                    ? (float)GD.RandRange(0.24, 0.42)
                    : (float)GD.RandRange(0.45, 0.78);
                var container = NCombatRoom.Instance?.BackCombatVfxContainer;
                if (container != null && IsInstanceValid(container))
                {
                    var ang = (float)GD.RandRange(0.0, Mathf.Tau);
                    var rx = 116f * _state.Scale;
                    var ry = 74f * _state.Scale;
                    var tilt = -0.38f;
                    var lx = Mathf.Cos(ang) * rx;
                    var ly = Mathf.Sin(ang) * ry;
                    var offset = new Vector2(
                        lx * Mathf.Cos(tilt) - ly * Mathf.Sin(tilt),
                        lx * Mathf.Sin(tilt) + ly * Mathf.Cos(tilt));
                    var col = hasDebt && GD.Randf() < 0.65f
                        ? new Color(0.92f, 0.42f, 0.58f, 0.84f)
                        : new Color(0.62f, 0.90f, 1f, 0.82f);
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        center + offset,
                        new Vector2((float)GD.RandRange(-14.0, 14.0), (float)GD.RandRange(-34.0, -12.0)),
                        col,
                        (float)GD.RandRange(0.55, 0.95) * _state.Scale,
                        (float)GD.RandRange(0.34, 0.62),
                        gravity: -8f,
                        cross: GD.Randf() < 0.5f,
                        flicker: true);
                }
            }
        }

        private void HideNode()
        {
            if (_backHaloNode != null && IsInstanceValid(_backHaloNode))
                _backHaloNode.Visible = false;
        }

        private sealed partial class PainSealingHaloNode : Node2D
        {
            private const int RingSegments = 72;
            private readonly RenderState _state;
            private readonly Vector2[] _outerPts = new Vector2[RingSegments + 1];
            private readonly Vector2[] _innerPts = new Vector2[RingSegments + 1];

            public PainSealingHaloNode(RenderState state)
            {
                _state = state;
            }

            public override void _Draw()
            {
                var vis = _state.Visibility;
                if (vis <= 0.01f)
                    return;

                var t = _state.Elapsed;
                var sc = _state.Scale;
                var debt = _state.DisplayDebtRatio;
                var breath = Mathf.Sin(t * Mathf.Lerp(1.3f, 2.2f, debt)) * 0.025f;
                var boost = 1f + breath + _state.DeferPulse * 0.10f + _state.SettlePulse * 0.10f;

                var tilt = -0.38f + Mathf.Sin(t * 0.85f) * 0.025f;
                var rx = 118f * sc * vis * boost;
                var ry = 76f * sc * vis * boost;
                var innerRx = rx * 0.84f;
                var innerRy = ry * 0.84f;

                DrawSetTransform(Vector2.Zero, tilt);

                var auraAlpha = (0.06f + 0.07f * debt + 0.10f * _state.DeferPulse) * vis;
                DrawCircle(Vector2.Zero, rx * 0.86f, new Color(0.76f, 0.32f, 0.54f, auraAlpha * 0.65f));

                for (var i = 0; i <= RingSegments; i++)
                {
                    var a = Mathf.Tau * i / RingSegments;
                    var ca = Mathf.Cos(a);
                    var sa = Mathf.Sin(a);
                    _outerPts[i] = new Vector2(ca * rx, sa * ry);
                    _innerPts[i] = new Vector2(ca * innerRx, sa * innerRy);
                }

                var iceCol = new Color(0.58f, 0.89f, 1f, (0.58f + 0.24f * _state.ClearPulse) * vis);
                var iceGlow = new Color(0.46f, 0.76f, 1f, 0.18f * vis);
                var silverCore = new Color(0.95f, 0.98f, 1f, 0.68f * vis);

                DrawPolyline(_outerPts, iceGlow, 9.0f * sc, true);
                DrawPolyline(_outerPts, iceCol, 2.2f * sc, true);
                DrawPolyline(_outerPts, silverCore, 1.0f * sc, true);

                var innerCol = new Color(0.78f, 0.86f, 1f, 0.34f * vis);
                DrawPolyline(_innerPts, innerCol, 1.3f * sc, true);

                const int tickCount = 16;
                var tickSpin = t * 0.24f;
                for (var i = 0; i < tickCount; i++)
                {
                    var a = Mathf.Tau * i / tickCount + tickSpin;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var p0 = new Vector2(dir.X * innerRx, dir.Y * innerRy);
                    var len = i % 4 == 0 ? 1.02f : 0.93f;
                    var p1 = new Vector2(dir.X * rx * len, dir.Y * ry * len);
                    var tickColor = i % 4 == 0
                        ? new Color(1f, 0.90f, 0.68f, 0.62f * vis)
                        : new Color(0.68f, 0.92f, 1f, 0.38f * vis);
                    DrawLine(p0, p1, tickColor, (i % 4 == 0 ? 1.8f : 1.1f) * sc, true);
                }

                if (debt > 0.005f)
                {
                    DrawRoseInfusionArc(rx, ry, debt, vis, sc);
                    DrawRoseInfusionArc(innerRx, innerRy, debt, vis * 0.72f, sc * 0.8f);
                }

                if (_state.ClearPulse > 0.02f)
                {
                    var cp = _state.ClearPulse;
                    var expand = 1f + (1f - cp) * 0.22f;
                    for (var i = 0; i < RingSegments; i++)
                    {
                        DrawLine(
                            _outerPts[i] * expand,
                            _outerPts[i + 1] * expand,
                            new Color(0.66f, 0.96f, 1f, 0.64f * cp * vis),
                            2.2f * sc,
                            true);
                    }
                }

                if (_state.SettlePulse > 0.02f)
                {
                    var sp = _state.SettlePulse;
                    var expand = 1f + (1f - sp) * 0.26f;
                    for (var i = 0; i < RingSegments; i++)
                    {
                        DrawLine(
                            _outerPts[i] * expand,
                            _outerPts[i + 1] * expand,
                            new Color(0.94f, 0.42f, 0.58f, 0.72f * sp * vis),
                            2.8f * sc,
                            true);
                    }
                }

                var knotTopRight = new Vector2(rx, 0f);
                var knotBottomLeft = new Vector2(-rx, 0f);
                DrawSealKnot(knotTopRight, sc * vis, vis, debt, t);
                DrawSealKnot(knotBottomLeft, sc * vis * 0.86f, vis, debt, -t);

                DrawSetTransform(Vector2.Zero, 0f);
            }

            private void DrawRoseInfusionArc(float rx, float ry, float debt, float vis, float sc)
            {
                var halfSpan = Mathf.Pi * Mathf.Clamp(debt, 0f, 1f);
                var steps = Math.Max(8, (int)(36 * debt));
                var roseGlow = new Color(0.92f, 0.36f, 0.54f, (0.34f + 0.26f * _state.DeferPulse) * vis);
                var roseMain = new Color(0.96f, 0.48f, 0.64f, (0.82f + 0.16f * _state.DeferPulse) * vis);
                var roseCore = new Color(1f, 0.86f, 0.91f, 0.78f * vis);

                DrawEllipseArc(rx, ry, -halfSpan, halfSpan, steps, roseGlow, 8.2f * sc);
                DrawEllipseArc(rx, ry, -halfSpan, halfSpan, steps, roseMain, 2.8f * sc);
                DrawEllipseArc(rx, ry, -halfSpan, halfSpan, steps, roseCore, 1.1f * sc);
            }

            private void DrawEllipseArc(float rx, float ry, float startAngle, float endAngle, int steps, Color col, float width)
            {
                var prev = new Vector2(Mathf.Cos(startAngle) * rx, Mathf.Sin(startAngle) * ry);
                for (var i = 1; i <= steps; i++)
                {
                    var a = Mathf.Lerp(startAngle, endAngle, (float)i / steps);
                    var pt = new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    DrawLine(prev, pt, col, width, true);
                    prev = pt;
                }
            }

            private void DrawSealKnot(Vector2 pos, float s, float vis, float debt, float t)
            {
                var pulse = 1f + Mathf.Sin(t * 2.6f) * 0.08f + _state.DeferPulse * 0.26f + _state.ClearPulse * 0.18f;
                var outerR = 14f * s * pulse;
                var innerR = 7.5f * s * pulse;

                var glowCol = debt > 0.05f
                    ? new Color(0.94f, 0.44f, 0.60f, (0.28f + 0.26f * debt + 0.24f * _state.DeferPulse) * vis)
                    : new Color(0.58f, 0.90f, 1f, 0.24f * vis);
                DrawCircle(pos, outerR * 1.45f, glowCol);

                Vector2[] outerDiamond =
                [
                    pos + new Vector2(0f, -outerR),
                    pos + new Vector2(outerR * 0.78f, 0f),
                    pos + new Vector2(0f, outerR),
                    pos + new Vector2(-outerR * 0.78f, 0f),
                    pos + new Vector2(0f, -outerR),
                ];

                Vector2[] crossDiamond =
                [
                    pos + new Vector2(0f, -innerR * 1.15f),
                    pos + new Vector2(innerR * 1.15f, 0f),
                    pos + new Vector2(0f, innerR * 1.15f),
                    pos + new Vector2(-innerR * 1.15f, 0f),
                    pos + new Vector2(0f, -innerR * 1.15f),
                ];

                var rimCol = debt > 0.05f
                    ? new Color(1f, 0.76f, 0.84f, 0.92f * vis)
                    : new Color(0.72f, 0.94f, 1f, 0.90f * vis);
                var goldCol = new Color(1f, 0.88f, 0.56f, 0.88f * vis);

                DrawColoredPolygon(
                    [outerDiamond[0], outerDiamond[1], outerDiamond[2], outerDiamond[3]],
                    new Color(0.18f, 0.12f, 0.30f, 0.68f * vis));
                DrawPolyline(outerDiamond, rimCol, 1.8f * s, true);
                DrawPolyline(crossDiamond, goldCol, 1.3f * s, true);

                DrawLine(pos + new Vector2(-outerR * 1.35f, 0f), pos + new Vector2(outerR * 1.35f, 0f), rimCol, 1.2f * s, true);
                DrawLine(pos + new Vector2(0f, -outerR * 1.35f), pos + new Vector2(0f, outerR * 1.35f), rimCol, 1.2f * s, true);

                DrawCircle(pos, 2.6f * s, new Color(1f, 0.97f, 1f, 0.96f * vis));
            }
        }
    }
}
