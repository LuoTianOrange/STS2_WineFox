using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static class ArcaneBombVfx
    {
        private const float TossDuration = 0.34f;
        private const float BurstDuration = 0.36f;
        private const int GlitterSparkCount = 16;
        private const int SecondaryPopCount = 5;

        private static readonly Color CoreWhite = new(1.0f, 0.94f, 1.0f, 1.0f);
        private static readonly Color MagentaBright = new(1.0f, 0.42f, 0.95f, 0.95f);
        private static readonly Color ArcaneViolet = new(0.66f, 0.25f, 1.0f, 0.85f);
        private static readonly Color FuseGold = new(1.0f, 0.82f, 0.32f, 1.0f);
        private static readonly Color FuseOrange = new(1.0f, 0.48f, 0.16f, 0.95f);
        private static readonly Color SmokeViolet = new(0.32f, 0.16f, 0.48f, 0.55f);
        private static Texture2D? _bombTexture;

        public static void Play(Creature caster, IReadOnlyList<Creature> targets)
        {
            var room = NCombatRoom.Instance;
            if (room?.CombatVfxContainer == null || targets.Count == 0)
                return;

            var casterNode = caster.GetCreatureNode();
            if (casterNode == null)
                return;

            if (_bombTexture == null || !GodotObject.IsInstanceValid(_bombTexture))
                _bombTexture = ResourceLoader.Load<Texture2D>(Const.Paths.SpellIconArcaneBomb);
            var texture = _bombTexture;
            if (texture == null)
                return;

            var container = room.CombatVfxContainer;
            var start = MagicWandVfxOrigin.Resolve(casterNode);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, start, CoreWhite, MagentaBright, 0.9f, 0.16f);

            var index = 0;
            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null)
                    continue;

                var end = targetNode.VfxSpawnPosition;
                var shake = index == 0;
                ThrowBomb(container, texture, start, end, index * 0.04f, shake);
                index++;
            }
        }

        private static void ThrowBomb(
            Node container,
            Texture2D texture,
            Vector2 start,
            Vector2 end,
            float delay,
            bool triggerShake)
        {
            var bomb = new Node2D
            {
                GlobalPosition = start,
                Visible = delay <= 0f,
                ZIndex = 2,
            };

            var aura = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                ArcaneViolet,
                Vector2.One * 1.15f);
            var body = new Sprite2D
            {
                Texture = texture,
                Scale = Vector2.One * 1.25f,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            };
            var fuseGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                FuseGold,
                Vector2.One * 0.48f);
            fuseGlow.Position = new Vector2(0f, -34f);

            bomb.AddChild(aura);
            bomb.AddChild(body);
            bomb.AddChild(fuseGlow);
            container.AddChildSafely(bomb);

            var control = new Vector2(
                (start.X + end.X) * 0.5f,
                Mathf.Min(start.Y, end.Y) - 145f);
            var spinDir = end.X >= start.X ? 1f : -1f;
            var sparkCounter = 0;

            var tween = bomb.CreateTween();
            if (delay > 0f)
            {
                tween.TweenInterval(delay);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(bomb))
                        bomb.Visible = true;
                }));
            }

            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(bomb))
                    return;

                var omt = 1f - t;
                var pos = omt * omt * start + 2f * omt * t * control + t * t * end;
                bomb.GlobalPosition = pos;
                bomb.Rotation = spinDir * t * 5.4f;

                var fuseScale = 0.36f + 0.16f * Mathf.Sin(t * 48f);
                fuseGlow.Scale = Vector2.One * fuseScale;

                if (t > 0.72f)
                {
                    var flash = 0.5f + 0.5f * Mathf.Sin(t * 60f);
                    body.Modulate = Colors.White.Lerp(MagentaBright, flash);
                    aura.Scale = Vector2.One * (1.15f + 0.65f * flash);
                }

                sparkCounter++;
                if (sparkCounter % 2 == 0 && GodotObject.IsInstanceValid(container))
                {
                    var fuseWorldPos = bomb.GlobalPosition + fuseGlow.Position.Rotated(bomb.Rotation);
                    var sparkAngle = (float)GD.RandRange(-Mathf.Pi, 0.0);
                    var sparkSpeed = (float)GD.RandRange(65.0, 165.0);
                    var vel = new Vector2(Mathf.Cos(sparkAngle), Mathf.Sin(sparkAngle)) * sparkSpeed;
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        fuseWorldPos,
                        vel,
                        sparkCounter % 4 == 0 ? FuseGold : FuseOrange,
                        (float)GD.RandRange(1.0, 1.6),
                        (float)GD.RandRange(0.14, 0.24),
                        gravity: 420f,
                        flicker: true);
                }
            }), 0f, 1f, TossDuration);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(bomb))
                    bomb.QueueFreeSafely();

                if (GodotObject.IsInstanceValid(container))
                    SpawnGlitterExplosion(container, end, triggerShake);
            }));
        }

        private static void SpawnGlitterExplosion(Node container, Vector2 position, bool triggerShake)
        {
            if (triggerShake)
                NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);

            PixelVfxPrimitives.SpawnMuzzleFlash(container, position, CoreWhite, MagentaBright, 1.45f, 0.22f);
            PixelVfxPrimitives.SpawnFlameTongues(container, position, 5, 1.05f, ArcaneViolet, MagentaBright, CoreWhite, 0.36f);

            for (var p = 0; p < 9; p++)
            {
                var angle = Mathf.Tau * p / 9f + (float)GD.RandRange(-0.25, 0.25);
                var offset = p == 0
                    ? Vector2.Zero
                    : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (float)GD.RandRange(22.0, 56.0);
                var drift = offset * 0.95f + new Vector2(0f, (float)GD.RandRange(-45.0, -14.0));
                var isSmoke = p % 3 == 2;
                PixelVfxPrimitives.SpawnCloudPuff(
                    container,
                    position + offset * 0.5f,
                    drift,
                    isSmoke ? SmokeViolet : p % 2 == 0 ? MagentaBright : ArcaneViolet,
                    0.55f,
                    (float)GD.RandRange(1.55, 2.25),
                    isSmoke ? 0.44f : 0.32f,
                    additive: !isSmoke,
                    delay: p * 0.015f,
                    zIndex: isSmoke ? 1 : 3);
            }

            for (var i = 0; i < 6; i++)
            {
                var smoke = new Sprite2D
                {
                    Texture = PixelVfxPrimitives.GlowTexture,
                    Modulate = SmokeViolet,
                    Scale = Vector2.One * (float)GD.RandRange(1.1, 1.8),
                    GlobalPosition = position + new Vector2(
                        (float)GD.RandRange(-36.0, 36.0),
                        (float)GD.RandRange(-28.0, 28.0)),
                    ZIndex = 0,
                };
                container.AddChildSafely(smoke);

                var drift = new Vector2((float)GD.RandRange(-65.0, 65.0), (float)GD.RandRange(-115.0, -40.0));
                var smokeDur = (float)GD.RandRange(0.38, 0.58);
                var st = smoke.CreateTween();
                st.SetParallel();
                st.TweenProperty(smoke, "global_position", smoke.GlobalPosition + drift, smokeDur)
                    .SetTrans(Tween.TransitionType.Quad)
                    .SetEase(Tween.EaseType.Out);
                st.TweenProperty(smoke, "scale", smoke.Scale * 1.6f, smokeDur);
                st.TweenProperty(smoke, "modulate:a", 0f, smokeDur);
                st.Chain().TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(smoke))
                        smoke.QueueFreeSafely();
                }));
            }

            for (var i = 0; i < GlitterSparkCount; i++)
            {
                var angle = (float)GD.RandRange(-Mathf.Pi * 0.92, -Mathf.Pi * 0.08);
                if (i % 4 == 0)
                    angle = (float)GD.RandRange(0.0, Mathf.Tau);

                var speed = (float)GD.RandRange(150.0, 390.0);
                var vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                var color = (i % 4) switch
                {
                    0 => CoreWhite,
                    1 => MagentaBright,
                    2 => ArcaneViolet,
                    _ => FuseGold,
                };

                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    position,
                    vel,
                    color,
                    (float)GD.RandRange(1.4, 2.3),
                    (float)GD.RandRange(0.32, 0.58),
                    gravity: 540f,
                    cross: i % 3 == 0,
                    flicker: true);
            }

            for (var i = 0; i < SecondaryPopCount; i++)
            {
                var angle = Mathf.Lerp(-Mathf.Pi * 0.85f, -Mathf.Pi * 0.15f, (i + 0.5f) / SecondaryPopCount)
                            + (float)GD.RandRange(-0.18, 0.18);
                var speed = (float)GD.RandRange(175.0, 295.0);
                var vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                var popDelay = (float)GD.RandRange(0.20, 0.38);
                SpawnSecondaryGlitterPop(container, position, vel, popDelay);
            }
        }

        private static void SpawnSecondaryGlitterPop(
            Node container,
            Vector2 start,
            Vector2 velocity,
            float popDelay)
        {
            var bomblet = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.PixelCrossTexture,
                MagentaBright,
                Vector2.One * 3.8f,
                nearest: true);
            bomblet.GlobalPosition = start;
            bomblet.ZIndex = 3;
            container.AddChildSafely(bomblet);

            var finalPos = start;
            var tween = bomblet.CreateTween();
            tween.TweenMethod(Callable.From<float>(progress =>
            {
                if (!GodotObject.IsInstanceValid(bomblet))
                    return;

                var t = progress * popDelay;
                finalPos = start + velocity * t + new Vector2(0f, 0.5f * 580f * t * t);
                bomblet.GlobalPosition = finalPos;
                bomblet.Rotation = progress * 10f;
                var pulse = 2.8f + 1.4f * Mathf.Sin(progress * 32f);
                bomblet.Scale = Vector2.One * pulse;
            }), 0f, 1f, popDelay);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(bomblet))
                    bomblet.QueueFreeSafely();

                if (!GodotObject.IsInstanceValid(container))
                    return;

                PixelVfxPrimitives.SpawnMuzzleFlash(container, finalPos, CoreWhite, MagentaBright, 0.55f, 0.12f);
                PixelVfxPrimitives.SpawnShockwaveRing(container, finalPos, ArcaneViolet, 0.12f, 0.65f, 0.16f);

                for (var j = 0; j < 4; j++)
                {
                    var a = Mathf.Tau * j / 4f + (float)GD.RandRange(-0.35, 0.35);
                    var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (float)GD.RandRange(80.0, 170.0);
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        finalPos,
                        v,
                        j % 2 == 0 ? FuseGold : MagentaBright,
                        1.3f,
                        0.22f,
                        gravity: 360f,
                        flicker: true);
                }
            }));
        }
    }
}
