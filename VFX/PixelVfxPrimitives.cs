using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace STS2_WineFox.VFX
{
    internal static class PixelVfxPrimitives
    {
        private static CanvasItemMaterial? _additiveMaterial;
        private static ImageTexture? _glowTexture;
        private static ImageTexture? _ringTexture;
        private static ImageTexture? _flareTexture;
        private static ImageTexture? _discTexture;
        private static ImageTexture? _pixelSquareTexture;
        private static ImageTexture? _pixelCrossTexture;
        private static ImageTexture? _cloudPuffTexture;
        private static ImageTexture? _flameTexture;
        private static ImageTexture? _nukeBombTexture;

        public static CanvasItemMaterial AdditiveMaterial
        {
            get
            {
                if (_additiveMaterial == null || !GodotObject.IsInstanceValid(_additiveMaterial))
                {
                    _additiveMaterial = new CanvasItemMaterial
                    {
                        BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
                    };
                }

                return _additiveMaterial;
            }
        }

        public static ImageTexture GlowTexture
        {
            get
            {
                if (_glowTexture == null || !GodotObject.IsInstanceValid(_glowTexture))
                    _glowTexture = BuildRadialGlowTexture(64, 2.1f);

                return _glowTexture;
            }
        }

        public static ImageTexture RingTexture
        {
            get
            {
                if (_ringTexture == null || !GodotObject.IsInstanceValid(_ringTexture))
                    _ringTexture = BuildRingTexture(96, 0.78f, 0.14f);

                return _ringTexture;
            }
        }

        public static ImageTexture FlareTexture
        {
            get
            {
                if (_flareTexture == null || !GodotObject.IsInstanceValid(_flareTexture))
                    _flareTexture = BuildStarFlareTexture(64);

                return _flareTexture;
            }
        }

        public static ImageTexture DiscTexture
        {
            get
            {
                if (_discTexture == null || !GodotObject.IsInstanceValid(_discTexture))
                    _discTexture = BuildSoftDiscTexture(64);

                return _discTexture;
            }
        }

        public static ImageTexture PixelSquareTexture
        {
            get
            {
                if (_pixelSquareTexture == null || !GodotObject.IsInstanceValid(_pixelSquareTexture))
                    _pixelSquareTexture = BuildPixelSquareTexture(4);

                return _pixelSquareTexture;
            }
        }

        public static ImageTexture PixelCrossTexture
        {
            get
            {
                if (_pixelCrossTexture == null || !GodotObject.IsInstanceValid(_pixelCrossTexture))
                    _pixelCrossTexture = BuildPixelCrossTexture();

                return _pixelCrossTexture;
            }
        }

        public static ImageTexture CloudPuffTexture
        {
            get
            {
                if (_cloudPuffTexture == null || !GodotObject.IsInstanceValid(_cloudPuffTexture))
                    _cloudPuffTexture = BuildCloudPuffTexture(64);

                return _cloudPuffTexture;
            }
        }

        public static ImageTexture FlameTexture
        {
            get
            {
                if (_flameTexture == null || !GodotObject.IsInstanceValid(_flameTexture))
                    _flameTexture = BuildTeardropFlameTexture(64, 96);

                return _flameTexture;
            }
        }

        public static ImageTexture NukeBombTexture
        {
            get
            {
                if (_nukeBombTexture == null || !GodotObject.IsInstanceValid(_nukeBombTexture))
                    _nukeBombTexture = BuildPixelNukeTexture();

                return _nukeBombTexture;
            }
        }

        public static float ResolveCreatureVisualScale(NCreature? creatureNode)
        {
            if (creatureNode == null || !GodotObject.IsInstanceValid(creatureNode))
                return 1f;

            var scale = Mathf.Abs(creatureNode.Scale.Y);
            if (creatureNode.Visuals != null && GodotObject.IsInstanceValid(creatureNode.Visuals))
                scale *= Mathf.Abs(creatureNode.Visuals.Scale.Y);

            return Mathf.Clamp(scale, 0.65f, 2.4f);
        }

        public static Sprite2D CreateAdditiveSprite(
            Texture2D texture,
            Color modulate,
            Vector2 scale,
            bool nearest = false)
        {
            return new Sprite2D
            {
                Texture = texture,
                Modulate = modulate,
                Scale = scale,
                Material = AdditiveMaterial,
                TextureFilter = nearest
                    ? CanvasItem.TextureFilterEnum.Nearest
                    : CanvasItem.TextureFilterEnum.Linear,
            };
        }

        public static Line2D CreateAdditiveLine(
            float width,
            Color startColor,
            Color endColor,
            bool tapered = false,
            int zIndex = 2)
        {
            var gradient = new Gradient();
            gradient.SetColor(0, startColor);
            gradient.SetColor(1, endColor);

            var line = new Line2D
            {
                Width = width,
                Gradient = gradient,
                JointMode = Line2D.LineJointMode.Round,
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                Material = AdditiveMaterial,
                ZIndex = zIndex,
            };

            if (tapered)
            {
                var curve = new Curve();
                curve.AddPoint(new Vector2(0f, 0.08f));
                curve.AddPoint(new Vector2(0.7f, 0.65f));
                curve.AddPoint(new Vector2(1f, 1f));
                line.WidthCurve = curve;
            }

            return line;
        }

        public static Vector2[] BuildPolygonRingPoints(float radiusX, float radiusY, int segments)
        {
            var pts = new Vector2[segments + 1];
            for (var i = 0; i <= segments; i++)
            {
                var angle = Mathf.Tau * i / segments;
                pts[i] = new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY);
            }

            return pts;
        }

        public static void FadeAndFreeLine(Line2D line, float duration)
        {
            if (!GodotObject.IsInstanceValid(line))
                return;

            var fade = line.CreateTween();
            fade.SetParallel();
            fade.TweenProperty(line, "modulate:a", 0f, duration);
            fade.TweenProperty(line, "width", 1f, duration);
            fade.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(line))
                    line.QueueFreeSafely();
            }));
        }

        public static void SpawnMuzzleFlash(
            Node parent,
            Vector2 globalPosition,
            Color coreColor,
            Color outerColor,
            float size = 1f,
            float duration = 0.16f)
        {
            var scaled = size * 1.75f;
            var root = new Node2D { GlobalPosition = globalPosition, ZIndex = 2 };
            parent.AddChildSafely(root);

            var halo = CreateAdditiveSprite(GlowTexture, outerColor, Vector2.One * (0.45f * scaled));
            var flare = CreateAdditiveSprite(FlareTexture, coreColor, Vector2.One * (0.55f * scaled));
            flare.Rotation = (float)GD.RandRange(0.0, Mathf.Pi * 0.5);

            root.AddChild(halo);
            root.AddChild(flare);

            var tween = root.CreateTween();
            tween.SetParallel();
            tween.TweenProperty(halo, "scale", Vector2.One * (1.25f * scaled), duration)
                .SetTrans(Tween.TransitionType.Quad)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(halo, "modulate:a", 0f, duration);
            tween.TweenProperty(flare, "scale", Vector2.One * (1.15f * scaled), duration * 0.85f)
                .SetTrans(Tween.TransitionType.Expo)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(flare, "modulate:a", 0f, duration * 0.85f);
            tween.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));
        }

        public static void SpawnShockwaveRing(
            Node parent,
            Vector2 globalPosition,
            Color color,
            float startScale,
            float endScale,
            float duration,
            float delay = 0f)
        {
            var ring = CreateAdditiveSprite(RingTexture, color, Vector2.One * (startScale * 1.75f));
            ring.GlobalPosition = globalPosition;
            ring.ZIndex = 1;
            parent.AddChildSafely(ring);

            var tween = ring.CreateTween();
            if (delay > 0f)
                tween.TweenInterval(delay);

            tween.SetParallel();
            tween.TweenProperty(ring, "scale", Vector2.One * (endScale * 1.85f), duration)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(ring, "modulate:a", 0f, duration)
                .SetTrans(Tween.TransitionType.Quad)
                .SetEase(Tween.EaseType.In);
            tween.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(ring))
                    ring.QueueFreeSafely();
            }));
        }

        public static void SpawnPixelSpark(
            Node parent,
            Vector2 globalPosition,
            Vector2 velocity,
            Color color,
            float scale,
            float duration,
            float gravity = 280f,
            bool cross = false,
            bool flicker = false)
        {
            var visualScale = scale * 1.85f;
            var scaledVelocity = velocity * 1.35f;
            var spark = CreateAdditiveSprite(
                cross ? PixelCrossTexture : PixelSquareTexture,
                color,
                Vector2.One * visualScale,
                nearest: true);
            spark.GlobalPosition = globalPosition;
            spark.ZIndex = 3;
            parent.AddChildSafely(spark);

            var startPos = globalPosition;
            var baseAlpha = color.A;
            var flickerPhase = (float)GD.RandRange(0.0, Mathf.Tau);

            var tween = spark.CreateTween();
            tween.TweenMethod(Callable.From<float>(progress =>
            {
                if (!GodotObject.IsInstanceValid(spark))
                    return;

                var t = progress * duration;
                var drag = 1f - 0.35f * progress;
                var pos = startPos + scaledVelocity * (t * drag) + new Vector2(0f, 0.5f * gravity * t * t);
                spark.GlobalPosition = pos;
                spark.Scale = Vector2.One * Mathf.Lerp(visualScale, visualScale * 0.25f, progress);

                var alpha = baseAlpha * (1f - progress * progress);
                if (flicker)
                    alpha *= 0.55f + 0.45f * Mathf.Sin(progress * 26f + flickerPhase);

                spark.Modulate = new Color(color.R, color.G, color.B, Mathf.Clamp(alpha, 0f, 1f));
            }), 0f, 1f, duration);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(spark))
                    spark.QueueFreeSafely();
            }));
        }

        public static void SpawnPolygonShard(
            Node parent,
            Vector2 globalPosition,
            Vector2[] polygon,
            Vector2 velocity,
            Color color,
            float duration,
            float gravity = 520f,
            float angularSpeed = 10f,
            bool additive = false,
            int zIndex = 3)
        {
            var shard = new Polygon2D
            {
                Polygon = polygon,
                Color = color,
                GlobalPosition = globalPosition,
                Rotation = (float)GD.RandRange(0.0, Mathf.Tau),
                ZIndex = zIndex,
            };
            if (additive)
                shard.Material = AdditiveMaterial;

            parent.AddChildSafely(shard);

            var startPos = globalPosition;
            var startRot = shard.Rotation;
            var tween = shard.CreateTween();
            tween.TweenMethod(Callable.From<float>(p =>
            {
                if (!GodotObject.IsInstanceValid(shard))
                    return;

                var t = p * duration;
                shard.GlobalPosition = startPos + velocity * t + new Vector2(0f, 0.5f * gravity * t * t);
                shard.Rotation = startRot + angularSpeed * t;
                var alpha = p < 0.6f ? color.A : color.A * (1f - (p - 0.6f) / 0.4f);
                shard.Color = new Color(color.R, color.G, color.B, Mathf.Clamp(alpha, 0f, 1f));
            }), 0f, 1f, duration);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(shard))
                    shard.QueueFreeSafely();
            }));
        }

        public static void SpawnSlashMark(
            Node parent,
            Vector2 center,
            float angle,
            float length,
            float width,
            Color outerColor,
            Color coreColor,
            float duration = 0.22f)
        {
            var root = new Node2D { GlobalPosition = center, Rotation = angle, ZIndex = 3 };
            parent.AddChildSafely(root);

            var halfL = length * 0.5f;
            var halfW = width * 0.5f;
            var outer = new Polygon2D
            {
                Polygon =
                [
                    new Vector2(-halfL, 0f),
                    new Vector2(0f, -halfW),
                    new Vector2(halfL, 0f),
                    new Vector2(0f, halfW),
                ],
                Color = outerColor,
                Material = AdditiveMaterial,
            };
            var core = new Polygon2D
            {
                Polygon =
                [
                    new Vector2(-halfL * 0.85f, 0f),
                    new Vector2(0f, -halfW * 0.42f),
                    new Vector2(halfL * 0.85f, 0f),
                    new Vector2(0f, halfW * 0.42f),
                ],
                Color = coreColor,
                Material = AdditiveMaterial,
            };
            root.AddChild(outer);
            root.AddChild(core);

            var tween = root.CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var stretch = t < 0.25f ? Mathf.Lerp(0.35f, 1.15f, t / 0.25f) : Mathf.Lerp(1.15f, 1.35f, (t - 0.25f) / 0.75f);
                var thin = 1f - t * 0.88f;
                root.Scale = new Vector2(stretch, Mathf.Max(0.08f, thin));
                root.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(1f - t * t, 0f, 1f));
            }), 0f, 1f, duration);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));
        }

        public static void SpawnCloudPuff(
            Node parent,
            Vector2 globalPosition,
            Vector2 drift,
            Color color,
            float startScale,
            float endScale,
            float duration,
            bool additive = false,
            float delay = 0f,
            int zIndex = 2)
        {
            var puff = new Sprite2D
            {
                Texture = CloudPuffTexture,
                Modulate = color,
                GlobalPosition = globalPosition,
                Scale = Vector2.One * startScale,
                Rotation = (float)GD.RandRange(0.0, Mathf.Tau),
                Visible = delay <= 0f,
                ZIndex = zIndex,
            };
            if (additive)
                puff.Material = AdditiveMaterial;

            parent.AddChildSafely(puff);

            var startRot = puff.Rotation;
            var spin = (float)GD.RandRange(-1.8, 1.8);
            var tween = puff.CreateTween();
            if (delay > 0f)
            {
                tween.TweenInterval(delay);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(puff))
                        puff.Visible = true;
                }));
            }

            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(puff))
                    return;

                var easeOut = 1f - Mathf.Pow(1f - t, 2.2f);
                puff.GlobalPosition = globalPosition + drift * easeOut;
                puff.Scale = Vector2.One * Mathf.Lerp(startScale, endScale, easeOut);
                puff.Rotation = startRot + spin * t;
                var alpha = t < 0.18f
                    ? Mathf.Lerp(color.A * 0.4f, color.A, t / 0.18f)
                    : color.A * Mathf.Pow(1f - (t - 0.18f) / 0.82f, 1.35f);
                puff.Modulate = new Color(color.R, color.G, color.B, Mathf.Clamp(alpha, 0f, 1f));
            }), 0f, 1f, duration);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(puff))
                    puff.QueueFreeSafely();
            }));
        }

        public static void SpawnGroundShockwave(
            Node parent,
            Vector2 globalPosition,
            Color color,
            float startRadius,
            float endRadius,
            float duration,
            float lineWidth = 14f,
            float squashY = 0.28f,
            float delay = 0f,
            int zIndex = 1)
        {
            var ring = CreateAdditiveLine(lineWidth, color, color, false, zIndex);
            ring.GlobalPosition = globalPosition;
            ring.Visible = delay <= 0f;
            parent.AddChildSafely(ring);

            var tween = ring.CreateTween();
            if (delay > 0f)
            {
                tween.TweenInterval(delay);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(ring))
                        ring.Visible = true;
                }));
            }

            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(ring))
                    return;

                var eased = 1f - Mathf.Pow(1f - t, 2.6f);
                var r = Mathf.Lerp(startRadius, endRadius, eased);
                ring.Points = BuildPolygonRingPoints(r, r * squashY, 32);
                ring.Width = Mathf.Lerp(lineWidth, 2f, t);
                ring.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(1f - t * t, 0f, 1f));
            }), 0f, 1f, duration);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(ring))
                    ring.QueueFreeSafely();
            }));
        }

        public static void SpawnFlameTongues(
            Node parent,
            Vector2 center,
            int count,
            float heightScale,
            Color outerColor,
            Color midColor,
            Color coreColor,
            float duration = 0.36f)
        {
            var hearth = CreateAdditiveSprite(
                GlowTexture,
                new Color(outerColor.R, outerColor.G, outerColor.B, 0.72f),
                new Vector2(2.4f, 1.35f) * heightScale);
            hearth.GlobalPosition = center + new Vector2(0f, 18f * heightScale);
            hearth.ZIndex = 1;
            parent.AddChildSafely(hearth);

            var ht = hearth.CreateTween();
            ht.SetParallel();
            ht.TweenProperty(hearth, "scale", new Vector2(3.1f, 1.8f) * heightScale, duration * 0.9f)
                .SetTrans(Tween.TransitionType.Quad)
                .SetEase(Tween.EaseType.Out);
            ht.TweenProperty(hearth, "modulate:a", 0f, duration * 0.95f);
            ht.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(hearth))
                    hearth.QueueFreeSafely();
            }));

            for (var i = 0; i < count; i++)
            {
                var frac = count <= 1 ? 0.5f : (float)i / (count - 1);
                var offsetX = Mathf.Lerp(-48f, 48f, frac) * heightScale + (float)GD.RandRange(-10.0, 10.0);
                var archY = Mathf.Abs(frac - 0.5f) * 24f * heightScale;
                var basePos = center + new Vector2(offsetX, 16f * heightScale - archY + (float)GD.RandRange(-10.0, 12.0));
                var scaleFactor = (float)GD.RandRange(0.95, 1.48) * heightScale * (1.12f - Mathf.Abs(frac - 0.5f) * 0.45f);
                var lean = (float)GD.RandRange(-0.22, 0.22);

                var flame = new Node2D { GlobalPosition = basePos, Rotation = lean, ZIndex = 2 };
                var outerSprite = CreateAdditiveSprite(
                    FlameTexture,
                    outerColor,
                    new Vector2(scaleFactor * 1.12f, scaleFactor * 1.24f));
                outerSprite.Position = new Vector2(0f, -26f * scaleFactor);

                var midSprite = CreateAdditiveSprite(
                    FlameTexture,
                    midColor,
                    new Vector2(scaleFactor * 0.78f, scaleFactor * 0.90f));
                midSprite.Position = new Vector2(0f, -18f * scaleFactor);

                var coreSprite = CreateAdditiveSprite(
                    FlameTexture,
                    coreColor,
                    new Vector2(scaleFactor * 0.44f, scaleFactor * 0.54f));
                coreSprite.Position = new Vector2(0f, -11f * scaleFactor);

                flame.AddChild(outerSprite);
                flame.AddChild(midSprite);
                flame.AddChild(coreSprite);
                parent.AddChildSafely(flame);

                var phase = (float)GD.RandRange(0.0, Mathf.Tau);
                var dur = duration * (float)GD.RandRange(0.86, 1.22);
                var delay = (float)GD.RandRange(0.0, 0.055);
                var riseDist = (float)GD.RandRange(42.0, 74.0) * heightScale;

                flame.Visible = delay <= 0f;
                var tween = flame.CreateTween();
                if (delay > 0f)
                {
                    tween.TweenInterval(delay);
                    tween.TweenCallback(Callable.From(() =>
                    {
                        if (GodotObject.IsInstanceValid(flame))
                            flame.Visible = true;
                    }));
                }

                tween.TweenMethod(Callable.From<float>(t =>
                {
                    if (!GodotObject.IsInstanceValid(flame))
                        return;

                    var grow = t < 0.22f
                        ? Mathf.Lerp(0.35f, 1.14f, t / 0.22f)
                        : Mathf.Lerp(1.14f, 0.42f, (t - 0.22f) / 0.78f);
                    var stretch = 1f + 0.16f * Mathf.Sin(t * 24f + phase);
                    flame.Scale = new Vector2(grow * (1.05f - 0.15f * t), grow * stretch);
                    flame.Rotation = lean + Mathf.Sin(t * 18f + phase) * 0.12f;
                    flame.GlobalPosition = basePos + new Vector2(Mathf.Sin(t * 14f + phase) * 6f, -t * riseDist);
                    var alpha = t < 0.15f ? t / 0.15f : 1f - Mathf.Pow((t - 0.15f) / 0.85f, 1.5f);
                    flame.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(alpha, 0f, 1f));
                }), 0f, 1f, dur);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(flame))
                        flame.QueueFreeSafely();
                }));
            }
        }

        public static void SpawnElectricArc(
            Node parent,
            Vector2 from,
            Vector2 to,
            float width,
            Color outerColor,
            Color coreColor,
            float duration = 0.22f,
            int segments = 6,
            float jitter = 18f)
        {
            var holder = new Node2D { ZIndex = 2 };
            parent.AddChildSafely(holder);

            var outer = CreateAdditiveLine(width, outerColor, outerColor, false, 0);
            var core = CreateAdditiveLine(width * 0.42f, coreColor, coreColor, false, 1);
            holder.AddChild(outer);
            holder.AddChild(core);

            var dir = (to - from).Normalized();
            if (dir == Vector2.Zero)
                dir = Vector2.Right;
            var perp = new Vector2(-dir.Y, dir.X);

            var tween = holder.CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(holder))
                    return;

                var pts = new Vector2[segments + 1];
                pts[0] = from;
                pts[segments] = to;
                for (var i = 1; i < segments; i++)
                {
                    var frac = (float)i / segments;
                    var amp = jitter * Mathf.Sin(frac * Mathf.Pi);
                    pts[i] = from.Lerp(to, frac) + perp * (float)GD.RandRange(-amp, amp);
                }

                outer.Points = pts;
                core.Points = pts;
                holder.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(1f - t, 0f, 1f));
            }), 0f, 1f, duration);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(holder))
                    holder.QueueFreeSafely();
            }));
        }

        public static void SpawnDripStreak(
            Node parent,
            Vector2 start,
            float dropLength,
            float width,
            Color color,
            float duration = 0.42f)
        {
            var line = CreateAdditiveLine(width, new Color(color, 0.25f), color, true, 2);
            line.Points = [start, start];
            parent.AddChildSafely(line);

            var tween = line.CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(line))
                    return;

                var headY = dropLength * Mathf.Pow(t, 0.7f);
                var tailY = dropLength * Mathf.Max(0f, (t - 0.35f) / 0.65f);
                line.Points = [start + new Vector2(0f, tailY), start + new Vector2(0f, headY)];
                line.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(1f - t * t, 0f, 1f));
            }), 0f, 1f, duration);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(line))
                    line.QueueFreeSafely();
            }));
        }

        public static void SpawnSpikeBurst(
            Node parent,
            Vector2 center,
            int spikeCount,
            float minLength,
            float maxLength,
            float baseWidth,
            Color outerColor,
            Color coreColor,
            float duration = 0.24f)
        {
            var root = new Node2D { GlobalPosition = center, ZIndex = 3 };
            parent.AddChildSafely(root);

            for (var i = 0; i < spikeCount; i++)
            {
                var angle = Mathf.Tau * i / spikeCount + (float)GD.RandRange(-0.22, 0.22);
                var len = (float)GD.RandRange(minLength, maxLength);
                var halfW = baseWidth * 0.5f;
                var spike = new Node2D { Rotation = angle };
                var outer = new Polygon2D
                {
                    Polygon = [new Vector2(0f, -halfW), new Vector2(len, 0f), new Vector2(0f, halfW)],
                    Color = outerColor,
                    Material = AdditiveMaterial,
                };
                var inner = new Polygon2D
                {
                    Polygon = [new Vector2(0f, -halfW * 0.45f), new Vector2(len * 0.78f, 0f), new Vector2(0f, halfW * 0.45f)],
                    Color = coreColor,
                    Material = AdditiveMaterial,
                };
                spike.AddChild(outer);
                spike.AddChild(inner);
                root.AddChild(spike);
            }

            var tween = root.CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (!GodotObject.IsInstanceValid(root))
                    return;

                var expand = t < 0.28f ? Mathf.Lerp(0.25f, 1.12f, t / 0.28f) : Mathf.Lerp(1.12f, 1.30f, (t - 0.28f) / 0.72f);
                root.Scale = Vector2.One * expand;
                root.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(1f - t * t, 0f, 1f));
            }), 0f, 1f, duration);
            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(root))
                    root.QueueFreeSafely();
            }));
        }

        private static void WriteRgba(byte[] data, int width, int x, int y, float r, float g, float b, float a)
        {
            var idx = (y * width + x) * 4;
            data[idx] = (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255);
            data[idx + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255);
            data[idx + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255);
            data[idx + 3] = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
        }

        private static ImageTexture CreateTextureFromRgba(int width, int height, byte[] data)
        {
            var image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, data);
            return ImageTexture.CreateFromImage(image);
        }

        private static ImageTexture BuildRadialGlowTexture(int size, float falloff)
        {
            var data = new byte[size * size * 4];
            var center = (size - 1) * 0.5f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / center;
                    var dy = (y - center) / center;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = dist >= 1f ? 0f : Mathf.Pow(1f - dist, falloff);
                    WriteRgba(data, size, x, y, 1f, 1f, 1f, alpha);
                }
            }

            return CreateTextureFromRgba(size, size, data);
        }

        private static ImageTexture BuildSoftDiscTexture(int size)
        {
            var data = new byte[size * size * 4];
            var center = (size - 1) * 0.5f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / center;
                    var dy = (y - center) / center;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = dist >= 1f ? 0f : dist <= 0.82f ? 1f : Mathf.Clamp((1f - dist) / 0.18f, 0f, 1f);
                    WriteRgba(data, size, x, y, 1f, 1f, 1f, alpha);
                }
            }

            return CreateTextureFromRgba(size, size, data);
        }

        private static ImageTexture BuildRingTexture(int size, float radius, float thickness)
        {
            var data = new byte[size * size * 4];
            var center = (size - 1) * 0.5f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / center;
                    var dy = (y - center) / center;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var delta = Mathf.Abs(dist - radius);
                    var alpha = delta >= thickness ? 0f : Mathf.Pow(1f - delta / thickness, 1.8f);
                    WriteRgba(data, size, x, y, 1f, 1f, 1f, alpha);
                }
            }

            return CreateTextureFromRgba(size, size, data);
        }

        private static ImageTexture BuildStarFlareTexture(int size)
        {
            var data = new byte[size * size * 4];
            var center = (size - 1) * 0.5f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Abs(x - center) / center;
                    var dy = Mathf.Abs(y - center) / center;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);

                    var core = dist >= 0.45f ? 0f : Mathf.Pow(1f - dist / 0.45f, 2.0f);
                    var hRay = dx >= 1f ? 0f : Mathf.Pow(1f - dx, 1.5f) * Mathf.Exp(-dy * 16f);
                    var vRay = dy >= 1f ? 0f : Mathf.Pow(1f - dy, 1.5f) * Mathf.Exp(-dx * 16f);
                    var alpha = Mathf.Clamp(core + (hRay + vRay) * 0.9f, 0f, 1f);
                    WriteRgba(data, size, x, y, 1f, 1f, 1f, alpha);
                }
            }

            return CreateTextureFromRgba(size, size, data);
        }

        private static ImageTexture BuildPixelSquareTexture(int size)
        {
            var data = new byte[size * size * 4];
            Array.Fill(data, (byte)255);
            return CreateTextureFromRgba(size, size, data);
        }

        private static ImageTexture BuildPixelCrossTexture()
        {
            var data = new byte[5 * 5 * 4];
            WriteRgba(data, 5, 2, 0, 1f, 1f, 1f, 0.85f);
            WriteRgba(data, 5, 2, 1, 1f, 1f, 1f, 1f);
            WriteRgba(data, 5, 2, 2, 1f, 1f, 1f, 1f);
            WriteRgba(data, 5, 2, 3, 1f, 1f, 1f, 1f);
            WriteRgba(data, 5, 2, 4, 1f, 1f, 1f, 0.85f);
            WriteRgba(data, 5, 0, 2, 1f, 1f, 1f, 0.85f);
            WriteRgba(data, 5, 1, 2, 1f, 1f, 1f, 1f);
            WriteRgba(data, 5, 3, 2, 1f, 1f, 1f, 1f);
            WriteRgba(data, 5, 4, 2, 1f, 1f, 1f, 0.85f);
            return CreateTextureFromRgba(5, 5, data);
        }

        private static ImageTexture BuildCloudPuffTexture(int size)
        {
            var data = new byte[size * size * 4];
            var half = (size - 1) * 0.5f;
            (float X, float Y, float R)[] lobes =
            [
                (0.00f, 0.04f, 0.54f),
                (-0.28f, 0.08f, 0.42f),
                (0.28f, 0.06f, 0.40f),
                (-0.14f, -0.22f, 0.38f),
                (0.18f, -0.18f, 0.36f),
                (0.02f, 0.24f, 0.36f),
            ];

            for (var y = 0; y < size; y++)
            {
                var ny = (y - half) / half;
                for (var x = 0; x < size; x++)
                {
                    var nx = (x - half) / half;
                    var density = 0f;
                    foreach (var (lx, ly, lr) in lobes)
                    {
                        var dx = nx - lx;
                        var dy = ny - ly;
                        var d = Mathf.Sqrt(dx * dx + dy * dy) / lr;
                        if (d < 1f)
                        {
                            var lobeVal = Mathf.Pow(1f - d * d, 1.35f);
                            density = Mathf.Max(density, lobeVal);
                        }
                    }

                    var alpha = Mathf.Clamp(density * 1.15f, 0f, 1f);
                    var shade = Mathf.Clamp(0.74f + 0.26f * density - ny * 0.14f, 0.55f, 1f);
                    WriteRgba(data, size, x, y, shade, shade, shade, alpha);
                }
            }

            return CreateTextureFromRgba(size, size, data);
        }

        private static ImageTexture BuildTeardropFlameTexture(int width, int height)
        {
            var data = new byte[width * height * 4];
            var cx = (width - 1) * 0.5f;

            for (var y = 0; y < height; y++)
            {
                var v = (float)y / (height - 1);
                var fromBottom = 1f - v;
                var sway = Mathf.Sin(fromBottom * Mathf.Pi * 2.2f) * 0.12f * fromBottom;

                float halfW;
                if (fromBottom < 0.28f)
                {
                    var t = fromBottom / 0.28f;
                    halfW = Mathf.Sqrt(Mathf.Clamp(t * (2f - t), 0f, 1f)) * 0.72f;
                }
                else
                {
                    var t = (fromBottom - 0.28f) / 0.72f;
                    halfW = Mathf.Pow(1f - t, 1.35f) * 0.72f * (1f + 0.14f * Mathf.Sin(t * Mathf.Pi * 3f));
                }

                for (var x = 0; x < width; x++)
                {
                    var nx = (x - cx) / cx - sway;
                    var absX = Mathf.Abs(nx);
                    if (halfW <= 0.01f || absX >= halfW)
                        continue;

                    var edge = 1f - absX / halfW;
                    var bottomSoft = fromBottom < 0.16f ? fromBottom / 0.16f : 1f;
                    var tipSoft = fromBottom > 0.82f ? (1f - fromBottom) / 0.18f : 1f;
                    var alpha = Mathf.Clamp(Mathf.Pow(edge, 0.75f) * Mathf.Sqrt(bottomSoft) * tipSoft, 0f, 1f);
                    var bright = Mathf.Clamp(0.80f + 0.20f * edge, 0.75f, 1f);
                    WriteRgba(data, width, x, y, bright, bright, bright, alpha);
                }
            }

            return CreateTextureFromRgba(width, height, data);
        }

        private static ImageTexture BuildPixelNukeTexture()
        {
            const int w = 24;
            const int h = 44;
            var data = new byte[w * h * 4];

            var outline = new Color(0.10f, 0.11f, 0.12f, 1f);
            var steelDark = new Color(0.22f, 0.26f, 0.23f, 1f);
            var steelMid = new Color(0.36f, 0.42f, 0.36f, 1f);
            var steelLight = new Color(0.56f, 0.63f, 0.56f, 1f);
            var steelSpec = new Color(0.78f, 0.84f, 0.78f, 1f);
            var noseRed = new Color(0.88f, 0.20f, 0.16f, 1f);
            var noseBright = new Color(1f, 0.46f, 0.34f, 1f);
            var warnYellow = new Color(0.98f, 0.82f, 0.16f, 1f);
            var warnDark = new Color(0.15f, 0.15f, 0.14f, 1f);
            var finDark = new Color(0.28f, 0.32f, 0.29f, 1f);
            var finLight = new Color(0.48f, 0.54f, 0.49f, 1f);

            for (var y = 0; y < h; y++)
            {
                if (y <= 11)
                {
                    var finHalf = y <= 2 ? 9 : y <= 8 ? 8 : 7;
                    for (var x = 12 - finHalf; x <= 11 + finHalf; x++)
                    {
                        var isBorder = y == 0 || y == 11 || x == 12 - finHalf || x == 11 + finHalf;
                        var isBoxStrut = y <= 2 || x <= 12 - finHalf + 2 || x >= 11 + finHalf - 2 || (x >= 10 && x <= 13);
                        if (!isBoxStrut)
                            continue;
                        var c = isBorder ? outline : x < 12 ? finLight : finDark;
                        WriteRgba(data, w, x, y, c.R, c.G, c.B, c.A);
                    }
                }

                if (y >= 9 && y <= 42)
                {
                    int halfW;
                    if (y < 14)
                        halfW = 4 + (y - 9);
                    else if (y <= 29)
                        halfW = 8;
                    else if (y <= 35)
                        halfW = 8 - (y - 29) / 2;
                    else if (y <= 39)
                        halfW = 5 - (y - 35);
                    else
                        halfW = Mathf.Max(1, 2 - (y - 40));

                    var x0 = 12 - halfW;
                    var x1 = 11 + halfW;
                    for (var x = x0; x <= x1; x++)
                    {
                        var isEdge = x == x0 || x == x1 || y == 42;
                        if (isEdge)
                        {
                            WriteRgba(data, w, x, y, outline.R, outline.G, outline.B, outline.A);
                            continue;
                        }

                        Color col;
                        if (y >= 36)
                        {
                            col = x < 11 ? noseBright : noseRed;
                        }
                        else if (y >= 21 && y <= 26)
                        {
                            var stripe = ((x + y) / 3) % 2 == 0;
                            col = stripe ? warnYellow : warnDark;
                        }
                        else if (y == 20 || y == 27)
                        {
                            col = outline;
                        }
                        else
                        {
                            col = x <= x0 + 2 ? steelSpec
                                : x <= 10 ? steelLight
                                : x <= 14 ? steelMid
                                : steelDark;
                        }

                        WriteRgba(data, w, x, y, col.R, col.G, col.B, col.A);
                    }
                }
            }

            return CreateTextureFromRgba(w, h, data);
        }
    }
}
