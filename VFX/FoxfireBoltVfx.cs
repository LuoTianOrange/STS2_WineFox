using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static class FoxfireBoltVfx
    {
        private const float TravelDuration = 0.20f;
        private const float TrailFadeDuration = 0.14f;
        private const int TrailSegments = 10;
        private const int ImpactSparkCount = 12;

        private static readonly Color CoreWhite = new(0.96f, 0.99f, 1.0f, 1.0f);
        private static readonly Color IceBlue = new(0.45f, 0.86f, 1.0f, 0.95f);
        private static readonly Color ElectricBlue = new(0.18f, 0.54f, 1.0f, 0.72f);

        public static void Play(Creature caster, Creature target)
        {
            var room = NCombatRoom.Instance;
            if (room?.CombatVfxContainer == null)
                return;

            var casterNode = caster.GetCreatureNode();
            var targetNode = target.GetCreatureNode();
            if (casterNode == null || targetNode == null)
                return;

            var container = room.CombatVfxContainer;
            var start = MagicWandVfxOrigin.Resolve(casterNode);
            var end = targetNode.VfxSpawnPosition;
            var direction = (end - start).Normalized();
            if (direction == Vector2.Zero)
                direction = Vector2.Right;

            var angle = direction.Angle();

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, CoreWhite, IceBlue, 0.85f, 0.14f);
            for (var i = 0; i < 5; i++)
            {
                var spread = angle + (float)GD.RandRange(-0.85, 0.85);
                var speed = (float)GD.RandRange(90.0, 210.0);
                var vel = new Vector2(Mathf.Cos(spread), Mathf.Sin(spread)) * speed;
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    start,
                    vel,
                    i % 2 == 0 ? CoreWhite : IceBlue,
                    (float)GD.RandRange(1.2, 1.9),
                    (float)GD.RandRange(0.14, 0.24),
                    gravity: 160f,
                    cross: i == 0);
            }

            var outerTrail = CreateTrailLine(34f, ElectricBlue, IceBlue);
            var innerTrail = CreateTrailLine(14f, IceBlue, CoreWhite);
            container.AddChildSafely(outerTrail);
            container.AddChildSafely(innerTrail);

            var bolt = new Node2D
            {
                GlobalPosition = start,
                Rotation = angle,
                Scale = Vector2.One * 1.85f,
                ZIndex = 34,
            };

            var outerHalo = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                ElectricBlue,
                new Vector2(1.45f, 0.95f));
            var midOrb = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                IceBlue,
                new Vector2(0.85f, 0.56f));
            var hotCore = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                CoreWhite,
                new Vector2(0.46f, 0.30f));
            var crossShimmer = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.PixelCrossTexture,
                CoreWhite,
                Vector2.One * 2.4f,
                nearest: true);

            bolt.AddChild(outerHalo);
            bolt.AddChild(midOrb);
            bolt.AddChild(hotCore);
            bolt.AddChild(crossShimmer);
            container.AddChildSafely(bolt);

            var points = new List<Vector2>(TrailSegments);
            var sparkEmitCounter = 0;

            var tween = bolt.CreateTween();
            tween.TweenMethod(Callable.From<float>(progress =>
            {
                if (!GodotObject.IsInstanceValid(bolt))
                    return;

                var eased = 1f - Mathf.Pow(1f - progress, 1.6f);
                var pos = start.Lerp(end, eased);
                var perp = new Vector2(-direction.Y, direction.X);
                var wobble = Mathf.Sin(progress * Mathf.Pi * 3f) * 3.5f * (1f - progress);
                pos += perp * wobble;

                bolt.GlobalPosition = pos;
                crossShimmer.Rotation = progress * 6.5f;
                var pulse = 1f + 0.14f * Mathf.Sin(progress * 28f);
                midOrb.Scale = new Vector2(0.85f, 0.56f) * pulse;

                points.Add(pos);
                if (points.Count > TrailSegments)
                    points.RemoveAt(0);

                var array = points.ToArray();
                if (GodotObject.IsInstanceValid(outerTrail))
                    outerTrail.Points = array;
                if (GodotObject.IsInstanceValid(innerTrail))
                    innerTrail.Points = array;

                sparkEmitCounter++;
                if (sparkEmitCounter % 2 == 0 && GodotObject.IsInstanceValid(container))
                {
                    var drift = -direction * (float)GD.RandRange(30.0, 95.0)
                                + perp * (float)GD.RandRange(-75.0, 75.0);
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        pos + perp * (float)GD.RandRange(-6.0, 6.0),
                        drift,
                        sparkEmitCounter % 4 == 0 ? CoreWhite : IceBlue,
                        (float)GD.RandRange(1.1, 1.8),
                        (float)GD.RandRange(0.14, 0.26),
                        gravity: 90f,
                        cross: sparkEmitCounter % 6 == 0,
                        flicker: true);
                }
            }), 0f, 1f, TravelDuration);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(bolt))
                    bolt.QueueFreeSafely();

                FadeOutTrail(outerTrail);
                FadeOutTrail(innerTrail);

                if (GodotObject.IsInstanceValid(container))
                    SpawnImpact(container, end, direction);
            }));
        }

        private static Line2D CreateTrailLine(float width, Color tailColor, Color headColor)
        {
            var gradient = new Gradient();
            gradient.SetColor(0, new Color(tailColor.R, tailColor.G, tailColor.B, 0f));
            gradient.SetColor(1, headColor);

            var widthCurve = new Curve();
            widthCurve.AddPoint(new Vector2(0f, 0.08f));
            widthCurve.AddPoint(new Vector2(0.7f, 0.65f));
            widthCurve.AddPoint(new Vector2(1f, 1f));

            return new Line2D
            {
                Width = width,
                WidthCurve = widthCurve,
                Gradient = gradient,
                JointMode = Line2D.LineJointMode.Round,
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                Material = PixelVfxPrimitives.AdditiveMaterial,
                ZIndex = 33,
            };
        }

        private static void FadeOutTrail(Line2D trail)
        {
            if (!GodotObject.IsInstanceValid(trail))
                return;

            var fade = trail.CreateTween();
            fade.SetParallel();
            fade.TweenProperty(trail, "modulate:a", 0f, TrailFadeDuration);
            fade.TweenProperty(trail, "width", 1f, TrailFadeDuration);
            fade.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(trail))
                    trail.QueueFreeSafely();
            }));
        }

        private static void SpawnImpact(Node container, Vector2 position, Vector2 travelDir)
        {
            var hitAngle = travelDir.Angle();
            PixelVfxPrimitives.SpawnMuzzleFlash(container, position, CoreWhite, IceBlue, 0.92f, 0.18f);
            PixelVfxPrimitives.SpawnSlashMark(container, position, hitAngle, 128f, 20f, ElectricBlue, CoreWhite, 0.18f);

            for (var p = 0; p < 5; p++)
            {
                var ang = Mathf.Tau * p / 5f + (float)GD.RandRange(-0.3, 0.3);
                var drift = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(38.0, 82.0);
                PixelVfxPrimitives.SpawnCloudPuff(
                    container,
                    position,
                    drift,
                    p % 2 == 0 ? IceBlue : ElectricBlue,
                    0.35f,
                    0.95f,
                    0.26f,
                    additive: true);
            }

            for (var a = 0; a < 2; a++)
            {
                var arcDir = new Vector2(
                    (float)GD.RandRange(-1.0, 1.0),
                    (float)GD.RandRange(-1.0, 1.0)).Normalized();
                if (arcDir == Vector2.Zero)
                    arcDir = Vector2.Right;
                PixelVfxPrimitives.SpawnElectricArc(
                    container,
                    position - arcDir * 24f,
                    position + arcDir * (float)GD.RandRange(48.0, 78.0),
                    5.5f,
                    IceBlue,
                    CoreWhite,
                    0.18f,
                    5,
                    14f);
            }

            var backAngle = (-travelDir).Angle();
            for (var i = 0; i < ImpactSparkCount; i++)
            {
                var angle = i < ImpactSparkCount / 2
                    ? backAngle + (float)GD.RandRange(-1.15, 1.15)
                    : Mathf.Tau * i / ImpactSparkCount + (float)GD.RandRange(-0.25, 0.25);
                var speed = (float)GD.RandRange(140.0, 360.0);
                var vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                var color = (i % 3) switch
                {
                    0 => CoreWhite,
                    1 => IceBlue,
                    _ => ElectricBlue,
                };

                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    position,
                    vel,
                    color,
                    (float)GD.RandRange(1.2, 2.2),
                    (float)GD.RandRange(0.18, 0.36),
                    gravity: 340f,
                    cross: i % 4 == 0,
                    flicker: true);
            }
        }
    }
}
