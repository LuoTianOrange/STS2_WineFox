using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static class MagicSupportAndShieldSpellVfx
    {
        public static void PlayArcaneBarrier(Creature owner)
        {
            PlayShieldDome(
                owner,
                new Color(0.92f, 0.98f, 1f, 1f),
                new Color(0.32f, 0.72f, 1f, 0.92f),
                new Color(0.14f, 0.36f, 0.95f, 0.55f),
                6,
                1.0f);
        }

        public static void PlayRechargeShield(Creature owner)
        {
            PlayShieldDome(
                owner,
                new Color(1f, 0.96f, 0.76f, 1f),
                new Color(0.30f, 0.92f, 1f, 0.92f),
                new Color(1f, 0.78f, 0.22f, 0.55f),
                6,
                1.08f);
        }

        public static void PlayPureShield(Creature owner)
        {
            PlayShieldDome(
                owner,
                new Color(1f, 1f, 1f, 1f),
                new Color(0.76f, 0.95f, 1f, 0.96f),
                new Color(0.55f, 0.84f, 1f, 0.52f),
                8,
                1.18f);
        }

        private static void PlayShieldDome(
            Creature owner,
            Color coreColor,
            Color primaryColor,
            Color outerColor,
            int sides,
            float sizeMultiplier)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(ownerNode) * sizeMultiplier;
            var center = ownerNode.VfxSpawnPosition;
            var wandPos = MagicWandVfxOrigin.Resolve(ownerNode);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, coreColor, primaryColor, 0.85f, 0.16f);

            var root = new Node2D { GlobalPosition = center, ZIndex = 34 };
            container.AddChildSafely(root);

            var domeGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture, outerColor, Vector2.One * (4.1f * scale));
            var hexLine = PixelVfxPrimitives.CreateAdditiveLine(7.5f, primaryColor, coreColor, false, 35);
            hexLine.Points = PixelVfxPrimitives.BuildPolygonRingPoints(128f * scale, 148f * scale, sides);
            var innerLine = PixelVfxPrimitives.CreateAdditiveLine(4.5f, coreColor, primaryColor, false, 35);
            innerLine.Points = PixelVfxPrimitives.BuildPolygonRingPoints(102f * scale, 118f * scale, sides);

            root.AddChild(domeGlow);
            root.AddChild(hexLine);
            root.AddChild(innerLine);

            PixelVfxPrimitives.SpawnShockwaveRing(container, center, primaryColor, 0.6f * scale, 2.3f * scale, 0.34f);

            for (var i = 0; i < 10; i++)
            {
                var a = Mathf.Tau * i / 10f;
                var pt = center + new Vector2(Mathf.Cos(a) * 84f * scale, Mathf.Sin(a) * 96f * scale);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, pt, new Vector2(0f, (float)GD.RandRange(-110.0, -45.0)),
                    i % 2 == 0 ? coreColor : primaryColor,
                    1.6f, 0.40f, -40f, i % 3 == 0, true);
            }

            var tween = root.CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var pop = t < 0.22f ? Mathf.Lerp(0.62f, 1.05f, t / 0.22f) : Mathf.Lerp(1.05f, 1.12f, (t - 0.22f) / 0.78f);
                root.Scale = Vector2.One * pop;
                hexLine.Rotation = t * 0.6f;
                innerLine.Rotation = -t * 0.9f;
                var alpha = t < 0.45f ? 1f : 1f - (t - 0.45f) / 0.55f;
                root.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(alpha, 0f, 1f));
            }), 0f, 1f, 0.48f);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));
        }

        public static void PlayEclipse(Creature owner, IReadOnlyList<Creature> enemiesWithBlock)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(ownerNode) * 1.65f;
            var center = ownerNode.VfxSpawnPosition + new Vector2(0f, -35f * scale);

            var coronaGold = new Color(1f, 0.78f, 0.26f, 0.96f);
            var coronaAmber = new Color(1f, 0.46f, 0.12f, 0.72f);
            var eclipseBlack = new Color(0.04f, 0.02f, 0.08f, 0.98f);
            var diamondWhite = new Color(1f, 0.98f, 0.88f, 1f);

            var root = new Node2D { GlobalPosition = center, ZIndex = 35 };
            container.AddChildSafely(root);

            var coronaGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture, coronaAmber, Vector2.One * (2.5f * scale));
            var coronaRing = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.RingTexture, coronaGold, Vector2.One * (1.25f * scale));
            var moonDisc = new Sprite2D
            {
                Texture = PixelVfxPrimitives.DiscTexture,
                Modulate = eclipseBlack,
                Scale = Vector2.One * (1.15f * scale),
                Position = new Vector2(-28f * scale, 0f),
            };
            var diamondFlare = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.FlareTexture, diamondWhite, Vector2.One * (1.1f * scale));
            diamondFlare.Position = new Vector2(36f * scale, -18f * scale);
            diamondFlare.Modulate = new Color(1f, 1f, 1f, 0f);

            root.AddChild(coronaGlow);
            root.AddChild(coronaRing);
            root.AddChild(moonDisc);
            root.AddChild(diamondFlare);

            var tween = root.CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var slide = Mathf.Clamp(t / 0.45f, 0f, 1f);
                moonDisc.Position = new Vector2(Mathf.Lerp(-28f * scale, 0f, slide * (2f - slide)), 0f);
                var flareAlpha = t > 0.35f && t < 0.75f
                    ? Mathf.Sin((t - 0.35f) / 0.40f * Mathf.Pi)
                    : 0f;
                diamondFlare.Modulate = new Color(1f, 1f, 1f, flareAlpha);

                var alpha = t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f;
                root.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(alpha, 0f, 1f));
            }), 0f, 1f, 0.62f);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));

            PixelVfxPrimitives.SpawnShockwaveRing(container, center, coronaGold, 0.45f * scale, 2.4f * scale, 0.38f, 0.18f);

            foreach (var enemy in enemiesWithBlock)
            {
                var enemyNode = enemy.GetCreatureNode();
                if (enemyNode == null)
                    continue;

                var from = enemyNode.VfxSpawnPosition;
                var to = ownerNode.VfxSpawnPosition;
                for (var w = 0; w < 4; w++)
                {
                    var wisp = PixelVfxPrimitives.CreateAdditiveSprite(
                        PixelVfxPrimitives.PixelCrossTexture, w % 2 == 0 ? coronaGold : diamondWhite,
                        Vector2.One * 3.6f, nearest: true);
                    wisp.GlobalPosition = from;
                    wisp.ZIndex = 36;
                    container.AddChildSafely(wisp);

                    var ctrl = from.Lerp(to, 0.5f) + new Vector2(0f, (float)GD.RandRange(-130.0, -40.0));
                    var delay = w * 0.05f;
                    var wt = wisp.CreateTween();
                    if (delay > 0f)
                        wt.TweenInterval(delay);
                    wt.TweenMethod(Callable.From<float>(p =>
                    {
                        if (!GodotObject.IsInstanceValid(wisp))
                            return;
                        var omt = 1f - p;
                        wisp.GlobalPosition = omt * omt * from + 2f * omt * p * ctrl + p * p * to;
                        wisp.Rotation = p * 8f;
                    }), 0f, 1f, 0.34f);
                    wt.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(wisp))
                            wisp.QueueFreeSafely();
                    }));
                }
            }
        }

        public static void PlayHealingSpell(Creature caster, Creature target)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            var targetNode = target.GetCreatureNode();
            if (container == null || targetNode == null)
                return;

            var healWhite = new Color(0.94f, 1f, 0.94f, 1f);
            var healGreen = new Color(0.36f, 1f, 0.58f, 0.95f);
            var healGold = new Color(0.95f, 0.96f, 0.50f, 0.85f);

            if (casterNode != null)
                PixelVfxPrimitives.SpawnMuzzleFlash(container, MagicWandVfxOrigin.Resolve(casterNode), healWhite, healGreen, 0.85f, 0.16f);

            var center = targetNode.VfxSpawnPosition;
            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(targetNode);

            var column = PixelVfxPrimitives.CreateAdditiveLine(105f * scale, new Color(healGreen, 0f), new Color(healGreen, 0.55f), false, 33);
            column.Points = [center + new Vector2(0f, -210f * scale), center + new Vector2(0f, 105f * scale)];
            container.AddChildSafely(column);
            PixelVfxPrimitives.FadeAndFreeLine(column, 0.45f);

            PixelVfxPrimitives.SpawnShockwaveRing(container, center, healGreen, 0.35f * scale, 1.9f * scale, 0.36f);
            PixelVfxPrimitives.SpawnShockwaveRing(container, center, healGold, 0.25f * scale, 1.4f * scale, 0.30f, 0.08f);

            for (var i = 0; i < 14; i++)
            {
                var pt = center + new Vector2(
                    (float)GD.RandRange(-58.0, 58.0) * scale,
                    (float)GD.RandRange(-20.0, 65.0) * scale);
                var vel = new Vector2((float)GD.RandRange(-22.0, 22.0), (float)GD.RandRange(-160.0, -75.0));
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, pt, vel, i % 3 == 0 ? healWhite : i % 3 == 1 ? healGreen : healGold,
                    (float)GD.RandRange(1.5, 2.3), 0.48f, -30f, true, true);
            }
        }

        public static void PlayWeaknessCurse(Creature caster, IReadOnlyList<Creature> enemies)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || enemies.Count == 0)
                return;

            var wandPos = MagicWandVfxOrigin.Resolve(casterNode);
            var hexPurple = new Color(0.66f, 0.22f, 0.98f, 0.92f);
            var hexCrimson = new Color(0.92f, 0.20f, 0.48f, 0.88f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, hexCrimson, hexPurple, 0.95f, 0.18f);
            PixelVfxPrimitives.SpawnShockwaveRing(container, wandPos, hexPurple, 0.25f, 2.2f, 0.28f);

            foreach (var enemy in enemies)
            {
                var enemyNode = enemy.GetCreatureNode();
                if (enemyNode == null)
                    continue;

                var center = enemyNode.VfxSpawnPosition;
                var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(enemyNode);

                var ring = PixelVfxPrimitives.CreateAdditiveLine(7.5f, hexPurple, hexCrimson, false, 35);
                ring.Points = PixelVfxPrimitives.BuildPolygonRingPoints(112f * scale, 36f * scale, 12);
                ring.GlobalPosition = center + new Vector2(0f, -85f * scale);
                container.AddChildSafely(ring);

                var rt = ring.CreateTween();
                rt.SetParallel();
                rt.TweenProperty(ring, "global_position", center + new Vector2(0f, 38f * scale), 0.36f)
                    .SetTrans(Tween.TransitionType.Quad)
                    .SetEase(Tween.EaseType.In);
                rt.TweenProperty(ring, "modulate:a", 0f, 0.38f);
                rt.Chain().TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(ring))
                        ring.QueueFreeSafely();
                }));

                for (var i = 0; i < 8; i++)
                {
                    var pt = center + new Vector2((float)GD.RandRange(-48.0, 48.0), (float)GD.RandRange(-70.0, 10.0));
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container, pt, new Vector2((float)GD.RandRange(-20.0, 20.0), (float)GD.RandRange(65.0, 145.0)),
                        i % 2 == 0 ? hexPurple : hexCrimson, 1.5f, 0.36f, 80f, i % 3 == 0, true);
                }
            }
        }

        public static void PlayRuneSiphon(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var wandPos = MagicWandVfxOrigin.Resolve(ownerNode);
            var runeCyan = new Color(0.38f, 0.94f, 1f, 0.95f);
            var runeViolet = new Color(0.74f, 0.42f, 1f, 0.90f);
            var runeGold = new Color(1f, 0.88f, 0.42f, 0.95f);

            for (var i = 0; i < 12; i++)
            {
                var angle = Mathf.Tau * i / 12f + (float)GD.RandRange(-0.2, 0.2);
                var radius = (float)GD.RandRange(115.0, 195.0);
                var spark = PixelVfxPrimitives.CreateAdditiveSprite(
                    i % 2 == 0 ? PixelVfxPrimitives.PixelCrossTexture : PixelVfxPrimitives.PixelSquareTexture,
                    i % 3 == 0 ? runeGold : i % 3 == 1 ? runeCyan : runeViolet,
                    Vector2.One * 3.0f, nearest: true);
                spark.GlobalPosition = wandPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                spark.ZIndex = 35;
                container.AddChildSafely(spark);

                var pull = spark.CreateTween();
                pull.TweenMethod(Callable.From<float>(t =>
                {
                    if (!GodotObject.IsInstanceValid(spark))
                        return;
                    var r = Mathf.Lerp(radius, 3f, t * t);
                    var a = angle + t * 3.4f;
                    spark.GlobalPosition = wandPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    spark.Scale = Vector2.One * Mathf.Lerp(3.0f, 0.6f, t);
                }), 0f, 1f, 0.30f);
                pull.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(spark))
                        spark.QueueFreeSafely();
                }));
            }

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, runeGold, runeCyan, 1.15f, 0.26f);
            PixelVfxPrimitives.SpawnShockwaveRing(container, wandPos, runeViolet, 0.22f, 1.4f, 0.28f, 0.14f);
        }

        public static void PlayEyeOfProvidence(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(ownerNode) * 1.65f;
            var pos = ownerNode.VfxSpawnPosition + new Vector2(0f, -95f * scale);
            var eyePurple = new Color(0.76f, 0.36f, 1f, 0.98f);
            var irisMagenta = new Color(0.95f, 0.48f, 1f, 0.96f);
            var coreWhite = new Color(0.98f, 0.92f, 1f, 1f);

            var root = new Node2D { GlobalPosition = pos, ZIndex = 35 };
            container.AddChildSafely(root);

            var upperLid = PixelVfxPrimitives.CreateAdditiveLine(7f, eyePurple, coreWhite, false, 35);
            var lowerLid = PixelVfxPrimitives.CreateAdditiveLine(7f, eyePurple, coreWhite, false, 35);
            var iris = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.RingTexture, irisMagenta, Vector2.One * (0.45f * scale));
            var pupil = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.FlareTexture, coreWhite, new Vector2(0.26f, 0.65f) * scale);

            root.AddChild(upperLid);
            root.AddChild(lowerLid);
            root.AddChild(iris);
            root.AddChild(pupil);

            var tween = root.CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var open = t < 0.35f ? t / 0.35f : t < 0.72f ? 1f : 1f - (t - 0.72f) / 0.28f;
                var h = 24f * scale * open;
                var w = 52f * scale;
                upperLid.Points =
                [
                    new Vector2(-w, 0f), new Vector2(-w * 0.5f, -h * 0.85f), new Vector2(0f, -h),
                    new Vector2(w * 0.5f, -h * 0.85f), new Vector2(w, 0f)
                ];
                lowerLid.Points =
                [
                    new Vector2(-w, 0f), new Vector2(-w * 0.5f, h * 0.85f), new Vector2(0f, h),
                    new Vector2(w * 0.5f, h * 0.85f), new Vector2(w, 0f)
                ];
                iris.Scale = Vector2.One * (0.46f * scale * open);
                pupil.Scale = new Vector2(0.28f, 0.70f) * scale * open;
                root.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(open * 1.25f, 0f, 1f));
            }), 0f, 1f, 0.52f);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));

            PixelVfxPrimitives.SpawnShockwaveRing(container, pos, eyePurple, 0.25f * scale, 1.4f * scale, 0.34f, 0.14f);
            for (var i = 0; i < 8; i++)
            {
                var a = Mathf.Tau * i / 8f;
                var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(65.0, 150.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, pos, vel, i % 2 == 0 ? eyePurple : irisMagenta,
                    1.5f, 0.36f, 20f, true, true);
            }
        }

        public static void PlaySuppliesReplenishment(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var wandPos = MagicWandVfxOrigin.Resolve(ownerNode);
            var warmGold = new Color(1f, 0.84f, 0.34f, 0.95f);
            var skyCyan = new Color(0.54f, 0.90f, 1f, 0.92f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, Colors.White, warmGold, 0.95f, 0.20f);
            PixelVfxPrimitives.SpawnShockwaveRing(container, wandPos, warmGold, 0.20f, 1.35f, 0.28f);

            for (var i = 0; i < 10; i++)
            {
                var vel = new Vector2((float)GD.RandRange(-95.0, 95.0), (float)GD.RandRange(-165.0, -55.0));
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, wandPos + new Vector2((float)GD.RandRange(-16.0, 16.0), 0f), vel,
                    i % 2 == 0 ? warmGold : skyCyan, 1.6f, 0.38f, 90f, i % 3 == 0, true);
            }
        }

        public static void PlayHarmonizingPotion(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var wandPos = MagicWandVfxOrigin.Resolve(ownerNode);
            Color[] palette =
            [
                new(0.40f, 0.95f, 1f, 0.96f),
                new(0.42f, 1f, 0.56f, 0.96f),
                new(1f, 0.48f, 0.92f, 0.96f),
                new(1f, 0.88f, 0.36f, 0.96f),
            ];

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, Colors.White, palette[3], 1.25f, 0.24f);
            PixelVfxPrimitives.SpawnShockwaveRing(container, wandPos, palette[0], 0.22f, 1.6f, 0.30f);
            PixelVfxPrimitives.SpawnShockwaveRing(container, wandPos, palette[2], 0.16f, 1.25f, 0.26f, 0.06f);

            for (var i = 0; i < 16; i++)
            {
                var angle = Mathf.Tau * i / 16f + (float)GD.RandRange(-0.2, 0.2);
                var vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (float)GD.RandRange(90.0, 220.0)
                          + new Vector2(0f, -65f);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, wandPos, vel, palette[i % palette.Length],
                    (float)GD.RandRange(1.4, 2.3), 0.44f, 60f, i % 2 == 0, true);
            }
        }

        public static void PlayRuneWard(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(ownerNode) * 1.45f;
            var center = ownerNode.VfxSpawnPosition;
            var runeCyan = new Color(0.38f, 0.94f, 1f, 0.96f);
            var runeViolet = new Color(0.58f, 0.36f, 1f, 0.92f);
            var slabFill = new Color(0.14f, 0.12f, 0.36f, 0.56f);
            var coreWhite = new Color(0.94f, 0.99f, 1f, 1f);

            var wandPos = MagicWandVfxOrigin.Resolve(ownerNode);
            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, coreWhite, runeViolet, 0.95f, 0.18f);

            Vector2[] offsets =
            [
                new(62f, -38f),
                new(82f, 8f),
                new(58f, 52f),
                new(-68f, -12f),
            ];
            float[] heights = [76f, 92f, 70f, 80f];

            for (var i = 0; i < offsets.Length; i++)
            {
                var delay = i * 0.045f;
                var h = heights[i] * 0.5f * scale;
                var w = 18f * scale;
                var targetPos = center + offsets[i] * scale;

                var slab = new Node2D
                {
                    GlobalPosition = targetPos + new Vector2(0f, 44f * scale),
                    Visible = delay <= 0f,
                    ZIndex = 34,
                };

                Vector2[] hexOutline =
                [
                    new(0f, -h),
                    new(w, -h * 0.68f),
                    new(w, h * 0.68f),
                    new(0f, h),
                    new(-w, h * 0.68f),
                    new(-w, -h * 0.68f),
                ];

                var fill = new Polygon2D
                {
                    Polygon = hexOutline,
                    Color = slabFill,
                };
                var border = PixelVfxPrimitives.CreateAdditiveLine(4.5f, runeViolet, runeCyan, false, 34);
                border.Points = [.. hexOutline, hexOutline[0]];
                var glyph = PixelVfxPrimitives.CreateAdditiveLine(3.2f, runeCyan, coreWhite, false, 35);
                glyph.Points =
                [
                    new Vector2(0f, -h * 0.62f),
                    new Vector2(w * 0.45f, -h * 0.16f),
                    new Vector2(-w * 0.45f, h * 0.16f),
                    new Vector2(0f, h * 0.62f),
                ];

                slab.AddChild(fill);
                slab.AddChild(border);
                slab.AddChild(glyph);
                container.AddChildSafely(slab);

                var tween = slab.CreateTween();
                if (delay > 0f)
                {
                    tween.TweenInterval(delay);
                    tween.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(slab))
                            slab.Visible = true;
                    }));
                }

                tween.TweenMethod(Callable.From<float>(t =>
                {
                    if (!GodotObject.IsInstanceValid(slab))
                        return;

                    var rise = t < 0.28f ? Mathf.Pow(t / 0.28f, 0.5f) : 1f;
                    var hover = Mathf.Sin(t * 14f) * 3.5f * scale;
                    slab.GlobalPosition = targetPos + new Vector2(0f, (1f - rise) * 44f * scale + hover);
                    var alpha = t < 0.66f ? 1f : 1f - (t - 0.66f) / 0.34f;
                    slab.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(alpha, 0f, 1f));
                }), 0f, 1f, 0.56f);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(slab))
                        slab.QueueFreeSafely();
                }));
            }

            for (var i = 0; i < 12; i++)
            {
                var vel = new Vector2((float)GD.RandRange(-85.0, 125.0), (float)GD.RandRange(-160.0, -45.0));
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, center + new Vector2((float)GD.RandRange(-30.0, 75.0) * scale, (float)GD.RandRange(-40.0, 40.0) * scale),
                    vel, i % 2 == 0 ? runeCyan : runeViolet, 1.5f, 0.42f, -35f, i % 2 == 0, true);
            }
        }

        public static void PlayManaRegeneration(Creature owner)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(ownerNode) * 1.45f;
            var center = ownerNode.VfxSpawnPosition;
            var wandPos = MagicWandVfxOrigin.Resolve(ownerNode);
            var manaAzure = new Color(0.28f, 0.78f, 1f, 0.96f);
            var manaCyan = new Color(0.62f, 0.96f, 1f, 0.98f);
            var coreWhite = new Color(0.95f, 0.99f, 1f, 1f);

            for (var i = 0; i < 8; i++)
            {
                var startAngle = Mathf.Tau * i / 8f;
                var startRadius = (float)GD.RandRange(125.0, 185.0) * scale;
                var crystal = new Polygon2D
                {
                    Polygon = [new Vector2(0f, -15f), new Vector2(9f, 0f), new Vector2(0f, 15f), new Vector2(-9f, 0f)],
                    Color = i % 2 == 0 ? manaCyan : manaAzure,
                    Material = PixelVfxPrimitives.AdditiveMaterial,
                    GlobalPosition = center + new Vector2(Mathf.Cos(startAngle), Mathf.Sin(startAngle)) * startRadius,
                    ZIndex = 35,
                };
                container.AddChildSafely(crystal);

                var dest = i % 3 == 0 ? wandPos : center;
                var tween = crystal.CreateTween();
                tween.TweenMethod(Callable.From<float>(t =>
                {
                    if (!GodotObject.IsInstanceValid(crystal))
                        return;

                    var r = Mathf.Lerp(startRadius, 0f, t * t);
                    var a = startAngle + t * 2.6f;
                    var spiralPos = dest + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    crystal.GlobalPosition = spiralPos;
                    crystal.Rotation = a + Mathf.Pi * 0.5f;
                    crystal.Scale = Vector2.One * Mathf.Lerp(1.1f, 0.35f, t);
                    crystal.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(1.1f - t * 0.65f, 0f, 1f));
                }), 0f, 1f, 0.30f);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(crystal))
                        crystal.QueueFreeSafely();
                }));
            }

            var pillar = new Node2D { GlobalPosition = center, ZIndex = 34 };
            container.AddChildSafely(pillar);

            var rayOuter = PixelVfxPrimitives.CreateAdditiveLine(42f * scale, new Color(manaAzure, 0f), manaCyan, false, 34);
            var rayCore = PixelVfxPrimitives.CreateAdditiveLine(16f * scale, new Color(manaCyan, 0f), coreWhite, false, 35);
            rayOuter.Points = [new Vector2(0f, 65f * scale), new Vector2(0f, -165f * scale)];
            rayCore.Points = [new Vector2(0f, 65f * scale), new Vector2(0f, -165f * scale)];
            pillar.AddChild(rayOuter);
            pillar.AddChild(rayCore);

            var pillarTween = pillar.CreateTween();
            pillarTween.TweenInterval(0.18f);
            pillarTween.TweenCallback(Callable.From(() =>
            {
                if (!GodotObject.IsInstanceValid(container))
                    return;

                PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, coreWhite, manaCyan, 1.25f, 0.24f);
                for (var m = 0; m < 6; m++)
                {
                    var drift = new Vector2((float)GD.RandRange(-65.0, 65.0), (float)GD.RandRange(-160.0, -70.0)) * scale;
                    PixelVfxPrimitives.SpawnCloudPuff(
                        container,
                        center + new Vector2((float)GD.RandRange(-36.0, 36.0) * scale, 22f * scale),
                        drift,
                        m % 2 == 0 ? manaCyan : manaAzure,
                        0.45f * scale,
                        1.25f * scale,
                        0.44f,
                        additive: true);
                }
                for (var s = 0; s < 14; s++)
                {
                    var vel = new Vector2((float)GD.RandRange(-75.0, 75.0), (float)GD.RandRange(-240.0, -90.0));
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        center + new Vector2((float)GD.RandRange(-45.0, 45.0) * scale, (float)GD.RandRange(-10.0, 45.0) * scale),
                        vel, s % 2 == 0 ? coreWhite : manaCyan,
                        (float)GD.RandRange(1.4, 2.2), 0.44f, -45f, true, true);
                }
            }));
            pillarTween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(pillar))
                    return;

                var w = Mathf.Sin(t * Mathf.Pi);
                rayOuter.Width = 42f * scale * Mathf.Max(0.1f, w);
                rayCore.Width = 16f * scale * Mathf.Max(0.1f, w);
                pillar.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(w * 1.2f, 0f, 1f));
            }), 0f, 1f, 0.34f);
            pillarTween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(pillar))
                    pillar.QueueFreeSafely();
            }));
        }

        public static void PlaySpellOverload(Creature owner, int overloadCount)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var ownerNode = owner.GetCreatureNode();
            if (container == null || ownerNode == null)
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(ownerNode) * 1.35f;
            var boost = Mathf.Clamp(1f + Math.Max(0, overloadCount - 1) * 0.14f, 1f, 1.7f);
            var center = ownerNode.VfxSpawnPosition;
            var wandPos = MagicWandVfxOrigin.Resolve(ownerNode);

            var overloadCrimson = new Color(1f, 0.18f, 0.26f, 0.98f);
            var overloadAmber = new Color(1f, 0.62f, 0.14f, 0.96f);
            var surgeCyan = new Color(0.36f, 0.95f, 1f, 0.98f);
            var coreWhite = new Color(1f, 0.96f, 0.94f, 1f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, coreWhite, surgeCyan, 1.3f * boost, 0.22f);
            PixelVfxPrimitives.SpawnMuzzleFlash(container, center, coreWhite, overloadCrimson, 1.15f * boost, 0.24f);
            PixelVfxPrimitives.SpawnSlashMark(container, center, 0.68f, 145f * scale * boost, 18f, overloadCrimson, overloadAmber, 0.22f);
            PixelVfxPrimitives.SpawnSlashMark(container, center, -0.68f, 145f * scale * boost, 18f, surgeCyan, coreWhite, 0.22f);
            for (var v = 0; v < 6; v++)
            {
                var va = Mathf.Tau * v / 6f + (float)GD.RandRange(-0.2, 0.2);
                var vDrift = new Vector2(Mathf.Cos(va), Mathf.Sin(va)) * (float)GD.RandRange(60.0, 125.0) * scale;
                PixelVfxPrimitives.SpawnCloudPuff(
                    container,
                    center,
                    vDrift,
                    v % 2 == 0 ? overloadCrimson : surgeCyan,
                    0.45f * scale,
                    1.25f * scale,
                    0.34f,
                    additive: true);
            }

            var arcCount = Mathf.Clamp(5 + overloadCount, 5, 9);
            for (var a = 0; a < arcCount; a++)
            {
                var ang = Mathf.Tau * a / arcCount + (float)GD.RandRange(-0.25, 0.25);
                var origin = a % 2 == 0 ? center : wandPos;
                var dest = origin + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(95.0, 185.0) * scale * boost;
                PixelVfxPrimitives.SpawnElectricArc(
                    container, origin, dest, 9f * boost,
                    a % 2 == 0 ? overloadCrimson : surgeCyan, coreWhite, 0.30f, 7, 22f);
            }

            for (var i = 0; i < 18; i++)
            {
                var ang = Mathf.Tau * i / 18f + (float)GD.RandRange(-0.2, 0.2);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(135.0, 340.0) * boost;
                var col = (i % 3) switch
                {
                    0 => overloadCrimson,
                    1 => surgeCyan,
                    _ => overloadAmber,
                };
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, center, vel, col,
                    (float)GD.RandRange(1.4, 2.4), 0.38f, 200f, i % 3 == 0, true);
            }
        }
    }
}
