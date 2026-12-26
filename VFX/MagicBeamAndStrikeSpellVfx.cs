using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static class MagicBeamAndStrikeSpellVfx
    {
        public static void PlayLightsaberTriBeam(Creature caster, Creature target, int beamCount = 3)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            var targetNode = target.GetCreatureNode();
            if (container == null || casterNode == null || targetNode == null)
                return;

            var count = Math.Clamp(beamCount, 3, 6);
            var coreWhite = new Color(0.94f, 1f, 0.94f, 1f);
            var saberGreen = new Color(0.28f, 1f, 0.42f, 0.96f);
            var outerEmerald = new Color(0.06f, 0.82f, 0.28f, 0.62f);

            for (var i = 0; i < count; i++)
            {
                var beamIndex = i;
                var delay = i * 0.065f;
                var runner = new Node2D { ZIndex = 34 };
                container.AddChildSafely(runner);

                var waitTween = runner.CreateTween();
                if (delay > 0f)
                    waitTween.TweenInterval(delay);

                waitTween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(runner))
                        runner.QueueFreeSafely();
                    if (!GodotObject.IsInstanceValid(container))
                        return;
                    if (!GodotObject.IsInstanceValid(casterNode) || !GodotObject.IsInstanceValid(targetNode))
                        return;

                    var start = MagicWandVfxOrigin.Resolve(casterNode);
                    var centerEnd = targetNode.VfxSpawnPosition;
                    var dir = (centerEnd - start).Normalized();
                    if (dir == Vector2.Zero)
                        dir = Vector2.Right;
                    var perp = new Vector2(-dir.Y, dir.X);

                    var spread = beamIndex switch
                    {
                        0 => -34f,
                        1 => 0f,
                        2 => 34f,
                        _ => (float)GD.RandRange(-40.0, 40.0),
                    };

                    var beamStart = start + perp * (spread * 0.4f);
                    var beamEnd = centerEnd + perp * spread + dir * 36f;

                    var root = new Node2D { ZIndex = 34 };
                    container.AddChildSafely(root);

                    var outer = PixelVfxPrimitives.CreateAdditiveLine(42f, outerEmerald, outerEmerald, false, 34);
                    var mid = PixelVfxPrimitives.CreateAdditiveLine(20f, saberGreen, saberGreen, false, 34);
                    var core = PixelVfxPrimitives.CreateAdditiveLine(8f, coreWhite, coreWhite, false, 34);

                    outer.Points = [beamStart, beamEnd];
                    mid.Points = [beamStart, beamEnd];
                    core.Points = [beamStart, beamEnd];

                    root.AddChild(outer);
                    root.AddChild(mid);
                    root.AddChild(core);

                    var slashAngle = beamIndex switch
                    {
                        0 => -0.65f,
                        1 => 0.55f,
                        _ => -0.15f,
                    };
                    var hitPt = centerEnd + perp * (spread * 0.5f);
                    PixelVfxPrimitives.SpawnSlashMark(container, hitPt, slashAngle, 185f, 26f, saberGreen, coreWhite, 0.24f);
                    PixelVfxPrimitives.SpawnMuzzleFlash(container, beamStart, coreWhite, saberGreen, 0.85f, 0.14f);

                    for (var s = 0; s < 6; s++)
                    {
                        var a = (float)GD.RandRange(0.0, Mathf.Tau);
                        var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(130.0, 310.0);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, hitPt, vel,
                            s % 2 == 0 ? coreWhite : saberGreen, 1.4f, 0.22f, 220f, s == 0, true);
                    }

                    var fade = root.CreateTween();
                    fade.TweenMethod(Callable.From<float>(t =>
                    {
                        if (!GodotObject.IsInstanceValid(root))
                            return;

                        var env = 1f - t;
                        outer.Width = 42f * env;
                        mid.Width = 20f * env;
                        core.Width = 8f * env;
                        root.Modulate = new Color(1f, 1f, 1f, env);
                    }), 0f, 1f, 0.20f);
                    fade.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(root))
                            root.QueueFreeSafely();
                    }));
                }));
            }
        }

        public static void PlayChainLightning(Creature caster, IReadOnlyList<Creature> chainTargets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || chainTargets.Count == 0)
                return;

            var coreWhite = new Color(0.95f, 0.99f, 1f, 1f);
            var arcCyan = new Color(0.45f, 0.88f, 1f, 0.96f);
            var electricBlue = new Color(0.20f, 0.55f, 1f, 0.72f);

            var nodes = new List<Vector2> { MagicWandVfxOrigin.Resolve(casterNode) };
            foreach (var enemy in chainTargets)
            {
                var enemyNode = enemy.GetCreatureNode();
                if (enemyNode != null)
                    nodes.Add(enemyNode.VfxSpawnPosition);
            }

            if (nodes.Count < 2)
                return;

            PixelVfxPrimitives.SpawnMuzzleFlash(container, nodes[0], coreWhite, arcCyan, 1.0f, 0.16f);

            for (var seg = 0; seg < nodes.Count - 1; seg++)
            {
                var from = nodes[seg];
                var to = nodes[seg + 1];
                var delay = seg * 0.06f;

                var holder = new Node2D { ZIndex = 34 };
                container.AddChildSafely(holder);

                var tween = holder.CreateTween();
                if (delay > 0f)
                    tween.TweenInterval(delay);

                tween.TweenCallback(Callable.From(() =>
                {
                    if (!GodotObject.IsInstanceValid(holder) || !GodotObject.IsInstanceValid(container))
                        return;

                    var outer = PixelVfxPrimitives.CreateAdditiveLine(32f, electricBlue, electricBlue, false, 34);
                    var mid = PixelVfxPrimitives.CreateAdditiveLine(14f, arcCyan, arcCyan, false, 34);
                    var core = PixelVfxPrimitives.CreateAdditiveLine(5.5f, coreWhite, coreWhite, false, 34);
                    var fork = PixelVfxPrimitives.CreateAdditiveLine(4.5f, arcCyan, new Color(coreWhite, 0.3f), false, 34);

                    holder.AddChild(outer);
                    holder.AddChild(mid);
                    holder.AddChild(core);
                    holder.AddChild(fork);

                    PixelVfxPrimitives.SpawnMuzzleFlash(container, to, coreWhite, arcCyan, 1.05f, 0.20f);
                    for (var c = 0; c < 5; c++)
                    {
                        var ca1 = Mathf.Tau * c / 5f + (float)GD.RandRange(-0.25, 0.25);
                        var ca2 = ca1 + (float)GD.RandRange(1.4, 2.5);
                        PixelVfxPrimitives.SpawnElectricArc(
                            container,
                            to + new Vector2(Mathf.Cos(ca1), Mathf.Sin(ca1)) * 58f,
                            to + new Vector2(Mathf.Cos(ca2), Mathf.Sin(ca2)) * 72f,
                            7.5f,
                            arcCyan,
                            coreWhite,
                            0.28f,
                            6,
                            24f);
                    }

                    for (var s = 0; s < 10; s++)
                    {
                        var a = (float)GD.RandRange(0.0, Mathf.Tau);
                        var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(140.0, 360.0);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, to, vel, s % 2 == 0 ? coreWhite : arcCyan,
                            1.5f, 0.26f, 200f, s % 3 == 0, true);
                    }

                    var boltTween = holder.CreateTween();
                    boltTween.TweenMethod(Callable.From<float>(t =>
                    {
                        if (!GodotObject.IsInstanceValid(holder))
                            return;

                        var pts = BuildLightningPoints(from, to, 9, 40f);
                        outer.Points = pts;
                        mid.Points = pts;
                        core.Points = pts;

                        var midIdx = pts.Length / 2;
                        var branchEnd = pts[midIdx] + new Vector2(
                            (float)GD.RandRange(-105.0, 105.0),
                            (float)GD.RandRange(-105.0, 105.0));
                        fork.Points = BuildLightningPoints(pts[midIdx], branchEnd, 4, 24f);

                        var env = 1f - t;
                        holder.Modulate = new Color(1f, 1f, 1f, env);
                    }), 0f, 1f, 0.24f);
                    boltTween.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(holder))
                            holder.QueueFreeSafely();
                    }));
                }));
            }
        }

        public static void PlayChainsaw(Creature caster, IReadOnlyList<Creature> targets, int slices)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var wandPos = MagicWandVfxOrigin.Resolve(casterNode);
            var sparkYellow = new Color(1f, 0.88f, 0.36f, 1f);
            var sparkOrange = new Color(1f, 0.50f, 0.14f, 0.96f);
            var steelWhite = new Color(0.96f, 0.98f, 1f, 1f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, steelWhite, sparkOrange, 0.8f, 0.14f);

            var burstCount = Math.Clamp(slices, 4, 8);
            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var pos = targetNode.VfxSpawnPosition;
                for (var i = 0; i < burstCount; i++)
                {
                    var delay = i * 0.045f;
                    var holder = new Node2D { ZIndex = 34 };
                    container.AddChildSafely(holder);

                    var tween = holder.CreateTween();
                    if (delay > 0f)
                        tween.TweenInterval(delay);

                    tween.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(holder))
                            holder.QueueFreeSafely();
                        if (!GodotObject.IsInstanceValid(container))
                            return;

                        var jitterPos = pos + new Vector2(
                            (float)GD.RandRange(-28.0, 28.0),
                            (float)GD.RandRange(-32.0, 32.0));
                        var angle = (float)GD.RandRange(-1.15, 1.15);
                        var len = (float)GD.RandRange(135.0, 205.0);
                        PixelVfxPrimitives.SpawnSlashMark(container, jitterPos, angle, len, 22f, sparkOrange, steelWhite, 0.15f);
                        PixelVfxPrimitives.SpawnSlashMark(container, jitterPos, angle + 0.18f, len * 0.72f, 12f, sparkYellow, steelWhite, 0.12f);

                        for (var s = 0; s < 5; s++)
                        {
                            var a = (float)GD.RandRange(-Mathf.Pi * 0.95, 0.35);
                            var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(160.0, 420.0);
                            PixelVfxPrimitives.SpawnPixelSpark(
                                container, jitterPos, vel, s % 2 == 0 ? sparkYellow : sparkOrange,
                                (float)GD.RandRange(1.1, 1.8), 0.24f, 520f, false, true);
                        }
                    }));
                }
            }
        }

        public static void PlayMeteor(Creature caster, IReadOnlyList<Creature> targets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var wandPos = MagicWandVfxOrigin.Resolve(casterNode);
            var magmaWhite = new Color(1f, 0.96f, 0.80f, 1f);
            var fireOrange = new Color(1f, 0.50f, 0.10f, 0.96f);
            var lavaRed = new Color(0.95f, 0.18f, 0.08f, 0.86f);
            var rockDark = new Color(0.28f, 0.14f, 0.10f, 0.96f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, magmaWhite, fireOrange, 1.0f, 0.18f);

            var index = 0;
            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                var start = end + new Vector2(-260f, -460f);
                var delay = index * 0.07f;
                var triggerShake = index == 0;

                var trail = PixelVfxPrimitives.CreateAdditiveLine(58f, new Color(lavaRed, 0f), fireOrange, true, 33);
                var innerTrail = PixelVfxPrimitives.CreateAdditiveLine(26f, new Color(fireOrange, 0f), magmaWhite, true, 33);
                container.AddChildSafely(trail);
                container.AddChildSafely(innerTrail);

                var meteor = new Node2D { GlobalPosition = start, Visible = delay <= 0f, Scale = Vector2.One * 1.85f, ZIndex = 34 };
                var aura = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.GlowTexture, fireOrange, Vector2.One * 2.1f);
                var rock = new Polygon2D
                {
                    Polygon = PixelVfxPrimitives.BuildPolygonRingPoints(24f, 22f, 7),
                    Color = rockDark,
                };
                var crust = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.RingTexture, fireOrange, Vector2.One * 0.62f);
                var hot = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.GlowTexture, magmaWhite, Vector2.One * 0.8f);

                meteor.AddChild(aura);
                meteor.AddChild(rock);
                meteor.AddChild(crust);
                meteor.AddChild(hot);
                container.AddChildSafely(meteor);

                var pts = new List<Vector2>(10);
                var tick = 0;
                var tween = meteor.CreateTween();
                if (delay > 0f)
                {
                    tween.TweenInterval(delay);
                    tween.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(meteor))
                            meteor.Visible = true;
                    }));
                }

                tween.TweenMethod(Callable.From<float>(p =>
                {
                    if (!GodotObject.IsInstanceValid(meteor))
                        return;

                    var pos = start.Lerp(end, p * p);
                    meteor.GlobalPosition = pos;
                    rock.Rotation = p * 7f;
                    pts.Add(pos);
                    if (pts.Count > 10)
                        pts.RemoveAt(0);
                    var arr = pts.ToArray();
                    if (GodotObject.IsInstanceValid(trail))
                        trail.Points = arr;
                    if (GodotObject.IsInstanceValid(innerTrail))
                        innerTrail.Points = arr;

                    tick++;
                    if (tick % 2 == 0 && GodotObject.IsInstanceValid(container))
                    {
                        var vel = new Vector2((float)GD.RandRange(-110.0, 40.0), (float)GD.RandRange(-160.0, -40.0));
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, pos, vel, tick % 4 == 0 ? magmaWhite : fireOrange,
                            (float)GD.RandRange(1.5, 2.5), 0.30f, -80f, false, true);
                    }
                }), 0f, 1f, 0.28f);

                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(meteor))
                        meteor.QueueFreeSafely();
                    PixelVfxPrimitives.FadeAndFreeLine(trail, 0.18f);
                    PixelVfxPrimitives.FadeAndFreeLine(innerTrail, 0.18f);

                    if (!GodotObject.IsInstanceValid(container))
                        return;

                    if (triggerShake)
                        NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Normal);

                    PixelVfxPrimitives.SpawnFlameTongues(container, end, 7, 1.45f, lavaRed, fireOrange, magmaWhite, 0.48f);
                    PixelVfxPrimitives.SpawnGroundShockwave(container, end + new Vector2(0f, 34f), fireOrange, 26f, 210f, 0.36f, 16f, 0.28f);
                    for (var mp = 0; mp < 7; mp++)
                    {
                        var ma = Mathf.Tau * mp / 7f;
                        var mDrift = new Vector2(Mathf.Cos(ma) * 95f, Mathf.Sin(ma) * 45f - 65f);
                        var isAsh = mp % 2 == 0;
                        PixelVfxPrimitives.SpawnCloudPuff(
                            container,
                            end + new Vector2((float)GD.RandRange(-24.0, 24.0), 12f),
                            mDrift,
                            isAsh ? new Color(0.18f, 0.10f, 0.08f, 0.72f) : new Color(1f, 0.44f, 0.10f, 0.78f),
                            0.65f,
                            isAsh ? 2.1f : 1.75f,
                            isAsh ? 0.56f : 0.42f,
                            additive: !isAsh,
                            zIndex: isAsh ? 33 : 35);
                    }

                    for (var f = 0; f < 4; f++)
                    {
                        var crackAngle = f switch
                        {
                            0 => -0.18f,
                            1 => 0.22f,
                            2 => Mathf.Pi - 0.22f,
                            _ => Mathf.Pi + 0.18f,
                        };
                        var crackEnd = end + new Vector2(0f, 36f) + new Vector2(Mathf.Cos(crackAngle), Mathf.Sin(crackAngle) * 0.35f) * (float)GD.RandRange(95.0, 155.0);
                        PixelVfxPrimitives.SpawnElectricArc(
                            container, end + new Vector2(0f, 36f), crackEnd, 8f, lavaRed, magmaWhite, 0.42f, 5, 14f);
                    }

                    for (var c = 0; c < 8; c++)
                    {
                        var a = (float)GD.RandRange(-Mathf.Pi * 0.92, -Mathf.Pi * 0.08);
                        var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(170.0, 420.0);
                        PixelVfxPrimitives.SpawnPolygonShard(
                            container,
                            end,
                            PixelVfxPrimitives.BuildPolygonRingPoints((float)GD.RandRange(12.0, 20.0), (float)GD.RandRange(10.0, 18.0), 5),
                            vel,
                            c % 2 == 0 ? fireOrange : rockDark,
                            0.52f,
                            620f,
                            11f,
                            additive: c % 2 == 0);
                    }

                    for (var i = 0; i < 18; i++)
                    {
                        var a = (float)GD.RandRange(-Mathf.Pi * 0.95, -Mathf.Pi * 0.05);
                        var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(160.0, 440.0);
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, end, vel, i % 3 == 0 ? magmaWhite : i % 3 == 1 ? fireOrange : lavaRed,
                            (float)GD.RandRange(1.5, 2.5), 0.46f, 480f, i % 5 == 0, true);
                    }
                }));

                index++;
            }
        }

        public static void PlaySummonBoulder(Creature caster, Creature target)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            var targetNode = target.GetCreatureNode();
            if (container == null || casterNode == null || targetNode == null)
                return;

            var wandPos = MagicWandVfxOrigin.Resolve(casterNode);
            var end = targetNode.VfxSpawnPosition;
            var dropStart = end + new Vector2(0f, -340f);

            var earthGold = new Color(0.95f, 0.78f, 0.36f, 0.92f);
            var rockGray = new Color(0.50f, 0.46f, 0.42f, 1f);
            var rockLight = new Color(0.74f, 0.68f, 0.60f, 1f);
            var dustTan = new Color(0.76f, 0.64f, 0.48f, 0.65f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, Colors.White, earthGold, 0.9f, 0.16f);
            PixelVfxPrimitives.SpawnShockwaveRing(container, dropStart, earthGold, 0.25f, 1.4f, 0.22f);

            var boulder = new Node2D { GlobalPosition = dropStart, Scale = Vector2.One * 1.75f, ZIndex = 34 };
            var mainRock = new Polygon2D
            {
                Polygon =
                [
                    new Vector2(-34f, -12f), new Vector2(-18f, -34f), new Vector2(16f, -32f),
                    new Vector2(36f, -8f), new Vector2(28f, 24f), new Vector2(-4f, 34f), new Vector2(-30f, 18f)
                ],
                Color = rockGray,
            };
            var highlight = new Polygon2D
            {
                Polygon = [new Vector2(-18f, -26f), new Vector2(10f, -24f), new Vector2(18f, -8f), new Vector2(-8f, -6f)],
                Color = rockLight,
            };
            var runeGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.RingTexture, earthGold, Vector2.One * 0.95f);

            boulder.AddChild(runeGlow);
            boulder.AddChild(mainRock);
            boulder.AddChild(highlight);
            container.AddChildSafely(boulder);

            var tween = boulder.CreateTween();
            tween.TweenMethod(Callable.From<float>(p =>
            {
                if (!GodotObject.IsInstanceValid(boulder))
                    return;

                boulder.GlobalPosition = dropStart.Lerp(end, p * p * p);
                boulder.Rotation = p * 2.4f;
                runeGlow.Modulate = new Color(earthGold.R, earthGold.G, earthGold.B, 1f - p * 0.7f);
            }), 0f, 1f, 0.26f);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(boulder))
                    boulder.QueueFreeSafely();
                if (!GodotObject.IsInstanceValid(container))
                    return;

                NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short);

                for (var f = 0; f < 4; f++)
                {
                    var crackDir = new Vector2(f < 2 ? -1f : 1f, f % 2 == 0 ? -0.22f : 0.26f).Normalized();
                    var crackStart = end + new Vector2(0f, 32f);
                    var crackEnd = crackStart + crackDir * (float)GD.RandRange(95.0, 155.0);
                    PixelVfxPrimitives.SpawnElectricArc(container, crackStart, crackEnd, 7f, earthGold, rockLight, 0.38f, 5, 12f);
                }

                for (var r = 0; r < 8; r++)
                {
                    var a = (float)GD.RandRange(-Mathf.Pi * 0.92, -Mathf.Pi * 0.08);
                    var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(180.0, 420.0);
                    PixelVfxPrimitives.SpawnPolygonShard(
                        container,
                        end + new Vector2((float)GD.RandRange(-24.0, 24.0), 10f),
                        PixelVfxPrimitives.BuildPolygonRingPoints((float)GD.RandRange(14.0, 24.0), (float)GD.RandRange(11.0, 20.0), 6),
                        vel,
                        r % 2 == 0 ? rockGray : rockLight,
                        0.52f,
                        720f,
                        10f);
                }

                for (var i = 0; i < 6; i++)
                {
                    var dust = new Sprite2D
                    {
                        Texture = PixelVfxPrimitives.GlowTexture,
                        Modulate = dustTan,
                        Scale = Vector2.One * (float)GD.RandRange(0.9, 1.5),
                        GlobalPosition = end + new Vector2((float)GD.RandRange(-40.0, 40.0), 22f),
                        ZIndex = 32,
                    };
                    container.AddChildSafely(dust);
                    var dirX = i < 3 ? -1f : 1f;
                    var dt = dust.CreateTween();
                    dt.SetParallel();
                    dt.TweenProperty(dust, "global_position",
                        dust.GlobalPosition + new Vector2(dirX * (float)GD.RandRange(55.0, 125.0), (float)GD.RandRange(-35.0, -5.0)), 0.42f)
                        .SetTrans(Tween.TransitionType.Quad)
                        .SetEase(Tween.EaseType.Out);
                    dt.TweenProperty(dust, "modulate:a", 0f, 0.42f);
                    dt.Chain().TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(dust))
                            dust.QueueFreeSafely();
                    }));
                }

                for (var i = 0; i < 14; i++)
                {
                    var a = (float)GD.RandRange(-Mathf.Pi * 0.92, -Mathf.Pi * 0.08);
                    var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(140.0, 360.0);
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container, end + new Vector2(0f, 16f), vel,
                        i % 3 == 0 ? earthGold : rockLight,
                        (float)GD.RandRange(1.6, 2.6), 0.42f, 640f, false, false);
                }
            }));
        }

        public static void PlayNuclearWeapon(Creature caster, IReadOnlyList<Creature> targets, int xValue)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var sum = Vector2.Zero;
            var valid = 0;
            foreach (var enemy in targets)
            {
                var node = enemy.GetCreatureNode();
                if (node == null)
                    continue;
                sum += node.VfxSpawnPosition;
                valid++;
            }

            if (valid == 0)
                return;

            var blastCenter = sum / valid + new Vector2(0f, 26f);
            var dropStart = blastCenter + new Vector2(-175f, -560f);
            var scaleBoost = Mathf.Clamp(1.18f + xValue * 0.14f, 1.24f, 1.85f);

            var nukeWhite = new Color(1f, 0.99f, 0.90f, 1f);
            var nukeYellow = new Color(1f, 0.86f, 0.30f, 0.96f);
            var nukeOrange = new Color(1f, 0.44f, 0.09f, 0.94f);
            var nukeCrimson = new Color(0.84f, 0.18f, 0.07f, 0.88f);
            var smokeDark = new Color(0.16f, 0.10f, 0.09f, 0.86f);
            var smokeMid = new Color(0.32f, 0.15f, 0.10f, 0.80f);
            var wilsonMist = new Color(1f, 0.95f, 0.82f, 0.82f);
            var radLime = new Color(0.70f, 1f, 0.26f, 0.90f);

            var wandPos = MagicWandVfxOrigin.Resolve(casterNode);
            PixelVfxPrimitives.SpawnMuzzleFlash(container, wandPos, nukeWhite, radLime, 1.05f, 0.18f);

            var reticle = new Node2D { GlobalPosition = blastCenter, ZIndex = 33 };
            container.AddChildSafely(reticle);
            var reticleRing = PixelVfxPrimitives.CreateAdditiveLine(4.5f, nukeCrimson, nukeOrange, false, 33);
            reticleRing.Points = PixelVfxPrimitives.BuildPolygonRingPoints(92f, 28f, 24);
            var reticleCrossH = PixelVfxPrimitives.CreateAdditiveLine(3.2f, nukeCrimson, nukeWhite, false, 33);
            reticleCrossH.Points = [new Vector2(-115f, 0f), new Vector2(115f, 0f)];
            var reticleCrossV = PixelVfxPrimitives.CreateAdditiveLine(3.2f, nukeCrimson, nukeWhite, false, 33);
            reticleCrossV.Points = [new Vector2(0f, -34f), new Vector2(0f, 34f)];
            reticle.AddChild(reticleRing);
            reticle.AddChild(reticleCrossH);
            reticle.AddChild(reticleCrossV);

            var dropDir = (blastCenter - dropStart).Normalized();
            var bombAngle = dropDir.Angle() - Mathf.Pi * 0.5f;

            var warhead = new Node2D { GlobalPosition = dropStart, Rotation = bombAngle, ZIndex = 36 };
            var bombSprite = new Sprite2D
            {
                Texture = PixelVfxPrimitives.NukeBombTexture,
                Scale = Vector2.One * 3.35f,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            };
            var jetFlame = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.FlameTexture,
                nukeOrange,
                new Vector2(0.85f, 1.15f));
            jetFlame.Position = new Vector2(0f, -82f);
            var jetCore = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                nukeWhite,
                Vector2.One * 0.72f);
            jetCore.Position = new Vector2(0f, -68f);

            warhead.AddChild(jetFlame);
            warhead.AddChild(jetCore);
            warhead.AddChild(bombSprite);
            container.AddChildSafely(warhead);

            var trailTick = 0;
            var fall = warhead.CreateTween();
            fall.TweenMethod(Callable.From<float>(p =>
            {
                if (!GodotObject.IsInstanceValid(warhead))
                    return;

                var pos = dropStart.Lerp(blastCenter, p * p);
                warhead.GlobalPosition = pos;
                jetFlame.Scale = new Vector2(0.82f, 1.05f + 0.25f * Mathf.Sin(p * 42f));

                if (GodotObject.IsInstanceValid(reticle))
                {
                    var pulse = 1f - 0.35f * p;
                    reticle.Scale = Vector2.One * pulse;
                    reticle.Modulate = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin(p * 28f));
                }

                trailTick++;
                if (trailTick % 2 == 0 && GodotObject.IsInstanceValid(container))
                {
                    var tailPos = pos - dropDir * 72f;
                    PixelVfxPrimitives.SpawnCloudPuff(
                        container,
                        tailPos,
                        -dropDir * 24f + new Vector2((float)GD.RandRange(-24.0, 24.0), -18f),
                        trailTick % 4 == 0 ? nukeOrange : smokeDark,
                        0.42f,
                        1.15f,
                        0.32f,
                        additive: trailTick % 4 == 0,
                        zIndex: 34);
                }
            }), 0f, 1f, 0.36f);

            fall.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(warhead))
                    warhead.QueueFreeSafely();
                if (GodotObject.IsInstanceValid(reticle))
                    reticle.QueueFreeSafely();
                if (!GodotObject.IsInstanceValid(container))
                    return;

                NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Long);

                PixelVfxPrimitives.SpawnMuzzleFlash(container, blastCenter, nukeWhite, nukeYellow, 2.6f * scaleBoost, 0.32f);
                PixelVfxPrimitives.SpawnGroundShockwave(container, blastCenter, nukeWhite, 30f, 360f * scaleBoost, 0.46f, 24f, 0.26f, 0f, 36);
                PixelVfxPrimitives.SpawnGroundShockwave(container, blastCenter, nukeOrange, 24f, 285f * scaleBoost, 0.58f, 16f, 0.26f, 0.06f, 35);

                for (var g = 0; g < 12; g++)
                {
                    var side = g < 6 ? -1f : 1f;
                    var spread = ((g % 6) + 0.5f) / 6f;
                    var drift = new Vector2(side * Mathf.Lerp(110f, 320f, spread) * scaleBoost, (float)GD.RandRange(-45.0, -8.0));
                    var isFire = g % 3 == 0;
                    PixelVfxPrimitives.SpawnCloudPuff(
                        container,
                        blastCenter + new Vector2(side * 20f * spread, 6f),
                        drift,
                        isFire ? nukeOrange : smokeDark,
                        0.75f * scaleBoost,
                        2.1f * scaleBoost,
                        0.82f,
                        additive: isFire,
                        delay: 0.04f + spread * 0.08f,
                        zIndex: isFire ? 35 : 33);
                }

                for (var s = 0; s < 14; s++)
                {
                    var f = (float)s / 13f;
                    var yTarget = -255f * scaleBoost * f;
                    var xOff = (float)GD.RandRange(-28.0, 28.0) * scaleBoost * (1.1f - 0.35f * f);
                    var isCore = s % 3 == 1;
                    var col = isCore ? nukeYellow : s % 2 == 0 ? smokeDark : nukeOrange;
                    PixelVfxPrimitives.SpawnCloudPuff(
                        container,
                        blastCenter + new Vector2(xOff * 0.4f, 8f),
                        new Vector2(xOff, yTarget),
                        col,
                        (isCore ? 0.80f : 1.05f) * scaleBoost,
                        (isCore ? 1.55f : 2.15f) * scaleBoost,
                        0.96f,
                        additive: isCore || s % 2 == 1,
                        delay: f * 0.16f,
                        zIndex: isCore ? 36 : s % 2 == 0 ? 34 : 35);
                }

                PixelVfxPrimitives.SpawnGroundShockwave(
                    container,
                    blastCenter + new Vector2(0f, -155f * scaleBoost),
                    wilsonMist,
                    38f * scaleBoost,
                    165f * scaleBoost,
                    0.78f,
                    18f * scaleBoost,
                    0.28f,
                    0.12f,
                    37);

                (float X, float Y, float Scale, int Layer)[] capLayout =
                [
                    (0f, -295f, 2.65f, 0),
                    (-88f, -280f, 2.35f, 0),
                    (88f, -280f, 2.35f, 0),
                    (-155f, -248f, 2.15f, 0),
                    (155f, -248f, 2.15f, 0),
                    (-54f, -326f, 2.25f, 0),
                    (54f, -326f, 2.25f, 0),
                    (0f, -342f, 2.30f, 0),

                    (-130f, -228f, 2.05f, 1),
                    (130f, -228f, 2.05f, 1),
                    (-68f, -238f, 2.20f, 1),
                    (68f, -238f, 2.20f, 1),
                    (0f, -252f, 2.35f, 1),
                    (-104f, -264f, 1.95f, 1),
                    (104f, -264f, 1.95f, 1),

                    (0f, -242f, 1.85f, 2),
                    (-58f, -234f, 1.65f, 2),
                    (58f, -234f, 1.65f, 2),
                    (0f, -276f, 1.75f, 2),
                ];

                for (var c = 0; c < capLayout.Length; c++)
                {
                    var (lx, ly, ls, layer) = capLayout[c];
                    var startOffset = new Vector2(lx * 0.30f, ly * 0.38f) * scaleBoost;
                    var drift = new Vector2(lx * 0.85f, ly * 0.72f) * scaleBoost;
                    var col = layer switch
                    {
                        0 => c % 2 == 0 ? smokeDark : smokeMid,
                        1 => c % 2 == 0 ? nukeOrange : nukeCrimson,
                        _ => c % 2 == 0 ? nukeYellow : nukeWhite,
                    };
                    var isAdditive = layer >= 1;
                    PixelVfxPrimitives.SpawnCloudPuff(
                        container,
                        blastCenter + startOffset,
                        drift,
                        col,
                        ls * 0.42f * scaleBoost,
                        ls * 1.18f * scaleBoost,
                        layer == 0 ? 1.18f : layer == 1 ? 1.02f : 0.86f,
                        additive: isAdditive,
                        delay: 0.08f + (c % 5) * 0.025f,
                        zIndex: layer == 0 ? 34 : layer == 1 ? 35 : 36);
                }

                PixelVfxPrimitives.SpawnFlameTongues(container, blastCenter, 8, 1.45f * scaleBoost, nukeCrimson, nukeOrange, nukeWhite, 0.62f);

                for (var d = 0; d < 10; d++)
                {
                    var a = (float)GD.RandRange(-Mathf.Pi * 0.92, -Mathf.Pi * 0.08);
                    var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(210.0, 480.0);
                    PixelVfxPrimitives.SpawnPolygonShard(
                        container,
                        blastCenter,
                        PixelVfxPrimitives.BuildPolygonRingPoints((float)GD.RandRange(9.0, 16.0), (float)GD.RandRange(7.0, 14.0), 5),
                        vel,
                        d % 3 == 0 ? nukeOrange : smokeDark,
                        0.68f,
                        660f,
                        12f,
                        additive: d % 3 == 0);
                }

                for (var i = 0; i < 28; i++)
                {
                    var a = (float)GD.RandRange(-Mathf.Pi * 0.98, -Mathf.Pi * 0.02);
                    var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(180.0, 540.0);
                    var col = (i % 4) switch
                    {
                        0 => nukeWhite,
                        1 => nukeYellow,
                        2 => nukeOrange,
                        _ => radLime,
                    };
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container, blastCenter, vel, col,
                        (float)GD.RandRange(1.5, 2.6), (float)GD.RandRange(0.48, 0.88),
                        gravity: 300f, cross: i % 4 == 0, flicker: true);
                }
            }));
        }

        public static void PlayGravitationalSingularity(Creature caster, IReadOnlyList<Creature> targets)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var voidBlack = new Color(0.03f, 0.01f, 0.07f, 0.98f);
            var horizonWhite = new Color(0.92f, 0.86f, 1f, 1f);
            var gravityViolet = new Color(0.55f, 0.24f, 1f, 0.92f);
            var deepIndigo = new Color(0.26f, 0.14f, 0.78f, 0.72f);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, horizonWhite, gravityViolet, 1.0f, 0.18f);

            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                var hole = new Node2D { GlobalPosition = start, Scale = Vector2.One * 1.8f, ZIndex = 35 };
                var outerGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.GlowTexture, deepIndigo, Vector2.One * 1.4f);
                var accretion = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.RingTexture, gravityViolet, new Vector2(0.85f, 0.42f));
                var rim = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.RingTexture, horizonWhite, Vector2.One * 0.48f);
                var core = new Sprite2D
                {
                    Texture = PixelVfxPrimitives.DiscTexture,
                    Modulate = voidBlack,
                    Scale = Vector2.One * 0.46f,
                };

                hole.AddChild(outerGlow);
                hole.AddChild(accretion);
                hole.AddChild(core);
                hole.AddChild(rim);
                container.AddChildSafely(hole);

                var fly = hole.CreateTween();
                fly.TweenMethod(Callable.From<float>(p =>
                {
                    if (!GodotObject.IsInstanceValid(hole))
                        return;

                    hole.GlobalPosition = start.Lerp(end, 1f - Mathf.Pow(1f - p, 1.6f));
                    accretion.Rotation = p * 8f;
                }), 0f, 1f, 0.22f);

                fly.TweenCallback(Callable.From(() =>
                {
                    if (!GodotObject.IsInstanceValid(hole) || !GodotObject.IsInstanceValid(container))
                        return;

                    var arms = new Line2D[4];
                    for (var armIdx = 0; armIdx < arms.Length; armIdx++)
                    {
                        var arm = PixelVfxPrimitives.CreateAdditiveLine(5.5f, new Color(gravityViolet, 0f), horizonWhite, true, 36);
                        var baseAngle = Mathf.Tau * armIdx / arms.Length;
                        var armPts = new Vector2[9];
                        for (var k = 0; k < armPts.Length; k++)
                        {
                            var f = (float)k / (armPts.Length - 1);
                            var r = Mathf.Lerp(56f, 8f, f);
                            var a = baseAngle + f * 2.4f;
                            armPts[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        }
                        arm.Points = armPts;
                        hole.AddChild(arm);
                        arms[armIdx] = arm;
                    }

                    for (var i = 0; i < 14; i++)
                    {
                        var angle = Mathf.Tau * i / 14f + (float)GD.RandRange(-0.2, 0.2);
                        var radius = (float)GD.RandRange(115.0, 190.0);
                        var pStart = end + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                        var star = PixelVfxPrimitives.CreateAdditiveSprite(
                            PixelVfxPrimitives.PixelSquareTexture,
                            i % 2 == 0 ? horizonWhite : gravityViolet,
                            Vector2.One * 2.8f, nearest: true);
                        star.GlobalPosition = pStart;
                        star.ZIndex = 36;
                        container.AddChildSafely(star);

                        var pull = star.CreateTween();
                        pull.TweenMethod(Callable.From<float>(t =>
                        {
                            if (!GodotObject.IsInstanceValid(star))
                                return;

                            var r = Mathf.Lerp(radius, 4f, t * t);
                            var a = angle + t * 4.2f;
                            star.GlobalPosition = end + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                            star.Scale = Vector2.One * Mathf.Lerp(2.8f, 0.4f, t);
                        }), 0f, 1f, 0.34f);
                        pull.TweenCallback(Callable.From(() =>
                        {
                            if (GodotObject.IsInstanceValid(star))
                                star.QueueFreeSafely();
                        }));
                    }

                    var implode = hole.CreateTween();
                    implode.TweenMethod(Callable.From<float>(t =>
                    {
                        if (!GodotObject.IsInstanceValid(hole))
                            return;

                        var expand = t < 0.7f ? 1.8f + t * 1.6f : Mathf.Lerp(2.92f, 0.08f, (t - 0.7f) / 0.3f);
                        hole.Scale = Vector2.One * expand;
                        accretion.Rotation = 8f + t * 14f;
                        for (var armIdx = 0; armIdx < arms.Length; armIdx++)
                            arms[armIdx].Rotation = t * 10f;
                    }), 0f, 1f, 0.38f);
                    implode.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(hole))
                            hole.QueueFreeSafely();
                        if (!GodotObject.IsInstanceValid(container))
                            return;

                        NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
                        PixelVfxPrimitives.SpawnSlashMark(container, end, 0.35f, 210f, 20f, gravityViolet, horizonWhite, 0.28f);
                        PixelVfxPrimitives.SpawnSlashMark(container, end, -1.15f, 185f, 18f, deepIndigo, horizonWhite, 0.28f);
                        for (var vp = 0; vp < 6; vp++)
                        {
                            var va = Mathf.Tau * vp / 6f;
                            var vDrift = new Vector2(Mathf.Cos(va), Mathf.Sin(va)) * (float)GD.RandRange(55.0, 125.0);
                            PixelVfxPrimitives.SpawnCloudPuff(
                                container, end, vDrift, vp % 2 == 0 ? voidBlack : gravityViolet,
                                0.55f, 1.65f, 0.38f, additive: vp % 2 != 0);
                        }
                        for (var r = 0; r < 6; r++)
                        {
                            var ra = Mathf.Tau * r / 6f + (float)GD.RandRange(-0.2, 0.2);
                            var rvel = new Vector2(Mathf.Cos(ra), Mathf.Sin(ra)) * (float)GD.RandRange(170.0, 340.0);
                                PixelVfxPrimitives.SpawnPolygonShard(
                                    container,
                                    end,
                                    [new Vector2(22f, 0f), new Vector2(0f, -7f), new Vector2(-18f, 0f), new Vector2(0f, 7f)],
                                    rvel,
                                    r % 2 == 0 ? horizonWhite : gravityViolet,
                                    0.34f,
                                    120f,
                                    14f,
                                    additive: true);
                        }
                    }));
                }));
            }
        }

        public static void PlayAuraOfChaos(
            Creature caster,
            IReadOnlyList<Creature> targets,
            int xValue,
            IReadOnlyList<int>? rolledEffects = null)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            var casterNode = caster.GetCreatureNode();
            if (container == null || casterNode == null || targets.Count == 0)
                return;

            var targetPositions = new List<Vector2>(targets.Count);
            foreach (var enemy in targets)
            {
                var node = enemy.GetCreatureNode();
                if (node != null)
                    targetPositions.Add(node.VfxSpawnPosition);
            }

            if (targetPositions.Count == 0)
                return;

            var center = Vector2.Zero;
            var minX = float.MaxValue;
            var maxX = float.MinValue;
            foreach (var pos in targetPositions)
            {
                center += pos;
                minX = Mathf.Min(minX, pos.X);
                maxX = Mathf.Max(maxX, pos.X);
            }

            center /= targetPositions.Count;
            var formationSpan = Mathf.Clamp((maxX - minX) * 0.55f + 165f, 180f, 360f);

            var wandPos = MagicWandVfxOrigin.Resolve(casterNode);
            var empowered = xValue >= 4;

            var venomGreen = new Color(0.32f, 1f, 0.28f, 0.98f);
            var venomGhost = new Color(0.70f, 1f, 0.36f, 0.62f);
            var blazeOrange = new Color(1f, 0.48f, 0.10f, 0.98f);
            var blazeGhost = new Color(1f, 0.84f, 0.28f, 0.65f);
            var doomMagenta = new Color(0.96f, 0.14f, 0.54f, 0.98f);
            var doomViolet = new Color(0.60f, 0.14f, 1f, 0.72f);
            var darkBackdrop = new Color(0.05f, 0.01f, 0.09f, empowered ? 0.66f : 0.48f);
            var chaosWhite = new Color(1f, 0.96f, 0.98f, 1f);

            Color[] mainColors = [venomGreen, blazeOrange, doomMagenta];
            Color[] ghostColors = [venomGhost, blazeGhost, doomViolet];

            for (var w = 0; w < 3; w++)
            {
                var offset = new Vector2((w - 1) * 7f, (w == 1 ? -5f : 4f));
                PixelVfxPrimitives.SpawnGroundShockwave(
                    container,
                    wandPos + offset,
                    mainColors[w],
                    14f,
                    92f + w * 14f,
                    0.26f,
                    4.5f,
                    0.68f,
                    w * 0.025f,
                    35);
            }

            var darkPool = new Sprite2D
            {
                Texture = PixelVfxPrimitives.GlowTexture,
                Modulate = new Color(darkBackdrop.R, darkBackdrop.G, darkBackdrop.B, 0f),
                GlobalPosition = center + new Vector2(0f, 16f),
                Scale = new Vector2(formationSpan / 22f, formationSpan / 46f),
                ZIndex = 31,
            };
            container.AddChildSafely(darkPool);

            var darkHold = empowered ? 0.92f : Mathf.Clamp(xValue * 0.20f + 0.36f, 0.55f, 1.05f);
            var darkTween = darkPool.CreateTween();
            darkTween.TweenProperty(darkPool, "modulate:a", darkBackdrop.A, 0.14f);
            darkTween.TweenInterval(darkHold);
            darkTween.TweenProperty(darkPool, "modulate:a", 0f, 0.28f);
            darkTween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(darkPool))
                    darkPool.QueueFreeSafely();
            }));

            if (!empowered)
            {
                var pulseCount = Math.Clamp(xValue, 1, 3);
                for (var i = 0; i < pulseCount; i++)
                {
                    var pick = rolledEffects != null && i < rolledEffects.Count && rolledEffects[i] is >= 0 and <= 2
                        ? rolledEffects[i]
                        : (int)(GD.Randi() % 3);
                    var delay = i * 0.20f;
                    var tilt = (i % 2 == 0 ? -1f : 1f) * (float)GD.RandRange(0.10, 0.26);
                    var pivotOffset = new Vector2((float)GD.RandRange(-18.0, 18.0), (float)GD.RandRange(-12.0, 12.0));
                    var rx = formationSpan * (0.92f + i * 0.10f);
                    var ry = rx * 0.48f;
                    var startAngle = (float)GD.RandRange(0.0, Mathf.Tau);
                    var direction = i % 2 == 0 ? 1f : -1f;

                    SpawnDrawnChaosCircle(
                        container,
                        center + pivotOffset,
                        rx,
                        ry,
                        tilt,
                        startAngle,
                        direction,
                        delay,
                        0.36f,
                        0.28f,
                        mainColors[pick],
                        ghostColors[pick],
                        chaosWhite,
                        () =>
                        {
                            if (!GodotObject.IsInstanceValid(container))
                                return;

                            NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
                            SpawnChaosElementOnTargets(container, targetPositions, pick, mainColors[pick], ghostColors[pick], chaosWhite, false);
                        });
                }

                return;
            }

            float[] tilts = [-0.34f, 0.30f, 0.04f];
            float[] squashY = [0.46f, 0.50f, 0.38f];
            float[] directions = [1f, -1f, 1f];
            float[] startAngles = [0.2f, 2.3f, 4.4f];
            Vector2[] pivots = [new(-14f, -8f), new(14f, 6f), new(0f, -10f)];

            for (var k = 0; k < 3; k++)
            {
                var elementIdx = k;
                var rx = formationSpan * (0.94f + k * 0.11f);
                var ry = rx * squashY[k];
                SpawnDrawnChaosCircle(
                    container,
                    center + pivots[k],
                    rx,
                    ry,
                    tilts[k],
                    startAngles[k],
                    directions[k],
                    k * 0.06f,
                    0.42f,
                    0.36f,
                    mainColors[k],
                    ghostColors[k],
                    chaosWhite,
                    () =>
                    {
                        if (!GodotObject.IsInstanceValid(container))
                            return;

                        if (elementIdx == 0)
                            NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Normal);

                        SpawnChaosElementOnTargets(
                            container, targetPositions, elementIdx, mainColors[elementIdx], ghostColors[elementIdx], chaosWhite, true);
                    },
                    onComplete: elementIdx == 2
                        ? () =>
                        {
                            if (!GodotObject.IsInstanceValid(container))
                                return;

                            for (var a = 0; a < 3; a++)
                            {
                                var ang1 = Mathf.Tau * a / 3f + (float)GD.RandRange(-0.2, 0.2);
                                var ang2 = ang1 + 2.1f;
                                var p1 = center + new Vector2(Mathf.Cos(ang1) * formationSpan, Mathf.Sin(ang1) * formationSpan * 0.44f);
                                var p2 = center + new Vector2(Mathf.Cos(ang2) * formationSpan, Mathf.Sin(ang2) * formationSpan * 0.44f);
                                PixelVfxPrimitives.SpawnElectricArc(
                                    container, p1, p2, 9f, mainColors[a], chaosWhite, 0.28f, 8, 24f);
                            }
                        }
                        : null);
            }
        }

        private static void SpawnDrawnChaosCircle(
            Node container,
            Vector2 center,
            float radiusX,
            float radiusY,
            float tilt,
            float startAngle,
            float direction,
            float delay,
            float drawDuration,
            float fadeDuration,
            Color mainColor,
            Color glowColor,
            Color coreWhite,
            Action? onMidSweep,
            Action? onComplete = null)
        {
            var root = new Node2D
            {
                GlobalPosition = center,
                Rotation = tilt,
                Visible = delay <= 0f,
                ZIndex = 35,
            };
            container.AddChildSafely(root);

            var glowLine = PixelVfxPrimitives.CreateAdditiveLine(14f, new Color(glowColor, 0.25f), glowColor, false, 34);
            var mainLine = PixelVfxPrimitives.CreateAdditiveLine(7.5f, new Color(mainColor, 0.45f), mainColor, false, 35);
            var coreLine = PixelVfxPrimitives.CreateAdditiveLine(2.8f, new Color(coreWhite, 0.55f), coreWhite, false, 36);
            var headFlare = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.FlareTexture, coreWhite, Vector2.One * 1.15f);
            var headHalo = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture, mainColor, Vector2.One * 1.10f);

            root.AddChild(glowLine);
            root.AddChild(mainLine);
            root.AddChild(coreLine);
            root.AddChild(headHalo);
            root.AddChild(headFlare);

            var midTriggered = false;
            var sparkTick = 0;
            var tween = root.CreateTween();
            if (delay > 0f)
            {
                tween.TweenInterval(delay);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(root))
                        root.Visible = true;
                }));
            }

            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var eased = 1f - Mathf.Pow(1f - t, 1.55f);
                var sweep = Mathf.Tau * eased;
                var steps = Math.Max(2, Mathf.CeilToInt(40f * eased));
                var pts = new Vector2[steps + 1];
                for (var i = 0; i <= steps; i++)
                {
                    var frac = (float)i / steps;
                    var ang = startAngle + direction * sweep * frac;
                    pts[i] = new Vector2(Mathf.Cos(ang) * radiusX, Mathf.Sin(ang) * radiusY);
                }

                glowLine.Points = pts;
                mainLine.Points = pts;
                coreLine.Points = pts;

                var headLocal = pts[^1];
                headFlare.Position = headLocal;
                headHalo.Position = headLocal;
                headFlare.Rotation = t * 10f;

                if (!midTriggered && t >= 0.35f)
                {
                    midTriggered = true;
                    onMidSweep?.Invoke();
                }

                sparkTick++;
                if (sparkTick % 2 == 0 && GodotObject.IsInstanceValid(container))
                {
                    var headWorld = root.ToGlobal(headLocal);
                    var drift = new Vector2((float)GD.RandRange(-55.0, 55.0), (float)GD.RandRange(-80.0, 25.0));
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container, headWorld, drift, sparkTick % 4 == 0 ? coreWhite : mainColor,
                        1.35f, 0.24f, 40f, sparkTick % 4 == 0, true);
                }
            }), 0f, 1f, drawDuration);

            tween.TweenCallback(Callable.From(() =>
            {
                if (!midTriggered)
                {
                    midTriggered = true;
                    onMidSweep?.Invoke();
                }

                onComplete?.Invoke();
            }));

            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var alpha = 1f - t * t;
                root.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(alpha, 0f, 1f));
                headFlare.Scale = Vector2.One * Mathf.Lerp(1.15f, 0.1f, t);
                headHalo.Scale = Vector2.One * Mathf.Lerp(1.10f, 0.1f, t);
            }), 0f, 1f, fadeDuration);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));
        }

        private static void SpawnChaosElementOnTargets(
            Node container,
            IReadOnlyList<Vector2> targetPositions,
            int element,
            Color mainColor,
            Color accentColor,
            Color whiteColor,
            bool compact)
        {
            foreach (var pos in targetPositions)
            {
                if (element == 0)
                {
                    var dripCount = compact ? 2 : 3;
                    for (var d = 0; d < dripCount; d++)
                    {
                        PixelVfxPrimitives.SpawnDripStreak(
                            container,
                            pos + new Vector2((float)GD.RandRange(-36.0, 36.0), (float)GD.RandRange(-24.0, 10.0)),
                            (float)GD.RandRange(65.0, 118.0),
                            9.5f,
                            mainColor,
                            0.42f);
                    }

                    var bubbleCount = compact ? 3 : 5;
                    for (var b = 0; b < bubbleCount; b++)
                    {
                        var start = pos + new Vector2((float)GD.RandRange(-40.0, 40.0), (float)GD.RandRange(-6.0, 28.0));
                        var bubble = PixelVfxPrimitives.CreateAdditiveSprite(
                            PixelVfxPrimitives.RingTexture, mainColor, Vector2.One * (float)GD.RandRange(0.28, 0.52));
                        bubble.GlobalPosition = start;
                        bubble.ZIndex = 35;
                        container.AddChildSafely(bubble);
                        var bt = bubble.CreateTween();
                        bt.SetParallel();
                        bt.TweenProperty(bubble, "global_position",
                            start + new Vector2((float)GD.RandRange(-22.0, 22.0), (float)GD.RandRange(-95.0, -45.0)), 0.44f);
                        bt.TweenProperty(bubble, "modulate:a", 0f, 0.44f);
                        bt.Chain().TweenCallback(Callable.From(() =>
                        {
                            if (GodotObject.IsInstanceValid(bubble))
                                bubble.QueueFreeSafely();
                        }));
                    }
                }
                else if (element == 1)
                {
                    PixelVfxPrimitives.SpawnFlameTongues(
                        container, pos, compact ? 3 : 5, compact ? 0.85f : 1.05f,
                        new Color(0.95f, 0.22f, 0.08f, 0.90f), mainColor, accentColor, 0.40f);
                    for (var s = 0; s < (compact ? 4 : 7); s++)
                    {
                        var vel = new Vector2((float)GD.RandRange(-90.0, 90.0), (float)GD.RandRange(-220.0, -90.0));
                        PixelVfxPrimitives.SpawnPixelSpark(
                            container, pos + new Vector2((float)GD.RandRange(-26.0, 26.0), 12f),
                            vel, s % 2 == 0 ? mainColor : accentColor, 1.5f, 0.40f, -60f, false, true);
                    }
                }
                else
                {
                    PixelVfxPrimitives.SpawnSlashMark(container, pos, 0.72f, compact ? 130f : 165f, 20f, mainColor, whiteColor, 0.26f);
                    PixelVfxPrimitives.SpawnSlashMark(container, pos, -0.72f, compact ? 130f : 165f, 20f, accentColor, whiteColor, 0.26f);
                    PixelVfxPrimitives.SpawnElectricArc(
                        container,
                        pos + new Vector2((float)GD.RandRange(-24.0, 24.0), -85f),
                        pos + new Vector2((float)GD.RandRange(-24.0, 24.0), 42f),
                        8.5f, mainColor, whiteColor, 0.28f, 7, 18f);
                    for (var m = 0; m < (compact ? 2 : 3); m++)
                    {
                        PixelVfxPrimitives.SpawnCloudPuff(
                            container,
                            pos + new Vector2((float)GD.RandRange(-28.0, 28.0), -18f),
                            new Vector2((float)GD.RandRange(-35.0, 35.0), 45f),
                            new Color(0.14f, 0.02f, 0.22f, 0.74f),
                            0.55f, 1.35f, 0.42f, additive: false, zIndex: 33);
                    }
                }
            }
        }

        private static Vector2[] BuildLightningPoints(Vector2 from, Vector2 to, int segments, float jitter)
        {
            var dir = (to - from).Normalized();
            if (dir == Vector2.Zero)
                dir = Vector2.Right;
            var perp = new Vector2(-dir.Y, dir.X);

            var pts = new Vector2[segments + 1];
            pts[0] = from;
            pts[segments] = to;
            for (var i = 1; i < segments; i++)
            {
                var frac = (float)i / segments;
                var amp = jitter * Mathf.Sin(frac * Mathf.Pi);
                pts[i] = from.Lerp(to, frac) + perp * (float)GD.RandRange(-amp, amp);
            }

            return pts;
        }
    }
}
