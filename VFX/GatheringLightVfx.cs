using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static class GatheringLightVfx
    {
        private const string BeamSfx = "event:/sfx/characters/defect/defect_hyperbeam";
        private const float ConvergeDuration = 0.09f;
        private const float BeamDuration = 0.25f;

        private static readonly Color CoreWhite = new(0.95f, 1.0f, 0.88f, 1.0f);
        private static readonly Color LimeBright = new(0.46f, 1.0f, 0.34f, 0.96f);
        private static readonly Color EmeraldGlow = new(0.10f, 0.86f, 0.36f, 0.62f);

        public static void Play(Creature owner, Creature target)
        {
            var room = NCombatRoom.Instance;
            if (room?.CombatVfxContainer == null)
                return;

            var casterNode = owner.GetCreatureNode();
            var targetNode = target.GetCreatureNode();
            if (casterNode == null || targetNode == null)
                return;

            var container = room.CombatVfxContainer;
            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var end = targetNode.VfxSpawnPosition;
            var dir = (end - start).Normalized();
            if (dir == Vector2.Zero)
                dir = Vector2.Right;
            var perp = new Vector2(-dir.Y, dir.X);

            VFXUtil.PlaySFXSimple(BeamSfx);

            var chargeRoot = new Node2D { GlobalPosition = start, ZIndex = 34 };
            container.AddChildSafely(chargeRoot);

            var chargeHalo = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                EmeraldGlow,
                Vector2.One * 1.35f);
            var chargeCore = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.FlareTexture,
                CoreWhite,
                Vector2.One * 0.25f);
            chargeRoot.AddChild(chargeHalo);
            chargeRoot.AddChild(chargeCore);

            var sideRayTop = CreateBeamLine(4.5f, LimeBright, CoreWhite);
            var sideRayBot = CreateBeamLine(4.5f, LimeBright, CoreWhite);
            chargeRoot.AddChild(sideRayTop);
            chargeRoot.AddChild(sideRayBot);

            for (var i = 0; i < 6; i++)
            {
                var a = Mathf.Tau * i / 6f + (float)GD.RandRange(-0.2, 0.2);
                var offset = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(42.0, 68.0);
                var spark = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.PixelSquareTexture,
                    i % 2 == 0 ? CoreWhite : LimeBright,
                    Vector2.One * 1.5f,
                    nearest: true);
                spark.Position = offset;
                chargeRoot.AddChild(spark);

                var st = spark.CreateTween();
                st.SetParallel();
                st.TweenProperty(spark, "position", Vector2.Zero, ConvergeDuration)
                    .SetTrans(Tween.TransitionType.Cubic)
                    .SetEase(Tween.EaseType.In);
                st.TweenProperty(spark, "scale", Vector2.One * 0.4f, ConvergeDuration);
            }

            var convergeTween = chargeRoot.CreateTween();
            convergeTween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(chargeRoot))
                    return;

                var spread = Mathf.Lerp(56f, 4f, t * t);
                var back = -dir * Mathf.Lerp(44f, 10f, t);
                sideRayTop.Points = [back + perp * spread, Vector2.Zero];
                sideRayBot.Points = [back - perp * spread, Vector2.Zero];
                chargeHalo.Scale = Vector2.One * Mathf.Lerp(1.35f, 0.45f, t);
                chargeCore.Scale = Vector2.One * Mathf.Lerp(0.25f, 1.15f, t);
            }), 0f, 1f, ConvergeDuration);

            convergeTween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(chargeRoot))
                    chargeRoot.QueueFreeSafely();

                if (!GodotObject.IsInstanceValid(container))
                    return;

                var liveStart = GodotObject.IsInstanceValid(casterNode)
                    ? MagicWandVfxOrigin.Resolve(casterNode)
                    : start;
                var liveEnd = GodotObject.IsInstanceValid(targetNode)
                    ? targetNode.VfxSpawnPosition
                    : end;
                FireConcentratedBeam(container, liveStart, liveEnd);
            }));
        }

        private static void FireConcentratedBeam(Node container, Vector2 start, Vector2 end)
        {
            var dir = (end - start).Normalized();
            if (dir == Vector2.Zero)
                dir = Vector2.Right;
            var perp = new Vector2(-dir.Y, dir.X);

            NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);

            var root = new Node2D { ZIndex = 34 };
            container.AddChildSafely(root);

            var outer = CreateBeamLine(52f, EmeraldGlow, EmeraldGlow);
            var mid = CreateBeamLine(24f, LimeBright, LimeBright);
            var core = CreateBeamLine(10f, CoreWhite, CoreWhite);
            var upperGuide = CreateBeamLine(8f, EmeraldGlow, CoreWhite);
            var lowerGuide = CreateBeamLine(8f, EmeraldGlow, CoreWhite);

            outer.Points = [start, end];
            mid.Points = [start, end];
            core.Points = [start, end];
            upperGuide.Points = [start + dir * 28f + perp * 44f, start + dir * 185f];
            lowerGuide.Points = [start + dir * 28f - perp * 44f, start + dir * 185f];

            root.AddChild(outer);
            root.AddChild(mid);
            root.AddChild(core);
            root.AddChild(upperGuide);
            root.AddChild(lowerGuide);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, CoreWhite, LimeBright, 1.1f, 0.18f);
            PixelVfxPrimitives.SpawnSlashMark(container, end, dir.Angle() + 0.58f, 165f, 22f, EmeraldGlow, CoreWhite, 0.24f);
            PixelVfxPrimitives.SpawnSlashMark(container, end, dir.Angle() - 0.58f, 165f, 22f, LimeBright, CoreWhite, 0.24f);
            for (var p = 0; p < 5; p++)
            {
                var pa = Mathf.Tau * p / 5f + (float)GD.RandRange(-0.2, 0.2);
                var pvel = new Vector2(Mathf.Cos(pa), Mathf.Sin(pa)) * (float)GD.RandRange(130.0, 270.0);
                PixelVfxPrimitives.SpawnPolygonShard(
                    container,
                    end,
                    [new Vector2(18f, 0f), new Vector2(0f, -6f), new Vector2(-14f, 0f), new Vector2(0f, 6f)],
                    pvel,
                    p % 2 == 0 ? CoreWhite : LimeBright,
                    0.30f,
                    140f,
                    11f,
                    additive: true);
            }

            for (var i = 0; i < 8; i++)
            {
                var frac = (float)GD.RandRange(0.12, 0.96);
                var pt = start.Lerp(end, frac) + perp * (float)GD.RandRange(-8.0, 8.0);
                var vel = dir * (float)GD.RandRange(80.0, 220.0)
                          + perp * (float)GD.RandRange(-120.0, 120.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    pt,
                    vel,
                    i % 2 == 0 ? CoreWhite : LimeBright,
                    (float)GD.RandRange(1.0, 1.7),
                    (float)GD.RandRange(0.14, 0.28),
                    gravity: 110f,
                    cross: i % 3 == 0,
                    flicker: true);
            }

            var backAngle = (-dir).Angle();
            for (var i = 0; i < 12; i++)
            {
                var angle = backAngle + (float)GD.RandRange(-1.25, 1.25);
                var speed = (float)GD.RandRange(150.0, 380.0);
                var vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    end,
                    vel,
                    i % 3 == 0 ? CoreWhite : LimeBright,
                    (float)GD.RandRange(1.2, 2.1),
                    (float)GD.RandRange(0.18, 0.34),
                    gravity: 260f,
                    cross: i % 4 == 0,
                    flicker: true);
            }

            var beamTween = root.CreateTween();
            beamTween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var flicker = 0.85f + 0.25f * Mathf.Sin(t * 52f);
                var env = t < 0.25f ? 1f : 1f - (t - 0.25f) / 0.75f;
                var w = Mathf.Max(0.01f, env * flicker);

                outer.Width = 52f * w;
                mid.Width = 24f * w;
                core.Width = 10f * env;
                upperGuide.Width = 8f * Mathf.Max(0f, 1f - t * 1.6f);
                lowerGuide.Width = 8f * Mathf.Max(0f, 1f - t * 1.6f);

                root.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(env * 1.15f, 0f, 1f));
            }), 0f, 1f, BeamDuration);

            beamTween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));
        }

        private static Line2D CreateBeamLine(float width, Color startColor, Color endColor)
        {
            var gradient = new Gradient();
            gradient.SetColor(0, startColor);
            gradient.SetColor(1, endColor);

            return new Line2D
            {
                Width = width,
                Gradient = gradient,
                JointMode = Line2D.LineJointMode.Round,
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                Material = PixelVfxPrimitives.AdditiveMaterial,
            };
        }
    }
}
