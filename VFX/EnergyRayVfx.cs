using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static class EnergyRayVfx
    {
        private const string BeamSfx = "event:/sfx/characters/defect/defect_hyperbeam";
        private const float IgnitionDuration = 0.14f;
        private const float BeamDuration = 0.34f;
        private const int CoreSubdivisions = 12;

        private static readonly Color CoreWhite = new(0.95f, 1.0f, 1.0f, 1.0f);
        private static readonly Color PlasmaCyan = new(0.32f, 0.96f, 1.0f, 0.96f);
        private static readonly Color DeepCyan = new(0.10f, 0.56f, 1.0f, 0.64f);

        public static async Task PlayAsync(
            Creature caster,
            Creature primaryTarget,
            IReadOnlyList<Creature> allTargets)
        {
            var room = NCombatRoom.Instance;
            if (room?.CombatVfxContainer == null)
                return;

            var casterNode = caster.GetCreatureNode();
            var targetNode = primaryTarget.GetCreatureNode();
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

            var emitter = new Node2D { GlobalPosition = start, ZIndex = 34 };
            container.AddChildSafely(emitter);

            var wingLine = CreatePlasmaLine(13f, PlasmaCyan, PlasmaCyan);
            var wingCore = CreatePlasmaLine(6f, CoreWhite, CoreWhite);
            var emitterHalo = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                PlasmaCyan,
                Vector2.One * 0.85f);
            emitter.AddChild(emitterHalo);
            emitter.AddChild(wingLine);
            emitter.AddChild(wingCore);

            var ignite = emitter.CreateTween();
            ignite.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(emitter))
                    return;

                var wingSpan = Mathf.Lerp(12f, 58f, t);
                var p1 = -perp * wingSpan;
                var p2 = perp * wingSpan;
                wingLine.Points = [p1, p2];
                wingCore.Points = [p1 * 0.7f, p2 * 0.7f];
                emitterHalo.Scale = Vector2.One * Mathf.Lerp(0.85f, 2.2f, t);
            }), 0f, 1f, IgnitionDuration);

            await Cmd.Wait(IgnitionDuration);

            if (GodotObject.IsInstanceValid(emitter))
                emitter.QueueFreeSafely();

            if (!GodotObject.IsInstanceValid(container))
                return;

            var liveStart = GodotObject.IsInstanceValid(casterNode)
                ? MagicWandVfxOrigin.Resolve(casterNode)
                : start;
            var liveEnd = GodotObject.IsInstanceValid(targetNode)
                ? targetNode.VfxSpawnPosition
                : end;

            FirePlasmaBeam(container, liveStart, liveEnd, allTargets);
            await Cmd.Wait(0.14f);
        }

        private static void FirePlasmaBeam(
            Node container,
            Vector2 start,
            Vector2 end,
            IReadOnlyList<Creature> allTargets)
        {
            var dir = (end - start).Normalized();
            if (dir == Vector2.Zero)
                dir = Vector2.Right;
            var perp = new Vector2(-dir.Y, dir.X);

            NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);

            var root = new Node2D { ZIndex = 34 };
            container.AddChildSafely(root);

            var outer = CreatePlasmaLine(62f, DeepCyan, DeepCyan);
            var mid = CreatePlasmaLine(32f, PlasmaCyan, PlasmaCyan);
            var core = CreatePlasmaLine(13f, CoreWhite, CoreWhite);
            var arc = CreatePlasmaLine(5.5f, CoreWhite, PlasmaCyan);
            var nozzleWings = CreatePlasmaLine(10f, PlasmaCyan, PlasmaCyan);

            outer.Points = [start, end];
            mid.Points = [start, end];
            nozzleWings.Points = [start - perp * 54f, start + perp * 54f];

            root.AddChild(outer);
            root.AddChild(mid);
            root.AddChild(core);
            root.AddChild(arc);
            root.AddChild(nozzleWings);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, CoreWhite, PlasmaCyan, 1.3f, 0.24f);

            foreach (var hitTarget in allTargets)
            {
                var hitNode = hitTarget.GetCreatureNode();
                if (hitNode == null)
                    continue;

                var hitPos = hitNode.VfxSpawnPosition;
                PixelVfxPrimitives.SpawnSlashMark(container, hitPos, dir.Angle(), 195f, 28f, PlasmaCyan, CoreWhite, 0.24f);
                for (var v = 0; v < 5; v++)
                {
                    var vAngle = (-dir).Angle() + (float)GD.RandRange(-1.1, 1.1);
                    var vDrift = new Vector2(Mathf.Cos(vAngle), Mathf.Sin(vAngle)) * (float)GD.RandRange(55.0, 125.0);
                    PixelVfxPrimitives.SpawnCloudPuff(
                        container,
                        hitPos,
                        vDrift,
                        v % 2 == 0 ? PlasmaCyan : DeepCyan,
                        0.45f,
                        1.35f,
                        0.32f,
                        additive: true);
                }
                for (var c = 0; c < 3; c++)
                {
                    var a1 = Mathf.Tau * c / 3f + (float)GD.RandRange(-0.3, 0.3);
                    var a2 = a1 + (float)GD.RandRange(1.6, 2.6);
                    PixelVfxPrimitives.SpawnElectricArc(
                        container,
                        hitPos + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 58f,
                        hitPos + new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * 68f,
                        7f,
                        PlasmaCyan,
                        CoreWhite,
                        0.28f,
                        6,
                        20f);
                }

                var backAngle = (-dir).Angle();
                for (var i = 0; i < 12; i++)
                {
                    var angle = backAngle + (float)GD.RandRange(-1.35, 1.35);
                    var speed = (float)GD.RandRange(160.0, 420.0);
                    var vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        hitPos,
                        vel,
                        i % 2 == 0 ? CoreWhite : PlasmaCyan,
                        (float)GD.RandRange(1.2, 2.2),
                        (float)GD.RandRange(0.20, 0.38),
                        gravity: 240f,
                        cross: i % 4 == 0,
                        flicker: true);
                }
            }

            var sparkTick = 0;
            var tween = root.CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var env = t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f;
                var buzz = 0.86f + 0.22f * Mathf.Sin(t * 85f);

                outer.Width = 62f * env * buzz;
                mid.Width = 32f * env * buzz;
                core.Width = 13f * env;
                arc.Width = 5.5f * env;
                nozzleWings.Width = 10f * env;

                var corePts = new Vector2[CoreSubdivisions + 1];
                var arcPts = new Vector2[CoreSubdivisions + 1];
                for (var i = 0; i <= CoreSubdivisions; i++)
                {
                    var frac = (float)i / CoreSubdivisions;
                    var basePt = start.Lerp(end, frac);
                    var taper = Mathf.Sin(frac * Mathf.Pi);
                    var jitter = (float)GD.RandRange(-8.0, 8.0) * taper * env;
                    var arcOffset = (float)GD.RandRange(-28.0, 28.0) * taper * env;
                    corePts[i] = basePt + perp * jitter;
                    arcPts[i] = basePt + perp * arcOffset;
                }

                core.Points = corePts;
                arc.Points = arcPts;
                root.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(env * 1.15f, 0f, 1f));

                sparkTick++;
                if (sparkTick % 2 == 0 && t < 0.8f && GodotObject.IsInstanceValid(container))
                {
                    var frac = (float)GD.RandRange(0.08, 0.95);
                    var pt = start.Lerp(end, frac) + perp * (float)GD.RandRange(-10.0, 10.0);
                    var vel = perp * (float)GD.RandRange(-160.0, 160.0)
                              + dir * (float)GD.RandRange(-60.0, 140.0);
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        pt,
                        vel,
                        sparkTick % 4 == 0 ? CoreWhite : PlasmaCyan,
                        (float)GD.RandRange(1.0, 1.8),
                        (float)GD.RandRange(0.14, 0.26),
                        gravity: 120f,
                        flicker: true);
                }
            }), 0f, 1f, BeamDuration);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));
        }

        private static Line2D CreatePlasmaLine(float width, Color startColor, Color endColor)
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
