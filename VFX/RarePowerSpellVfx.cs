using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Nodes;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static partial class RarePowerSpellVfx
    {
        private static readonly Color FlameOrange = new(1f, 0.44f, 0.14f, 1f);
        private static readonly Color VenomGreen = new(0.24f, 0.94f, 0.46f, 1f);
        private static readonly Color ThunderViolet = new(0.70f, 0.36f, 1f, 1f);
        private static readonly Color VoidPurple = new(0.66f, 0.32f, 1f, 1f);
        private static readonly Color VoidCyan = new(0.42f, 0.84f, 1f, 1f);
        private static readonly Color MirrorIce = new(0.56f, 0.88f, 1f, 1f);
        private static readonly Color SealingRose = new(0.88f, 0.36f, 0.54f, 1f);
        private static readonly Color SealingGold = new(0.98f, 0.84f, 0.46f, 1f);

        public static void PlayElementalCataclysmCast(Creature caster, IReadOnlyList<Creature>? enemies = null)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var casterNode = caster.GetCreatureNode();
            if (casterNode == null || !GodotObject.IsInstanceValid(casterNode))
                return;

            var center = casterNode.VfxSpawnPosition;
            container.AddChildSafely(new ElementalCataclysmCastNode(center) { ZIndex = 1 });

            PixelVfxPrimitives.SpawnMuzzleFlash(
                container,
                center,
                new Color(1f, 0.96f, 0.86f, 0.96f),
                new Color(1f, 0.48f, 0.16f, 0.80f),
                1.55f,
                0.30f);

            PixelVfxPrimitives.SpawnGroundShockwave(
                container,
                center + new Vector2(0f, 36f),
                new Color(1f, 0.46f, 0.16f, 0.88f),
                185f,
                52f,
                0.42f,
                4.2f,
                0.24f);

            PixelVfxPrimitives.SpawnGroundShockwave(
                container,
                center + new Vector2(0f, 36f),
                new Color(0.28f, 0.95f, 0.48f, 0.80f),
                145f,
                40f,
                0.36f,
                3.2f,
                0.20f);

            for (var i = 0; i < 15; i++)
            {
                var ang = Mathf.Tau * i / 15f + (float)GD.RandRange(-0.2, 0.2);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(130.0, 290.0);
                var col = i % 3 == 0 ? FlameOrange : i % 3 == 1 ? VenomGreen : ThunderViolet;
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    center,
                    vel,
                    col,
                    (float)GD.RandRange(1.1, 1.6),
                    (float)GD.RandRange(0.32, 0.56),
                    gravity: -35f,
                    cross: i % 2 == 0,
                    flicker: true);
            }

            if (enemies != null)
            {
                foreach (var enemy in enemies)
                {
                    if (enemy.IsAlive)
                        PlayElementalCataclysmDebuffPulse(enemy);
                }
            }

            NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
        }

        public static void PlayElementalCataclysmDebuffPulse(Creature target)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var node = target.GetCreatureNode();
            if (node == null || !GodotObject.IsInstanceValid(node))
                return;

            var pos = node.VfxSpawnPosition;
            container.AddChildSafely(new ElementalDebuffPulseNode(pos) { ZIndex = 1 });

            for (var i = 0; i < 6; i++)
            {
                var ang = Mathf.Tau * i / 6f + (float)GD.RandRange(-0.28, 0.28);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(85.0, 185.0);
                var col = i % 3 == 0 ? FlameOrange : i % 3 == 1 ? VenomGreen : ThunderViolet;
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    pos,
                    vel,
                    col,
                    (float)GD.RandRange(0.9, 1.35),
                    (float)GD.RandRange(0.24, 0.40),
                    gravity: -25f,
                    cross: i % 2 == 0,
                    flicker: true);
            }
        }

        public static void PlayElementalCataclysmBurnTrigger(Creature target)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var node = target.GetCreatureNode();
            if (node == null || !GodotObject.IsInstanceValid(node))
                return;

            var pos = node.VfxSpawnPosition;
            container.AddChildSafely(new CataclysmBurnFlareNode(pos) { ZIndex = 1 });

            for (var i = 0; i < 8; i++)
            {
                var offset = new Vector2((float)GD.RandRange(-36.0, 36.0), (float)GD.RandRange(-8.0, 32.0));
                var vel = new Vector2((float)GD.RandRange(-45.0, 45.0), (float)GD.RandRange(-210.0, -95.0));
                var col = i % 3 == 0
                    ? new Color(1f, 0.85f, 0.35f, 0.96f)
                    : i % 3 == 1
                        ? FlameOrange
                        : ThunderViolet;
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    pos + offset,
                    vel,
                    col,
                    (float)GD.RandRange(1.0, 1.5),
                    (float)GD.RandRange(0.28, 0.48),
                    gravity: -40f,
                    cross: false,
                    flicker: true);
            }
        }

        public static void PlayVoidCoreCast(Creature caster)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var casterNode = caster.GetCreatureNode();
            if (casterNode == null || !GodotObject.IsInstanceValid(casterNode))
                return;

            var center = casterNode.VfxSpawnPosition + new Vector2(18f, -14f);
            container.AddChildSafely(new VoidCoreCastNode(center) { ZIndex = 1 });

            PixelVfxPrimitives.SpawnMuzzleFlash(
                container,
                center,
                new Color(0.95f, 0.88f, 1f, 0.92f),
                new Color(0.56f, 0.24f, 0.95f, 0.78f),
                1.35f,
                0.28f);

            for (var i = 0; i < 12; i++)
            {
                var ang = Mathf.Tau * i / 12f + (float)GD.RandRange(-0.22, 0.22);
                var spawn = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(85.0, 155.0);
                var inward = (center - spawn).Normalized() * (float)GD.RandRange(150.0, 260.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    spawn,
                    inward,
                    i % 2 == 0 ? VoidPurple : VoidCyan,
                    (float)GD.RandRange(0.95, 1.45),
                    (float)GD.RandRange(0.28, 0.48),
                    gravity: 0f,
                    cross: i % 3 == 0,
                    flicker: true);
            }

            NGame.Instance?.ScreenShake(ShakeStrength.VeryWeak, ShakeDuration.Short);
        }

        public static void PlayVoidCoreExhaustPulse(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var node = owner.GetCreatureNode();
            if (node == null || !GodotObject.IsInstanceValid(node))
                return;

            var center = node.VfxSpawnPosition + new Vector2(0f, -10f);
            container.AddChildSafely(new VoidCoreExhaustPulseNode(center) { ZIndex = 1 });

            for (var i = 0; i < 6; i++)
            {
                var ang = Mathf.Lerp(-2.45f, -0.65f, i / 5f) + (float)GD.RandRange(-0.14, 0.14);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(145.0, 240.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    center,
                    vel,
                    i % 2 == 0 ? VoidPurple : new Color(0.74f, 0.92f, 1f, 0.96f),
                    (float)GD.RandRange(0.95, 1.35),
                    (float)GD.RandRange(0.24, 0.42),
                    gravity: -20f,
                    cross: i % 2 == 0,
                    flicker: true);
            }
        }

        public static void PlayMirrorArrayCast(Creature caster)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var casterNode = caster.GetCreatureNode();
            if (casterNode == null || !GodotObject.IsInstanceValid(casterNode))
                return;

            var center = casterNode.VfxSpawnPosition + new Vector2(0f, -12f);
            container.AddChildSafely(new MirrorArrayCastNode(center) { ZIndex = 1 });

            PixelVfxPrimitives.SpawnMuzzleFlash(
                container,
                center,
                Colors.White,
                new Color(0.54f, 0.88f, 1f, 0.82f),
                1.40f,
                0.28f);

            for (var i = 0; i < 12; i++)
            {
                var ang = Mathf.Tau * i / 12f + (float)GD.RandRange(-0.16, 0.16);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(105.0, 225.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    center,
                    vel,
                    i % 2 == 0 ? Colors.White : MirrorIce,
                    (float)GD.RandRange(0.95, 1.45),
                    (float)GD.RandRange(0.30, 0.50),
                    gravity: 0f,
                    cross: true,
                    flicker: true);
            }
        }

        public static void PlayMirrorArrayTrigger(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var node = owner.GetCreatureNode();
            if (node == null || !GodotObject.IsInstanceValid(node))
                return;

            var center = node.VfxSpawnPosition + new Vector2(0f, -18f);
            container.AddChildSafely(new MirrorArrayTriggerNode(center) { ZIndex = 1 });

            for (var i = 0; i < 6; i++)
            {
                var dir = i % 2 == 0 ? -1f : 1f;
                var start = center + new Vector2(dir * 52f, (float)GD.RandRange(-24.0, 24.0));
                var vel = new Vector2(-dir * (float)GD.RandRange(55.0, 110.0), (float)GD.RandRange(-160.0, -70.0));
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    start,
                    vel,
                    i % 2 == 0 ? Colors.White : MirrorIce,
                    (float)GD.RandRange(0.9, 1.3),
                    (float)GD.RandRange(0.24, 0.40),
                    gravity: 0f,
                    cross: true,
                    flicker: true);
            }
        }

        private static void DrawHexPolygon(CanvasItem item, Vector2 center, float radius, float rotation, Color fill, Color outline, float outlineWidth)
        {
            var poly = new Vector2[6];
            var rim = new Vector2[7];
            for (var i = 0; i < 6; i++)
            {
                var a = rotation + Mathf.Tau * i / 6f;
                var pt = center + new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
                poly[i] = pt;
                rim[i] = pt;
            }

            rim[6] = poly[0];
            if (fill.A > 0.005f)
                item.DrawColoredPolygon(poly, fill);
            if (outline.A > 0.005f)
                item.DrawPolyline(rim, outline, outlineWidth, true);
        }

        private sealed partial class ElementalCataclysmCastNode : Node2D
        {
            private float _elapsed;
            private const float Duration = 0.82f;
            private readonly Vector2[] _spiralBuf = new Vector2[24];
            private readonly Vector2[] _boltBuf = new Vector2[7];

            public ElementalCataclysmCastNode(Vector2 center)
            {
                GlobalPosition = center;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var open = 1f - Mathf.Pow(1f - Mathf.Clamp(t * 2.6f, 0f, 1f), 3f);
                var fade = t < 0.65f ? 1f : 1f - Mathf.Pow((t - 0.65f) / 0.35f, 1.8f);
                var alpha = open * fade;
                if (alpha <= 0.005f)
                    return;

                var radius = Mathf.Lerp(42f, 142f, open) * Mathf.Lerp(1f, 1.18f, t);
                Color[] cols = [FlameOrange, VenomGreen, ThunderViolet];

                for (var s = 0; s < 3; s++)
                {
                    var baseAng = Mathf.Tau * s / 3f + _elapsed * 6.4f;
                    var col = cols[s];
                    for (var i = 0; i < _spiralBuf.Length; i++)
                    {
                        var f = (float)i / (_spiralBuf.Length - 1);
                        var a = baseAng + f * 3.1f;
                        var r = radius * Mathf.Lerp(0.32f, 1.12f, f);
                        var y = Mathf.Lerp(38f, -115f, f) * open + Mathf.Sin(a) * r * 0.28f;
                        var x = Mathf.Cos(a) * r;
                        _spiralBuf[i] = new Vector2(x, y);
                    }

                    DrawPolyline(_spiralBuf, new Color(col.R, col.G, col.B, 0.30f * alpha), 9.5f * fade + 1.5f, true);
                    DrawPolyline(_spiralBuf, new Color(col.R, col.G, col.B, 0.92f * alpha), 3.2f * fade + 0.8f, true);
                }

                var triR = radius * 0.78f;
                var triRot = -_elapsed * 2.8f;
                var triPts = new Vector2[4];
                for (var k = 0; k < 3; k++)
                {
                    var a = triRot + Mathf.Tau * k / 3f;
                    triPts[k] = new Vector2(Mathf.Cos(a) * triR, Mathf.Sin(a) * triR * 0.36f + 32f);
                }
                triPts[3] = triPts[0];
                DrawPolyline(triPts, new Color(1f, 0.94f, 0.78f, 0.68f * alpha), 2.2f, true);

                var tick = Mathf.FloorToInt(_elapsed * 14f);
                for (var b = 0; b < 3; b++)
                {
                    var col = cols[b];
                    var dirAng = Mathf.Tau * b / 3f + tick * 0.95f;
                    for (var k = 0; k < _boltBuf.Length; k++)
                    {
                        var f = (float)k / (_boltBuf.Length - 1);
                        var r = Mathf.Lerp(26f, radius * 1.25f, f);
                        var jitter = (k == 0 || k == _boltBuf.Length - 1) ? 0f : Mathf.Sin(tick * 3.1f + k * 5.2f + b * 2f) * 16f;
                        var ca = Mathf.Cos(dirAng);
                        var sa = Mathf.Sin(dirAng);
                        _boltBuf[k] = new Vector2(ca * r - sa * jitter, sa * r * 0.65f + ca * jitter - 16f);
                    }

                    DrawPolyline(_boltBuf, new Color(col.R, col.G, col.B, 0.78f * alpha), 2.0f, true);
                }
            }
        }

        private sealed partial class ElementalDebuffPulseNode : Node2D
        {
            private float _elapsed;
            private const float Duration = 0.36f;

            public ElementalDebuffPulseNode(Vector2 pos)
            {
                GlobalPosition = pos;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var ease = 1f - Mathf.Pow(1f - t, 3f);
                var alpha = 1f - t * t;
                var r = Mathf.Lerp(18f, 76f, ease);
                var rot = _elapsed * 5.5f;

                Color[] cols = [FlameOrange, VenomGreen, ThunderViolet];
                for (var i = 0; i < 3; i++)
                {
                    var a0 = rot + Mathf.Tau * i / 3f;
                    var a1 = rot + Mathf.Tau * ((i + 1) % 3) / 3f;
                    var p0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r;
                    var p1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                    var c = cols[i];
                    DrawLine(p0, p1, new Color(c.R, c.G, c.B, 0.88f * alpha), 3.0f * alpha + 0.8f, true);
                    DrawCircle(p0, 5.2f * alpha + 1.2f, new Color(c.R, c.G, c.B, 0.95f * alpha));
                }

                DrawArc(Vector2.Zero, r * 0.82f, 0f, Mathf.Tau, 28, new Color(1f, 0.92f, 0.78f, 0.50f * alpha), 1.8f, true);
            }
        }

        private sealed partial class CataclysmBurnFlareNode : Node2D
        {
            private float _elapsed;
            private const float Duration = 0.42f;

            public CataclysmBurnFlareNode(Vector2 pos)
            {
                GlobalPosition = pos;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var ease = 1f - Mathf.Pow(1f - t, 2.4f);
                var alpha = 1f - t * t;
                var rx = Mathf.Lerp(26f, 84f, ease);
                var ry = rx * 0.34f;
                var baseOffset = new Vector2(0f, 24f);

                DrawArc(baseOffset, rx, 0f, Mathf.Tau, 30, new Color(1f, 0.42f, 0.12f, 0.78f * alpha), 4.0f * alpha + 1f, true);

                for (var i = 0; i < 6; i++)
                {
                    var a = Mathf.Tau * i / 6f + _elapsed * 3.8f;
                    var bx = Mathf.Cos(a) * rx * 0.72f;
                    var by = Mathf.Sin(a) * ry + 20f;
                    var h = Mathf.Lerp(32f, 118f, ease) * (0.75f + 0.25f * (i % 2));
                    var tip = new Vector2(bx * 0.78f, by - h);
                    var halfW = (11f - t * 6f);
                    Vector2[] tongue =
                    [
                        new Vector2(bx - halfW, by),
                        tip,
                        new Vector2(bx + halfW, by),
                    ];
                    var c = i % 3 == 0 ? ThunderViolet : FlameOrange;
                    DrawColoredPolygon(tongue, new Color(c.R, c.G, c.B, 0.68f * alpha));
                }
            }
        }

        private sealed partial class VoidCoreCastNode : Node2D
        {
            private float _elapsed;
            private const float Duration = 0.88f;
            private readonly Vector2[] _ringBuf = new Vector2[32];

            public VoidCoreCastNode(Vector2 center)
            {
                GlobalPosition = center;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var open = 1f - Mathf.Pow(1f - Mathf.Clamp(t * 2.8f, 0f, 1f), 3f);
                var shrink = t < 0.68f ? 1f : Mathf.Lerp(1f, 0.12f, Mathf.Pow((t - 0.68f) / 0.32f, 2f));
                var alpha = t < 0.76f ? open : Mathf.Clamp((1f - t) / 0.24f, 0f, 1f);
                if (alpha <= 0.005f)
                    return;

                var r = 46f * open * shrink;

                for (var i = 0; i < 6; i++)
                {
                    var ang = Mathf.Tau * i / 6f + _elapsed * 1.15f;
                    var dist = Mathf.Lerp(135f, 92f, open) * Mathf.Lerp(1f, 0.55f, 1f - shrink);
                    var pos = new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist * 0.74f);
                    DrawHexPolygon(
                        this,
                        pos,
                        20f * open,
                        ang + 0.5f,
                        new Color(0.32f, 0.22f, 0.65f, 0.24f * alpha),
                        new Color(0.56f, 0.82f, 1f, 0.82f * alpha),
                        1.8f);
                }

                DrawOrbitRing(r * 2.05f, r * 0.58f, -0.42f, _elapsed * 4.5f, new Color(0.68f, 0.36f, 1f, 0.88f * alpha), 3.0f);
                DrawOrbitRing(r * 1.85f, r * 0.54f, 0.52f, -_elapsed * 5.2f, new Color(0.45f, 0.82f, 1f, 0.75f * alpha), 2.4f);

                DrawCircle(Vector2.Zero, r * 1.32f, new Color(0.52f, 0.20f, 0.92f, 0.26f * alpha));
                DrawCircle(Vector2.Zero, r, new Color(0.06f, 0.02f, 0.14f, 0.94f * alpha));
                DrawHexPolygon(
                    this,
                    Vector2.Zero,
                    r * 0.88f,
                    _elapsed * 1.6f,
                    new Color(0.34f, 0.14f, 0.64f, 0.42f * alpha),
                    new Color(0.84f, 0.68f, 1f, 0.88f * alpha),
                    1.9f);
                DrawHexPolygon(
                    this,
                    Vector2.Zero,
                    r * 0.48f,
                    -_elapsed * 2.4f,
                    new Color(0.88f, 0.76f, 1f, 0.55f * alpha),
                    new Color(1f, 1f, 1f, 0.95f * alpha),
                    1.6f);
                DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 40, new Color(0.78f, 0.52f, 1f, 0.96f * alpha), 2.6f, true);
            }

            private void DrawOrbitRing(float rx, float ry, float roll, float phase, Color color, float width)
            {
                var cosR = Mathf.Cos(roll);
                var sinR = Mathf.Sin(roll);
                for (var i = 0; i < _ringBuf.Length; i++)
                {
                    var a = phase + Mathf.Tau * i / (_ringBuf.Length - 1);
                    var lx = Mathf.Cos(a) * rx;
                    var ly = Mathf.Sin(a) * ry;
                    _ringBuf[i] = new Vector2(lx * cosR - ly * sinR, lx * sinR + ly * cosR);
                }

                DrawPolyline(_ringBuf, color, width, true);
            }
        }

        private sealed partial class VoidCoreExhaustPulseNode : Node2D
        {
            private float _elapsed;
            private const float Duration = 0.44f;

            public VoidCoreExhaustPulseNode(Vector2 center)
            {
                GlobalPosition = center;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var alpha = 1f - t * t;

                for (var i = 0; i < 3; i++)
                {
                    var ang = Mathf.Tau * i / 3f + 0.4f + t * 2.2f;
                    var dist = Mathf.Lerp(96f, 6f, Mathf.Clamp(t * 1.9f, 0f, 1f));
                    var cardAlpha = t < 0.55f ? 1f - t * 1.4f : 0f;
                    if (cardAlpha > 0.02f)
                    {
                        var pos = new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist * 0.72f);
                        var cardRect = new Rect2(pos - new Vector2(7f, 10f), new Vector2(14f, 20f));
                        DrawRect(cardRect, new Color(0.16f, 0.08f, 0.30f, 0.85f * cardAlpha), true);
                        DrawRect(cardRect, new Color(0.76f, 0.50f, 1f, 0.95f * cardAlpha), false, 1.5f);
                    }
                }

                var shieldEase = 1f - Mathf.Pow(1f - t, 2.5f);
                var hexR = Mathf.Lerp(26f, 92f, shieldEase);
                DrawHexPolygon(
                    this,
                    Vector2.Zero,
                    hexR,
                    t * 0.55f,
                    new Color(0.36f, 0.58f, 0.98f, 0.14f * alpha),
                    new Color(0.56f, 0.86f, 1f, 0.86f * alpha),
                    2.8f * alpha + 0.8f);

                DrawCircle(Vector2.Zero, Mathf.Lerp(20f, 6f, t), new Color(0.72f, 0.42f, 1f, 0.78f * alpha));
            }
        }

        private sealed partial class MirrorArrayCastNode : Node2D
        {
            private float _elapsed;
            private const float Duration = 0.86f;

            public MirrorArrayCastNode(Vector2 center)
            {
                GlobalPosition = center;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var open = 1f - Mathf.Pow(1f - Mathf.Clamp(t * 2.8f, 0f, 1f), 3f);
                var fade = t < 0.64f ? 1f : 1f - Mathf.Pow((t - 0.64f) / 0.36f, 1.7f);
                var alpha = open * fade;
                if (alpha <= 0.005f)
                    return;

                var orbitR = Mathf.Lerp(54f, 126f, open);
                var rot = _elapsed * 0.95f;
                var centers = new Vector2[6];

                for (var i = 0; i < 6; i++)
                {
                    var a = rot + Mathf.Tau * i / 6f;
                    centers[i] = new Vector2(Mathf.Cos(a) * orbitR, Mathf.Sin(a) * orbitR * 0.78f);
                }

                for (var i = 0; i < 6; i++)
                {
                    var p0 = centers[i];
                    var p1 = centers[(i + 2) % 6];
                    DrawLine(p0, p1, new Color(0.56f, 0.88f, 1f, 0.45f * alpha), 3.6f, true);
                    DrawLine(p0, p1, new Color(1f, 1f, 1f, 0.85f * alpha), 1.4f, true);
                }

                for (var i = 0; i < 6; i++)
                {
                    var c = centers[i];
                    var mirrorR = 23f * open;
                    DrawHexPolygon(
                        this,
                        c,
                        mirrorR,
                        rot * 1.4f + i * 0.5f,
                        new Color(0.72f, 0.93f, 1f, 0.34f * alpha),
                        new Color(0.92f, 0.98f, 1f, 0.94f * alpha),
                        2.1f);
                    DrawLine(
                        c + new Vector2(-mirrorR * 0.45f, -mirrorR * 0.35f),
                        c + new Vector2(mirrorR * 0.45f, mirrorR * 0.35f),
                        new Color(1f, 1f, 1f, 0.72f * alpha),
                        1.4f,
                        true);
                }

                var diamondR = 30f * open;
                Vector2[] diamond =
                [
                    new Vector2(0f, -diamondR * 1.25f),
                    new Vector2(diamondR * 0.82f, 0f),
                    new Vector2(0f, diamondR * 1.25f),
                    new Vector2(-diamondR * 0.82f, 0f),
                ];
                DrawColoredPolygon(diamond, new Color(0.68f, 0.92f, 1f, 0.48f * alpha));
                DrawPolyline([diamond[0], diamond[1], diamond[2], diamond[3], diamond[0]], new Color(1f, 1f, 1f, 0.96f * alpha), 2.2f, true);
                DrawLine(diamond[0], diamond[2], new Color(0.88f, 0.97f, 1f, 0.75f * alpha), 1.2f, true);
                DrawLine(diamond[1], diamond[3], new Color(0.88f, 0.97f, 1f, 0.75f * alpha), 1.2f, true);
            }
        }

        private sealed partial class MirrorArrayTriggerNode : Node2D
        {
            private float _elapsed;
            private const float Duration = 0.46f;

            public MirrorArrayTriggerNode(Vector2 center)
            {
                GlobalPosition = center;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var open = 1f - Mathf.Pow(1f - Mathf.Clamp(t * 3.2f, 0f, 1f), 2.5f);
                var alpha = 1f - t * t;
                var sep = Mathf.Lerp(32f, 76f, open);
                var r = 24f * open;

                var left = new Vector2(-sep, -6f);
                var right = new Vector2(sep, -6f);

                DrawLine(left, right, new Color(0.56f, 0.88f, 1f, 0.62f * alpha), 5.0f * alpha + 1.2f, true);
                DrawLine(left, right, new Color(1f, 1f, 1f, 0.96f * alpha), 2.0f, true);

                DrawHexPolygon(
                    this,
                    left,
                    r,
                    0.5f + t * 0.8f,
                    new Color(0.72f, 0.94f, 1f, 0.36f * alpha),
                    new Color(0.95f, 0.99f, 1f, 0.96f * alpha),
                    2.2f);
                DrawHexPolygon(
                    this,
                    right,
                    r,
                    -0.5f - t * 0.8f,
                    new Color(0.72f, 0.94f, 1f, 0.36f * alpha),
                    new Color(0.95f, 0.99f, 1f, 0.96f * alpha),
                    2.2f);

                var beamEnd = new Vector2(0f, -110f * open - 12f);
                DrawLine(Vector2.Zero, beamEnd, new Color(0.65f, 0.92f, 1f, 0.72f * alpha), 4.0f * alpha + 1f, true);
                DrawLine(Vector2.Zero, beamEnd, new Color(1f, 1f, 1f, 0.94f * alpha), 1.6f, true);
            }
        }

        public static void PlayPainSealingCast(Creature caster)
        {
            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            var frontContainer = NCombatRoom.Instance?.CombatVfxContainer;
            if (backContainer == null || frontContainer == null
                || !GodotObject.IsInstanceValid(backContainer)
                || !GodotObject.IsInstanceValid(frontContainer))
                return;

            var casterNode = caster.GetCreatureNode();
            if (casterNode == null || !GodotObject.IsInstanceValid(casterNode))
                return;

            var center = casterNode.VfxSpawnPosition;
            var haloPos = NPainSealingVfx.ResolveHeartPosition(casterNode);
            backContainer.AddChildSafely(new PainSealingCastNode(haloPos) { ZIndex = 0 });

            PixelVfxPrimitives.SpawnGroundShockwave(
                frontContainer,
                center + new Vector2(0f, 36f),
                new Color(0.88f, 0.42f, 0.58f, 0.78f),
                172f,
                46f,
                0.42f,
                3.2f,
                0.22f);

            PixelVfxPrimitives.SpawnGroundShockwave(
                frontContainer,
                center + new Vector2(0f, 36f),
                new Color(0.58f, 0.89f, 1f, 0.72f),
                136f,
                36f,
                0.36f,
                2.4f,
                0.18f);

            for (var i = 0; i < 14; i++)
            {
                var ang = Mathf.Tau * i / 14f;
                var rx = 112f;
                var ry = 70f;
                var tilt = -0.38f;
                var lx = Mathf.Cos(ang) * rx;
                var ly = Mathf.Sin(ang) * ry;
                var pos = haloPos + new Vector2(
                    lx * Mathf.Cos(tilt) - ly * Mathf.Sin(tilt),
                    lx * Mathf.Sin(tilt) + ly * Mathf.Cos(tilt));
                var vel = (pos - haloPos).Normalized() * (float)GD.RandRange(45.0, 120.0);
                var col = i % 3 == 0 ? SealingGold : i % 2 == 0 ? SealingRose : MirrorIce;
                PixelVfxPrimitives.SpawnPixelSpark(
                    backContainer,
                    pos,
                    vel,
                    col,
                    (float)GD.RandRange(0.85, 1.3),
                    (float)GD.RandRange(0.32, 0.58),
                    gravity: -16f,
                    cross: i % 2 == 0,
                    flicker: true);
            }

            NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
        }

        public static void PlayPainSealingDeferPulse(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var node = owner.GetCreatureNode();
            if (node == null || !GodotObject.IsInstanceValid(node))
                return;

            var bodyPos = node.VfxSpawnPosition;
            var heartPos = NPainSealingVfx.ResolveHeartPosition(node);
            container.AddChildSafely(new PainSealingTransferNode(bodyPos, heartPos, SealingRose, false) { ZIndex = 1 });

            for (var i = 0; i < 7; i++)
            {
                var jitter = new Vector2((float)GD.RandRange(-24.0, 24.0), (float)GD.RandRange(-24.0, 24.0));
                var start = bodyPos + jitter;
                var dir = (heartPos - start).Normalized();
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    start,
                    dir * (float)GD.RandRange(150.0, 260.0),
                    i % 3 == 0 ? SealingGold : SealingRose,
                    (float)GD.RandRange(0.85, 1.25),
                    (float)GD.RandRange(0.22, 0.38),
                    gravity: 0f,
                    cross: i % 2 == 0,
                    flicker: true);
            }
        }

        public static void PlayPainSealingClearPulse(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var node = owner.GetCreatureNode();
            if (node == null || !GodotObject.IsInstanceValid(node))
                return;

            var heartPos = NPainSealingVfx.ResolveHeartPosition(node);
            for (var i = 0; i < 6; i++)
            {
                var ang = Mathf.Tau * i / 6f + (float)GD.RandRange(-0.25, 0.25);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(75.0, 165.0)
                    + new Vector2(0f, -32f);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    heartPos,
                    vel,
                    i % 2 == 0 ? MirrorIce : new Color(1f, 0.92f, 0.96f, 0.92f),
                    (float)GD.RandRange(0.8, 1.2),
                    (float)GD.RandRange(0.22, 0.38),
                    gravity: -28f,
                    cross: true,
                    flicker: true);
            }
        }

        public static void PlayPainSealingSettleBurst(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var node = owner.GetCreatureNode();
            if (node == null || !GodotObject.IsInstanceValid(node))
                return;

            var bodyPos = node.VfxSpawnPosition;
            var heartPos = NPainSealingVfx.ResolveHeartPosition(node);
            container.AddChildSafely(new PainSealingTransferNode(heartPos, bodyPos, SealingRose, true) { ZIndex = 1 });

            for (var i = 0; i < 10; i++)
            {
                var ang = Mathf.Tau * i / 10f + (float)GD.RandRange(-0.2, 0.2);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(100.0, 210.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    bodyPos,
                    vel,
                    i % 3 == 0 ? SealingGold : SealingRose,
                    (float)GD.RandRange(0.95, 1.4),
                    (float)GD.RandRange(0.24, 0.42),
                    gravity: 25f,
                    cross: i % 2 == 0,
                    flicker: true);
            }
        }

        private sealed partial class PainSealingCastNode : Node2D
        {
            private const float Duration = 0.62f;
            private float _elapsed;

            public PainSealingCastNode(Vector2 haloPos)
            {
                GlobalPosition = haloPos;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var open = 1f - Mathf.Pow(1f - Mathf.Clamp(t * 2.6f, 0f, 1f), 2.5f);
                var alpha = 1f - t * t;
                var rx = Mathf.Lerp(42f, 146f, open);
                var ry = Mathf.Lerp(26f, 94f, open);

                DrawSetTransform(Vector2.Zero, -0.38f);

                const int segs = 56;
                Vector2 prev = new(rx, 0f);
                for (var i = 1; i <= segs; i++)
                {
                    var a = Mathf.Tau * i / segs;
                    var pt = new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    DrawLine(prev, pt, new Color(0.92f, 0.42f, 0.58f, 0.52f * alpha), 4.2f * alpha + 1.2f, true);
                    DrawLine(prev, pt, new Color(0.62f, 0.92f, 1f, 0.84f * alpha), 1.8f, true);
                    prev = pt;
                }

                var knotR = Mathf.Lerp(6f, 24f, open);
                DrawArc(new Vector2(rx, 0f), knotR, 0f, Mathf.Tau, 24, new Color(1f, 0.88f, 0.56f, 0.80f * alpha), 2.0f, true);
                DrawArc(new Vector2(-rx, 0f), knotR * 0.85f, 0f, Mathf.Tau, 24, new Color(0.64f, 0.94f, 1f, 0.76f * alpha), 1.8f, true);

                DrawSetTransform(Vector2.Zero, 0f);
            }
        }

        private sealed partial class PainSealingTransferNode : Node2D
        {
            private const float Duration = 0.34f;
            private readonly Vector2 _delta;
            private readonly Color _color;
            private readonly bool _burstAtEnd;
            private float _elapsed;

            public PainSealingTransferNode(Vector2 from, Vector2 to, Color color, bool burstAtEnd)
            {
                GlobalPosition = from;
                _delta = to - from;
                _color = color;
                _burstAtEnd = burstAtEnd;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= Duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / Duration, 0f, 1f);
                var alpha = 1f - t * t;
                var headT = Mathf.Clamp(t * 1.6f, 0f, 1f);
                var tailT = Mathf.Clamp((t - 0.18f) * 1.4f, 0f, 1f);

                var perp = new Vector2(-_delta.Y, _delta.X).Normalized() * (_burstAtEnd ? -22f : 22f);
                var control = _delta * 0.5f + perp;

                const int segs = 12;
                var prev = SampleQuad(Vector2.Zero, control, _delta, tailT);
                for (var i = 1; i <= segs; i++)
                {
                    var u = Mathf.Lerp(tailT, headT, (float)i / segs);
                    var pt = SampleQuad(Vector2.Zero, control, _delta, u);
                    DrawLine(prev, pt, new Color(_color.R, _color.G, _color.B, 0.74f * alpha), 4.2f * alpha + 1.2f, true);
                    DrawLine(prev, pt, new Color(1f, 0.90f, 0.94f, 0.92f * alpha), 1.6f, true);
                    prev = pt;
                }

                if (_burstAtEnd)
                {
                    var r = Mathf.Lerp(12f, 56f, t);
                    DrawArc(_delta, r, 0f, Mathf.Tau, 32, new Color(_color.R, _color.G, _color.B, 0.75f * alpha), 3.0f * alpha + 1.0f, true);
                }
            }

            private static Vector2 SampleQuad(Vector2 a, Vector2 b, Vector2 c, float t)
            {
                var inv = 1f - t;
                return a * (inv * inv) + b * (2f * inv * t) + c * (t * t);
            }
        }
    }
}
