using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static class MagicProjectileSpellVfx
    {
        private static Texture2D? _circularSawTexture;
        public static void PlayRechargeableSpear(Creature caster, IReadOnlyList<Creature> targets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var coreWhite = new Color(1f, 0.94f, 0.98f, 1f);
            var spearCyan = new Color(1f, 0.40f, 0.76f, 0.96f);
            var chargeGold = new Color(1f, 0.68f, 0.88f, 0.92f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, coreWhite, spearCyan, 1.0f, 0.16f);
            PixelVfxPrimitives.SpawnShockwaveRing(container, start, chargeGold, 0.14f, 0.72f, 0.16f);

            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                var dir = (end - start).Normalized();
                if (dir == Vector2.Zero)
                    dir = Vector2.Right;
                var angle = dir.Angle();
                var perp = new Vector2(-dir.Y, dir.X);

                var trail = PixelVfxPrimitives.CreateAdditiveLine(24f, new Color(spearCyan, 0f), spearCyan, true, 1);
                var goldTrail = PixelVfxPrimitives.CreateAdditiveLine(10f, new Color(chargeGold, 0f), coreWhite, true, 1);
                container.AddChildSafely(trail);
                container.AddChildSafely(goldTrail);

                var spear = new Node2D { GlobalPosition = start, Rotation = angle, Scale = Vector2.One * 1.85f, ZIndex = 2 };
                var shaft = PixelVfxPrimitives.CreateAdditiveLine(5.5f, spearCyan, coreWhite, false, 1);
                shaft.Points = [new Vector2(-42f, 0f), new Vector2(26f, 0f)];
                var tip = new Polygon2D
                {
                    Polygon = [new Vector2(38f, 0f), new Vector2(12f, -10f), new Vector2(18f, 0f), new Vector2(12f, 10f)],
                    Color = coreWhite,
                    Material = PixelVfxPrimitives.AdditiveMaterial,
                };
                var collar = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.GlowTexture, chargeGold, new Vector2(0.85f, 0.45f));
                collar.Position = new Vector2(12f, 0f);
                var halo = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.GlowTexture, spearCyan, new Vector2(1.5f, 0.55f));

                spear.AddChild(halo);
                spear.AddChild(shaft);
                spear.AddChild(collar);
                spear.AddChild(tip);
                container.AddChildSafely(spear);

                var pts = new List<Vector2>(8);
                var tick = 0;
                var tween = spear.CreateTween();
                tween.TweenMethod(Callable.From<float>(p =>
                {
                    if (!GodotObject.IsInstanceValid(spear))
                        return;

                    var pos = start.Lerp(end, p * p * (3f - 2f * p));
                    spear.GlobalPosition = pos;
                    pts.Add(pos);
                    if (pts.Count > 8)
                        pts.RemoveAt(0);
                    var arr = pts.ToArray();
                    if (GodotObject.IsInstanceValid(trail))
                        trail.Points = arr;
                    if (GodotObject.IsInstanceValid(goldTrail))
                        goldTrail.Points = arr;

                    tick++;
                    if (tick % 2 == 0 && GodotObject.IsInstanceValid(container))
                    {
                        var vel = -dir * (float)GD.RandRange(60.0, 140.0) + perp * (float)GD.RandRange(-70.0, 70.0);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, pos, vel, tick % 4 == 0 ? chargeGold : spearCyan,
                            1.4f, 0.20f, 120f, tick % 6 == 0, true);
                    }
                }), 0f, 1f, 0.18f);

                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(spear))
                        spear.QueueFreeSafely();
                    PixelVfxPrimitives.FadeAndFreeLine(trail, 0.14f);
                    PixelVfxPrimitives.FadeAndFreeLine(goldTrail, 0.14f);

                    if (!GodotObject.IsInstanceValid(container))
                        return;

                    PixelVfxPrimitives.SpawnSlashMark(container, end + dir * 32f, angle, 240f, 30f, spearCyan, coreWhite, 0.24f);
                    PixelVfxPrimitives.SpawnMuzzleFlash(container, end, coreWhite, chargeGold, 1.05f, 0.18f);
                    for (var c = 0; c < 3; c++)
                    {
                        var cone = PixelVfxPrimitives.CreateAdditiveLine(7f - c * 1.2f, chargeGold, coreWhite, false, 2);
                        var backOffset = -dir * (18f + c * 32f);
                        var wing = perp * (44f + c * 24f);
                        cone.Points = [end + backOffset + wing, end + dir * (38f - c * 16f), end + backOffset - wing];
                        container.AddChildSafely(cone);
                        PixelVfxPrimitives.FadeAndFreeLine(cone, 0.24f);
                    }

                    for (var i = 0; i < 10; i++)
                    {
                        var a = angle + (float)GD.RandRange(-0.9, 0.9);
                        var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(140.0, 340.0);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, end, vel, i % 2 == 0 ? chargeGold : spearCyan,
                            1.6f, 0.28f, 240f, i % 3 == 0, true);
                    }
                }));
            }
        }

        public static void PlayCursedOrb(Creature caster, IReadOnlyList<Creature> targets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var voidBlack = new Color(0.10f, 0.01f, 0.02f, 0.96f);
            var cursePurple = new Color(0.62f, 0.06f, 0.10f, 0.92f);
            var crimsonHex = new Color(0.92f, 0.16f, 0.18f, 0.90f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, crimsonHex, cursePurple, 0.9f, 0.16f);

            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                var dir = (end - start).Normalized();
                if (dir == Vector2.Zero)
                    dir = Vector2.Right;
                var perp = new Vector2(-dir.Y, dir.X);

                var trail = PixelVfxPrimitives.CreateAdditiveLine(30f, new Color(cursePurple, 0f), crimsonHex, true, 1);
                container.AddChildSafely(trail);

                var orb = new Node2D { GlobalPosition = start, Scale = Vector2.One * 1.85f, ZIndex = 2 };
                var outerGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.GlowTexture, cursePurple, Vector2.One * 1.35f);
                var ring = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.RingTexture, crimsonHex, Vector2.One * 0.46f);
                var darkCore = new Sprite2D
                {
                    Texture = PixelVfxPrimitives.DiscTexture,
                    Modulate = voidBlack,
                    Scale = Vector2.One * 0.42f,
                };
                var eyeSpark = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.PixelCrossTexture, crimsonHex, Vector2.One * 1.9f, nearest: true);

                orb.AddChild(outerGlow);
                orb.AddChild(darkCore);
                orb.AddChild(ring);
                orb.AddChild(eyeSpark);
                container.AddChildSafely(orb);

                var pts = new List<Vector2>(10);
                var tick = 0;
                var tween = orb.CreateTween();
                tween.TweenMethod(Callable.From<float>(p =>
                {
                    if (!GodotObject.IsInstanceValid(orb))
                        return;

                    var wave = Mathf.Sin(p * Mathf.Pi * 2.5f) * 20f * Mathf.Sin(p * Mathf.Pi);
                    var pos = start.Lerp(end, p) + perp * wave;
                    orb.GlobalPosition = pos;
                    ring.Rotation = p * 8f;
                    eyeSpark.Rotation = -p * 6f;

                    pts.Add(pos);
                    if (pts.Count > 10)
                        pts.RemoveAt(0);
                    if (GodotObject.IsInstanceValid(trail))
                        trail.Points = pts.ToArray();

                    tick++;
                    if (tick % 2 == 0 && GodotObject.IsInstanceValid(container))
                    {
                        var vel = new Vector2((float)GD.RandRange(-50.0, 50.0), (float)GD.RandRange(-90.0, -25.0));
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, pos, vel, tick % 4 == 0 ? crimsonHex : cursePurple,
                            1.5f, 0.28f, -40f, tick % 6 == 0, true);
                    }
                }), 0f, 1f, 0.28f);

                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(orb))
                        orb.QueueFreeSafely();
                    PixelVfxPrimitives.FadeAndFreeLine(trail, 0.16f);

                    if (!GodotObject.IsInstanceValid(container))
                        return;

                    var hexRoot = new Node2D { GlobalPosition = end, ZIndex = 3 };
                    container.AddChildSafely(hexRoot);
                    var sigil = PixelVfxPrimitives.CreateAdditiveLine(5.5f, cursePurple, crimsonHex, false, 2);
                    sigil.Points =
                    [
                        new Vector2(0f, 64f), new Vector2(-58f, -38f),
                        new Vector2(58f, -38f), new Vector2(0f, 64f)
                    ];
                    hexRoot.AddChild(sigil);
                    var ht = hexRoot.CreateTween();
                    ht.SetParallel();
                    ht.TweenProperty(hexRoot, "scale", Vector2.One * 1.25f, 0.34f);
                    ht.TweenProperty(hexRoot, "modulate:a", 0f, 0.36f);
                    ht.Chain().TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(hexRoot))
                            hexRoot.QueueFreeSafely();
                    }));

                    for (var s = -1; s <= 1; s++)
                    {
                        PixelVfxPrimitives.SpawnSlashMark(
                            container, end + new Vector2(s * 24f, s * 6f), -0.85f, 135f, 18f, cursePurple, crimsonHex, 0.26f);
                    }

                    for (var d = 0; d < 4; d++)
                    {
                        PixelVfxPrimitives.SpawnDripStreak(
                            container,
                            end + new Vector2((float)GD.RandRange(-42.0, 42.0), (float)GD.RandRange(-36.0, 8.0)),
                            (float)GD.RandRange(65.0, 115.0),
                            7f,
                            crimsonHex,
                            0.42f);
                    }

                    for (var i = 0; i < 12; i++)
                    {
                        var a = Mathf.Tau * i / 12f + (float)GD.RandRange(-0.2, 0.2);
                        var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(90.0, 230.0)
                                  + new Vector2(0f, -60f);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, end, vel, i % 2 == 0 ? crimsonHex : cursePurple,
                            1.7f, 0.36f, -60f, i % 3 == 0, true);
                    }
                }));
            }
        }

        public static void PlayMagicMissile(Creature caster, IReadOnlyList<Creature> targets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var coreWhite = new Color(0.96f, 0.99f, 1f, 1f);
            var pinkBright = new Color(0.45f, 0.86f, 1f, 0.96f);
            var violetGlow = new Color(0.18f, 0.54f, 1f, 0.78f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, coreWhite, pinkBright, 1.0f, 0.16f);

            var index = 0;
            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                var dir = (end - start).Normalized();
                if (dir == Vector2.Zero)
                    dir = Vector2.Right;
                var perp = new Vector2(-dir.Y, dir.X);
                var curveSign = index % 2 == 0 ? -1f : 1f;
                var control = start.Lerp(end, 0.45f) + perp * (curveSign * 115f);

                var outerTrail = PixelVfxPrimitives.CreateAdditiveLine(32f, new Color(violetGlow, 0f), pinkBright, true, 1);
                var innerTrail = PixelVfxPrimitives.CreateAdditiveLine(13f, new Color(pinkBright, 0f), coreWhite, true, 1);
                container.AddChildSafely(outerTrail);
                container.AddChildSafely(innerTrail);

                var missile = new Node2D { GlobalPosition = start, Scale = Vector2.One * 1.85f, ZIndex = 2 };
                var halo = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.GlowTexture, violetGlow, new Vector2(1.45f, 0.85f));
                var dart = new Polygon2D
                {
                    Polygon = [new Vector2(22f, 0f), new Vector2(-10f, -9f), new Vector2(-4f, 0f), new Vector2(-10f, 9f)],
                    Color = coreWhite,
                    Material = PixelVfxPrimitives.AdditiveMaterial,
                };
                var flare = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.PixelCrossTexture, pinkBright, Vector2.One * 2.3f, nearest: true);
                missile.AddChild(halo);
                missile.AddChild(dart);
                missile.AddChild(flare);
                container.AddChildSafely(missile);

                var pts = new List<Vector2>(12);
                var prev = start;
                var tick = 0;
                var tween = missile.CreateTween();
                tween.TweenMethod(Callable.From<float>(t =>
                {
                    if (!GodotObject.IsInstanceValid(missile))
                        return;

                    var omt = 1f - t;
                    var pos = omt * omt * start + 2f * omt * t * control + t * t * end;
                    var velDir = pos - prev;
                    if (velDir.LengthSquared() > 0.01f)
                        missile.Rotation = velDir.Angle();
                    missile.GlobalPosition = pos;
                    prev = pos;

                    pts.Add(pos);
                    if (pts.Count > 12)
                        pts.RemoveAt(0);
                    var arr = pts.ToArray();
                    if (GodotObject.IsInstanceValid(outerTrail))
                        outerTrail.Points = arr;
                    if (GodotObject.IsInstanceValid(innerTrail))
                        innerTrail.Points = arr;

                    tick++;
                    if (tick % 2 == 0 && GodotObject.IsInstanceValid(container))
                    {
                        var spVel = new Vector2((float)GD.RandRange(-75.0, 75.0), (float)GD.RandRange(-75.0, 75.0));
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, pos, spVel, tick % 4 == 0 ? coreWhite : pinkBright,
                            1.5f, 0.24f, 80f, true, true);
                    }
                }), 0f, 1f, 0.25f);

                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(missile))
                        missile.QueueFreeSafely();
                    PixelVfxPrimitives.FadeAndFreeLine(outerTrail, 0.16f);
                    PixelVfxPrimitives.FadeAndFreeLine(innerTrail, 0.16f);

                    if (!GodotObject.IsInstanceValid(container))
                        return;

                    PixelVfxPrimitives.SpawnMuzzleFlash(container, end, coreWhite, pinkBright, 1.15f, 0.20f);
                    PixelVfxPrimitives.SpawnSlashMark(container, end, 0.45f, 128f, 18f, violetGlow, coreWhite, 0.20f);
                    PixelVfxPrimitives.SpawnSlashMark(container, end, -0.45f, 128f, 18f, violetGlow, coreWhite, 0.20f);

                    for (var p = 0; p < 5; p++)
                    {
                        var pa = Mathf.Tau * p / 5f + (float)GD.RandRange(-0.2, 0.2);
                        var pvel = new Vector2(Mathf.Cos(pa), Mathf.Sin(pa)) * (float)GD.RandRange(150.0, 290.0);
                        PixelVfxPrimitives.SpawnPolygonShard(
                            container,
                            end,
                            [new Vector2(18f, 0f), new Vector2(0f, -8f), new Vector2(-14f, 0f), new Vector2(0f, 8f)],
                            pvel,
                            p % 2 == 0 ? coreWhite : pinkBright,
                            0.32f,
                            180f,
                            14f,
                            additive: true);
                    }

                    for (var i = 0; i < 12; i++)
                    {
                        var a = Mathf.Tau * i / 12f + (float)GD.RandRange(-0.2, 0.2);
                        var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(140.0, 320.0);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, end, vel, i % 3 == 0 ? coreWhite : i % 3 == 1 ? pinkBright : violetGlow,
                            1.7f, 0.30f, 220f, i % 2 == 0, true);
                    }
                }));

                index++;
            }
        }

        public static void PlayCircularSaw(Creature caster, IReadOnlyList<Creature> targets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            if (_circularSawTexture == null || !GodotObject.IsInstanceValid(_circularSawTexture))
                _circularSawTexture = ResourceLoader.Load<Texture2D>(Const.Paths.SpellIconCircularSaw);
            var tex = _circularSawTexture;
            var steelSilver = new Color(0.88f, 0.94f, 1f, 0.95f);
            var sparkOrange = new Color(1f, 0.62f, 0.18f, 0.98f);
            var crimson = new Color(1f, 0.25f, 0.22f, 0.92f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, Colors.White, sparkOrange, 0.9f, 0.14f);

            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                var dir = (end - start).Normalized();
                if (dir == Vector2.Zero)
                    dir = Vector2.Right;
                var trail = PixelVfxPrimitives.CreateAdditiveLine(16f, new Color(steelSilver, 0f), sparkOrange, true, 1);
                container.AddChildSafely(trail);

                var saw = new Node2D { GlobalPosition = start, ZIndex = 2 };
                var blurRing = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.RingTexture, steelSilver, Vector2.One * 1.05f);
                saw.AddChild(blurRing);

                if (tex != null)
                {
                    var sprite = new Sprite2D
                    {
                        Texture = tex,
                        Scale = Vector2.One * 1.25f,
                        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    };
                    saw.AddChild(sprite);
                }

                container.AddChildSafely(saw);

                var pts = new List<Vector2>(8);
                var tick = 0;
                var tween = saw.CreateTween();
                tween.TweenMethod(Callable.From<float>(p =>
                {
                    if (!GodotObject.IsInstanceValid(saw))
                        return;

                    var pos = start.Lerp(end, 1f - Mathf.Pow(1f - p, 1.4f));
                    saw.GlobalPosition = pos;
                    saw.Rotation = p * 26f;

                    pts.Add(pos);
                    if (pts.Count > 8)
                        pts.RemoveAt(0);
                    if (GodotObject.IsInstanceValid(trail))
                        trail.Points = pts.ToArray();

                    tick++;
                    if (tick % 2 == 0 && GodotObject.IsInstanceValid(container))
                    {
                        var vel = -dir * (float)GD.RandRange(80.0, 200.0)
                                  + new Vector2(0f, (float)GD.RandRange(-110.0, 40.0));
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, pos, vel, sparkOrange, 1.3f, 0.20f, 380f, false, true);
                    }
                }), 0f, 1f, 0.22f);

                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(saw))
                        saw.QueueFreeSafely();
                    PixelVfxPrimitives.FadeAndFreeLine(trail, 0.14f);

                    if (!GodotObject.IsInstanceValid(container))
                        return;

                    NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
                    PixelVfxPrimitives.SpawnSlashMark(container, end + new Vector2(-10f, -14f), -0.68f, 165f, 24f, crimson, Colors.White, 0.24f);
                    PixelVfxPrimitives.SpawnSlashMark(container, end + new Vector2(12f, 10f), -0.58f, 150f, 20f, sparkOrange, Colors.White, 0.22f);
                    PixelVfxPrimitives.SpawnSlashMark(container, end, 0.42f, 130f, 18f, steelSilver, Colors.White, 0.20f);

                    for (var i = 0; i < 16; i++)
                    {
                        var a = (float)GD.RandRange(0.0, Mathf.Tau);
                        var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(150.0, 420.0);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, end, vel, i % 3 == 0 ? crimson : i % 3 == 1 ? sparkOrange : Colors.White,
                            (float)GD.RandRange(1.2, 2.0), 0.30f, 440f, i % 5 == 0, true);
                    }
                }));
            }
        }

        public static void PlayVenomBubble(Creature caster, IReadOnlyList<Creature> targets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var acidBright = new Color(0.54f, 1f, 0.24f, 0.95f);
            var poisonGreen = new Color(0.18f, 0.78f, 0.22f, 0.78f);
            var toxicHighlight = new Color(0.88f, 1f, 0.76f, 0.95f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, toxicHighlight, acidBright, 0.85f, 0.16f);

            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                for (var b = 0; b < 3; b++)
                {
                    var delay = b * 0.055f;
                    var offsetEnd = end + new Vector2(
                        (float)GD.RandRange(-24.0, 24.0),
                        (float)GD.RandRange(-24.0, 20.0));
                    var bubbleScale = (float)GD.RandRange(0.78, 1.15);
                    var arcLift = (float)GD.RandRange(45.0, 95.0);
                    var wobbleFreq = (float)GD.RandRange(10.0, 16.0);
                    var phase = (float)GD.RandRange(0.0, Mathf.Tau);

                    var bubble = new Node2D
                    {
                        GlobalPosition = start,
                        Visible = delay <= 0f,
                        ZIndex = 2,
                    };

                    var fill = new Sprite2D
                    {
                        Texture = PixelVfxPrimitives.DiscTexture,
                        Modulate = new Color(poisonGreen.R, poisonGreen.G, poisonGreen.B, 0.45f),
                        Scale = Vector2.One * bubbleScale,
                    };
                    var rim = PixelVfxPrimitives.CreateAdditiveSprite(
                        PixelVfxPrimitives.RingTexture, acidBright, Vector2.One * (bubbleScale * 0.72f));
                    var shine = PixelVfxPrimitives.CreateAdditiveSprite(
                        PixelVfxPrimitives.GlowTexture, toxicHighlight, Vector2.One * (bubbleScale * 0.36f));
                    shine.Position = new Vector2(-5f, -5f);

                    bubble.AddChild(fill);
                    bubble.AddChild(rim);
                    bubble.AddChild(shine);
                    container.AddChildSafely(bubble);

                    var control = start.Lerp(offsetEnd, 0.5f) + new Vector2(0f, -arcLift);
                    var tick = 0;
                    var tween = bubble.CreateTween();
                    if (delay > 0f)
                    {
                        tween.TweenInterval(delay);
                        tween.TweenCallback(Callable.From(() =>
                        {
                            if (GodotObject.IsInstanceValid(bubble))
                                bubble.Visible = true;
                        }));
                    }

                    tween.TweenMethod(Callable.From<float>(t =>
                    {
                        if (!GodotObject.IsInstanceValid(bubble))
                            return;

                        var omt = 1f - t;
                        var pos = omt * omt * start + 2f * omt * t * control + t * t * offsetEnd;
                        pos.Y += Mathf.Sin(t * wobbleFreq + phase) * 8f;
                        bubble.GlobalPosition = pos;
                        var sx = 1f + 0.14f * Mathf.Sin(t * 22f + phase);
                        var sy = 1f - 0.12f * Mathf.Sin(t * 22f + phase);
                        bubble.Scale = new Vector2(sx, sy);

                        tick++;
                        if (tick % 4 == 0 && GodotObject.IsInstanceValid(container))
                        {
                            PixelVfxPrimitives.SpawnPixelSpark(
                                container, pos, new Vector2((float)GD.RandRange(-30.0, 30.0), 40f),
                                acidBright, 1.2f, 0.24f, 220f, false, true);
                        }
                    }), 0f, 1f, 0.30f);

                    tween.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(bubble))
                            bubble.QueueFreeSafely();
                        if (!GodotObject.IsInstanceValid(container))
                            return;

                        for (var d = 0; d < 2; d++)
                        {
                            PixelVfxPrimitives.SpawnDripStreak(
                                container,
                                offsetEnd + new Vector2((float)GD.RandRange(-28.0, 28.0), (float)GD.RandRange(-16.0, 12.0)),
                                (float)GD.RandRange(58.0, 108.0),
                                9f,
                                acidBright,
                                0.44f);
                        }

                        for (var bShard = 0; bShard < 4; bShard++)
                        {
                            var ba = Mathf.Tau * bShard / 4f + (float)GD.RandRange(-0.4, 0.4);
                            var bvel = new Vector2(Mathf.Cos(ba), Mathf.Sin(ba)) * (float)GD.RandRange(95.0, 210.0)
                                       + new Vector2(0f, -50f);
                            PixelVfxPrimitives.SpawnPolygonShard(
                                container,
                                offsetEnd,
                                PixelVfxPrimitives.BuildPolygonRingPoints(10f, 7f, 5),
                                bvel,
                                bShard % 2 == 0 ? acidBright : poisonGreen,
                                0.34f,
                                420f,
                                9f,
                                additive: true);
                        }

                        for (var i = 0; i < 8; i++)
                        {
                            var a = Mathf.Tau * i / 8f + (float)GD.RandRange(-0.3, 0.3);
                            var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(75.0, 195.0);
                            PixelVfxPrimitives.SpawnPixelSpark(
                                container, offsetEnd, vel, i % 2 == 0 ? acidBright : poisonGreen,
                                1.5f, 0.30f, 280f, i % 4 == 0, true);
                        }
                    }));
                }
            }
        }

        public static void PlayFrozenBall(Creature caster, Creature target, bool shatteredBurn)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            var targetNode = target.GetCreatureNode();
            if (container == null || casterNode == null || targetNode == null)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var end = targetNode.VfxSpawnPosition;
            var dir = (end - start).Normalized();
            if (dir == Vector2.Zero)
                dir = Vector2.Right;
            var perp = new Vector2(-dir.Y, dir.X);

            var frostWhite = new Color(0.94f, 0.99f, 1f, 1f);
            var iceCyan = new Color(0.48f, 0.90f, 1f, 0.95f);
            var deepIce = new Color(0.22f, 0.62f, 0.98f, 0.76f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, frostWhite, iceCyan, 0.95f, 0.16f);

            var trail = PixelVfxPrimitives.CreateAdditiveLine(30f, new Color(deepIce, 0f), iceCyan, true, 1);
            container.AddChildSafely(trail);

            var orb = new Node2D { GlobalPosition = start, Scale = Vector2.One * 1.85f, ZIndex = 2 };
            var halo = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture, deepIce, Vector2.One * 1.35f);
            var crystal = new Polygon2D
            {
                Polygon = PixelVfxPrimitives.BuildPolygonRingPoints(16f, 16f, 6),
                Color = iceCyan,
                Material = PixelVfxPrimitives.AdditiveMaterial,
            };
            var core = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.FlareTexture, frostWhite, Vector2.One * 0.65f);
            orb.AddChild(halo);
            orb.AddChild(crystal);
            orb.AddChild(core);
            container.AddChildSafely(orb);

            var pts = new List<Vector2>(10);
            var tick = 0;
            var tween = orb.CreateTween();
            tween.TweenMethod(Callable.From<float>(p =>
            {
                if (!GodotObject.IsInstanceValid(orb))
                    return;

                var pos = start.Lerp(end, 1f - Mathf.Pow(1f - p, 1.3f));
                orb.GlobalPosition = pos;
                crystal.Rotation = p * 9f;
                core.Rotation = -p * 6f;

                pts.Add(pos);
                if (pts.Count > 10)
                    pts.RemoveAt(0);
                if (GodotObject.IsInstanceValid(trail))
                    trail.Points = pts.ToArray();

                tick++;
                if (tick % 2 == 0 && GodotObject.IsInstanceValid(container))
                {
                    var vel = -dir * (float)GD.RandRange(30.0, 90.0) + perp * (float)GD.RandRange(-70.0, 70.0);
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container, pos, vel, tick % 4 == 0 ? frostWhite : iceCyan,
                        1.6f, 0.28f, 60f, true, true);
                }
            }), 0f, 1f, 0.24f);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(orb))
                    orb.QueueFreeSafely();
                PixelVfxPrimitives.FadeAndFreeLine(trail, 0.16f);

                if (!GodotObject.IsInstanceValid(container))
                    return;

                var crystalCount = shatteredBurn ? 9 : 6;
                var flakeRadius = shatteredBurn ? 128f : 86f;
                var flakeRoot = new Node2D { GlobalPosition = end, ZIndex = 3 };
                container.AddChildSafely(flakeRoot);
                for (var arm = 0; arm < 3; arm++)
                {
                    var ang = arm * Mathf.Pi / 3f;
                    var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    var p = new Vector2(-d.Y, d.X);
                    var bar = PixelVfxPrimitives.CreateAdditiveLine(shatteredBurn ? 7.5f : 5.5f, iceCyan, frostWhite, false, 2);
                    bar.Points = [-d * flakeRadius, d * flakeRadius];
                    flakeRoot.AddChild(bar);
                    foreach (var sign in new[] { -1f, 1f })
                    {
                        var twigPos = d * (flakeRadius * 0.56f * sign);
                        var twig = PixelVfxPrimitives.CreateAdditiveLine(4.5f, iceCyan, frostWhite, false, 2);
                        twig.Points =
                        [
                            twigPos + (d * 0.6f + p * 0.8f) * (flakeRadius * 0.28f * sign),
                            twigPos,
                            twigPos + (d * 0.6f - p * 0.8f) * (flakeRadius * 0.28f * sign),
                        ];
                        flakeRoot.AddChild(twig);
                    }
                }

                var ft = flakeRoot.CreateTween();
                ft.SetParallel();
                ft.TweenProperty(flakeRoot, "scale", Vector2.One * 1.28f, shatteredBurn ? 0.36f : 0.30f)
                    .SetTrans(Tween.TransitionType.Cubic)
                    .SetEase(Tween.EaseType.Out);
                ft.TweenProperty(flakeRoot, "rotation", 0.35f, shatteredBurn ? 0.36f : 0.30f);
                ft.TweenProperty(flakeRoot, "modulate:a", 0f, shatteredBurn ? 0.38f : 0.32f);
                ft.Chain().TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(flakeRoot))
                        flakeRoot.QueueFreeSafely();
                }));

                for (var m = 0; m < (shatteredBurn ? 7 : 5); m++)
                {
                    var ma = Mathf.Tau * m / (shatteredBurn ? 7f : 5f);
                    var mDrift = new Vector2(Mathf.Cos(ma), Mathf.Sin(ma)) * (float)GD.RandRange(45.0, 105.0);
                    PixelVfxPrimitives.SpawnCloudPuff(
                        container, end, mDrift, new Color(0.76f, 0.96f, 1f, 0.62f),
                        0.55f, shatteredBurn ? 1.85f : 1.40f, 0.42f, additive: true);
                }

                for (var c = 0; c < crystalCount; c++)
                {
                    var a = Mathf.Tau * c / crystalCount + (float)GD.RandRange(-0.2, 0.2);
                    var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(140.0, shatteredBurn ? 360.0 : 250.0)
                              + new Vector2(0f, -65f);
                    PixelVfxPrimitives.SpawnPolygonShard(
                        container,
                        end,
                        [new Vector2(22f, 0f), new Vector2(4f, -10f), new Vector2(-18f, -4f), new Vector2(-8f, 10f)],
                        vel,
                        c % 2 == 0 ? iceCyan : frostWhite,
                        shatteredBurn ? 0.46f : 0.38f,
                        500f,
                        12f,
                        additive: true);
                }

                var shardCount = shatteredBurn ? 14 : 9;
                for (var i = 0; i < shardCount; i++)
                {
                    var a = Mathf.Tau * i / shardCount + (float)GD.RandRange(-0.18, 0.18);
                    var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(130.0, 320.0);
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container, end, vel, i % 2 == 0 ? frostWhite : iceCyan,
                        (float)GD.RandRange(1.4, 2.3), 0.36f, 220f, true, true);
                }
            }));
        }

        public static void PlaySearingJolt(Creature caster, Creature target)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            var targetNode = target.GetCreatureNode();
            if (container == null || casterNode == null || targetNode == null)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var end = targetNode.VfxSpawnPosition;
            var dir = (end - start).Normalized();
            if (dir == Vector2.Zero)
                dir = Vector2.Right;
            var perp = new Vector2(-dir.Y, dir.X);

            var flameWhite = new Color(1f, 0.96f, 0.80f, 1f);
            var flameOrange = new Color(1f, 0.56f, 0.14f, 0.96f);
            var flameRed = new Color(0.98f, 0.22f, 0.10f, 0.84f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, flameWhite, flameOrange, 0.95f, 0.15f);

            var trail = PixelVfxPrimitives.CreateAdditiveLine(28f, new Color(flameRed, 0f), flameOrange, true, 1);
            container.AddChildSafely(trail);

            var bolt = new Node2D { GlobalPosition = start, Rotation = dir.Angle(), Scale = Vector2.One * 1.85f, ZIndex = 2 };
            var halo = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture, flameRed, new Vector2(1.4f, 0.85f));
            var core = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture, flameWhite, new Vector2(0.65f, 0.36f));
            bolt.AddChild(halo);
            bolt.AddChild(core);
            container.AddChildSafely(bolt);

            var pts = new List<Vector2>(8);
            var tick = 0;
            var tween = bolt.CreateTween();
            tween.TweenMethod(Callable.From<float>(p =>
            {
                if (!GodotObject.IsInstanceValid(bolt))
                    return;

                var pos = start.Lerp(end, p) + perp * (Mathf.Sin(p * Mathf.Pi * 4f) * 6f * (1f - p));
                bolt.GlobalPosition = pos;
                pts.Add(pos);
                if (pts.Count > 8)
                    pts.RemoveAt(0);
                if (GodotObject.IsInstanceValid(trail))
                    trail.Points = pts.ToArray();

                tick++;
                if (tick % 2 == 0 && GodotObject.IsInstanceValid(container))
                {
                    var vel = new Vector2((float)GD.RandRange(-55.0, 55.0), (float)GD.RandRange(-120.0, -35.0));
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container, pos, vel, tick % 4 == 0 ? flameWhite : flameOrange,
                        1.5f, 0.24f, -120f, false, true);
                }
            }), 0f, 1f, 0.17f);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(bolt))
                    bolt.QueueFreeSafely();
                PixelVfxPrimitives.FadeAndFreeLine(trail, 0.12f);

                if (!GodotObject.IsInstanceValid(container))
                    return;

                PixelVfxPrimitives.SpawnFlameTongues(container, end, 6, 1.15f, flameRed, flameOrange, flameWhite, 0.42f);
                for (var sm = 0; sm < 5; sm++)
                {
                    var smDrift = new Vector2((float)GD.RandRange(-75.0, 75.0), (float)GD.RandRange(-115.0, -40.0));
                    PixelVfxPrimitives.SpawnCloudPuff(
                        container,
                        end + new Vector2((float)GD.RandRange(-24.0, 24.0), 8f),
                        smDrift,
                        sm % 2 == 0 ? new Color(0.18f, 0.08f, 0.06f, 0.62f) : new Color(1f, 0.45f, 0.10f, 0.68f),
                        0.52f,
                        1.45f,
                        0.46f,
                        additive: sm % 2 != 0,
                        zIndex: sm % 2 == 0 ? 1 : 3);
                }

                for (var i = 0; i < 14; i++)
                {
                    var vel = new Vector2(
                        (float)GD.RandRange(-160.0, 160.0),
                        (float)GD.RandRange(-280.0, -70.0));
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container, end + new Vector2((float)GD.RandRange(-18.0, 18.0), 14f), vel,
                        i % 3 == 0 ? flameWhite : i % 3 == 1 ? flameOrange : flameRed,
                        (float)GD.RandRange(1.3, 2.2), 0.36f, -90f, i % 5 == 0, true);
                }
            }));
        }

        public static void PlayEmergencyProcedure(Creature caster, IReadOnlyList<Creature> targets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var alertCyan = new Color(0.36f, 0.96f, 1f, 0.98f);
            var alertAmber = new Color(1f, 0.72f, 0.20f, 0.96f);
            var coreWhite = new Color(0.96f, 0.99f, 1f, 1f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, coreWhite, alertCyan, 1.05f, 0.14f);
            PixelVfxPrimitives.SpawnSlashMark(container, start, 0f, 56f, 10f, alertAmber, coreWhite, 0.14f);
            PixelVfxPrimitives.SpawnSlashMark(container, start, Mathf.Pi * 0.5f, 56f, 10f, alertCyan, coreWhite, 0.14f);

            for (var r = 0; r < 6; r++)
            {
                var vel = new Vector2((float)GD.RandRange(-70.0, 70.0), (float)GD.RandRange(-155.0, -65.0));
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, start, vel, r % 2 == 0 ? alertCyan : alertAmber,
                    1.4f, 0.30f, 40f, r % 2 == 0, true);
            }

            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                var dir = (end - start).Normalized();
                if (dir == Vector2.Zero)
                    dir = Vector2.Right;
                var angle = dir.Angle();

                var trailOuter = PixelVfxPrimitives.CreateAdditiveLine(24f, new Color(alertAmber, 0f), alertCyan, true, 1);
                var trailCore = PixelVfxPrimitives.CreateAdditiveLine(10f, new Color(alertCyan, 0f), coreWhite, true, 2);
                container.AddChildSafely(trailOuter);
                container.AddChildSafely(trailCore);

                var dart = new Node2D { GlobalPosition = start, Rotation = angle, Scale = Vector2.One * 1.65f, ZIndex = 3 };
                var outerChevron = new Polygon2D
                {
                    Polygon =
                    [
                        new Vector2(26f, 0f),
                        new Vector2(-12f, -13f),
                        new Vector2(-4f, 0f),
                        new Vector2(-12f, 13f),
                    ],
                    Color = alertAmber,
                    Material = PixelVfxPrimitives.AdditiveMaterial,
                };
                var innerChevron = new Polygon2D
                {
                    Polygon =
                    [
                        new Vector2(22f, 0f),
                        new Vector2(-6f, -7f),
                        new Vector2(0f, 0f),
                        new Vector2(-6f, 7f),
                    ],
                    Color = coreWhite,
                    Material = PixelVfxPrimitives.AdditiveMaterial,
                };
                dart.AddChild(outerChevron);
                dart.AddChild(innerChevron);
                container.AddChildSafely(dart);

                var pts = new List<Vector2>(8);
                var tick = 0;
                var tween = dart.CreateTween();
                tween.TweenMethod(Callable.From<float>(p =>
                {
                    if (!GodotObject.IsInstanceValid(dart))
                        return;

                    var eased = 1f - Mathf.Pow(1f - p, 1.8f);
                    var pos = start.Lerp(end, eased);
                    dart.GlobalPosition = pos;

                    pts.Add(pos);
                    if (pts.Count > 8)
                        pts.RemoveAt(0);
                    var arr = pts.ToArray();
                    if (GodotObject.IsInstanceValid(trailOuter))
                        trailOuter.Points = arr;
                    if (GodotObject.IsInstanceValid(trailCore))
                        trailCore.Points = arr;

                    tick++;
                    if (tick % 2 == 0 && GodotObject.IsInstanceValid(container))
                    {
                        var vel = -dir * (float)GD.RandRange(65.0, 150.0)
                                  + new Vector2((float)GD.RandRange(-60.0, 60.0), (float)GD.RandRange(-60.0, 60.0));
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, pos, vel, tick % 4 == 0 ? alertAmber : alertCyan,
                            1.3f, 0.20f, 80f, true, true);
                    }
                }), 0f, 1f, 0.14f);

                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(dart))
                        dart.QueueFreeSafely();
                    PixelVfxPrimitives.FadeAndFreeLine(trailOuter, 0.12f);
                    PixelVfxPrimitives.FadeAndFreeLine(trailCore, 0.10f);

                    if (!GodotObject.IsInstanceValid(container))
                        return;

                    PixelVfxPrimitives.SpawnSlashMark(container, end, angle + 0.65f, 148f, 22f, alertCyan, coreWhite, 0.22f);
                    PixelVfxPrimitives.SpawnSlashMark(container, end, angle - 0.65f, 148f, 22f, alertAmber, coreWhite, 0.22f);

                    var reticle = new Node2D { GlobalPosition = end, ZIndex = 3 };
                    container.AddChildSafely(reticle);
                    var diamond = PixelVfxPrimitives.CreateAdditiveLine(5f, alertCyan, alertAmber, false, 2);
                    diamond.Points = PixelVfxPrimitives.BuildPolygonRingPoints(62f, 62f, 4);
                    reticle.AddChild(diamond);
                    var rt = reticle.CreateTween();
                    rt.SetParallel();
                    rt.TweenProperty(reticle, "scale", Vector2.One * 1.45f, 0.24f)
                        .SetTrans(Tween.TransitionType.Cubic)
                        .SetEase(Tween.EaseType.Out);
                    rt.TweenProperty(reticle, "rotation", 0.55f, 0.24f);
                    rt.TweenProperty(reticle, "modulate:a", 0f, 0.26f);
                    rt.Chain().TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(reticle))
                            reticle.QueueFreeSafely();
                    }));

                    for (var a = 0; a < 2; a++)
                    {
                        var arcFrom = end + new Vector2((float)GD.RandRange(-45.0, 45.0), (float)GD.RandRange(-45.0, 45.0));
                        var arcTo = end + new Vector2((float)GD.RandRange(-60.0, 60.0), (float)GD.RandRange(-60.0, 60.0));
                        PixelVfxPrimitives.SpawnElectricArc(
                            container, arcFrom, arcTo, 7f,
                            a == 0 ? alertCyan : alertAmber, coreWhite, 0.22f, 6, 16f);
                    }

                    for (var i = 0; i < 12; i++)
                    {
                        var ang = Mathf.Tau * i / 12f + (float)GD.RandRange(-0.2, 0.2);
                        var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(125.0, 290.0);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, end, vel, i % 2 == 0 ? alertCyan : alertAmber,
                            (float)GD.RandRange(1.4, 2.2), 0.30f, 180f, i % 3 == 0, true);
                    }
                }));
            }
        }
    }
}
