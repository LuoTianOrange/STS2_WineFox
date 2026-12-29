using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static partial class TerminalHorizonVfx
    {
        public static float ComputeSlashInterval(int hitCount)
        {
            return Mathf.Clamp(0.165f - Math.Max(1, hitCount) * 0.006f, 0.095f, 0.155f);
        }

        public static void Play(Creature caster, IReadOnlyList<Creature> targets, int hitCount = 3)
        {
            var room = NCombatRoom.Instance;
            var frontContainer = room?.CombatVfxContainer;
            var backContainer = room?.BackCombatVfxContainer ?? frontContainer;
            if (frontContainer == null)
                return;

            var targetPositions = new List<Vector2>();
            foreach (var target in targets)
            {
                var node = target.GetCreatureNode();
                if (node != null && GodotObject.IsInstanceValid(node))
                    targetPositions.Add(node.VfxSpawnPosition);
            }

            if (targetPositions.Count == 0)
            {
                var casterNode = caster.GetCreatureNode();
                if (casterNode == null || !GodotObject.IsInstanceValid(casterNode))
                    return;

                targetPositions.Add(casterNode.VfxSpawnPosition + new Vector2(460f, -40f));
            }

            var center = Vector2.Zero;
            foreach (var pos in targetPositions)
                center += pos;
            center /= targetPositions.Count;
            center += new Vector2(0f, -55f);

            var clampedHits = Math.Clamp(hitCount, 1, 14);
            var interval = ComputeSlashInterval(clampedHits);
            var slashStart = 0.28f;
            var shatterStart = slashStart + clampedHits * interval + 0.14f;
            var totalDuration = shatterStart + 0.78f;

            if (backContainer != null && GodotObject.IsInstanceValid(backContainer))
            {
                var backdrop = new HorizonVoidBackdrop(center, slashStart, shatterStart, totalDuration)
                {
                    ZIndex = 0,
                };
                backContainer.AddChildSafely(backdrop);
            }

            var foreground = new HorizonSlashAndShatterNode(
                center,
                targetPositions,
                clampedHits,
                slashStart,
                interval,
                shatterStart,
                totalDuration)
            {
                ZIndex = 1,
            };
            frontContainer.AddChildSafely(foreground);
        }

        private sealed partial class HorizonVoidBackdrop : Node2D
        {
            private readonly Vector2 _center;
            private readonly float _slashStart;
            private readonly float _shatterStart;
            private readonly float _totalDuration;
            private readonly List<(Vector2 Offset, float RadiusX, float RadiusY, float Angle, float Phase)> _voidLobes = [];
            private float _elapsed;

            public HorizonVoidBackdrop(Vector2 center, float slashStart, float shatterStart, float totalDuration)
            {
                _center = center;
                _slashStart = slashStart;
                _shatterStart = shatterStart;
                _totalDuration = totalDuration;
                GlobalPosition = center;

                var rng = new RandomNumberGenerator();
                rng.Randomize();
                for (var i = 0; i < 14; i++)
                {
                    var ang = Mathf.Tau * i / 14f + rng.RandfRange(-0.18f, 0.18f);
                    var dist = rng.RandfRange(75f, 245f);
                    var ox = Mathf.Cos(ang) * dist * 1.38f;
                    var oy = Mathf.Sin(ang) * dist * 0.86f - 20f;
                    _voidLobes.Add((
                        new Vector2(ox, oy),
                        rng.RandfRange(72f, 155f),
                        rng.RandfRange(48f, 108f),
                        rng.RandfRange(-0.55f, 0.55f),
                        rng.RandfRange(0f, Mathf.Tau)));
                }
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= _totalDuration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var openT = Mathf.Clamp(_elapsed / Math.Max(0.01f, _slashStart), 0f, 1f);
                var openEase = 1f - Mathf.Pow(1f - openT, 3f);

                float fadeOut;
                if (_elapsed < _shatterStart + 0.10f)
                {
                    fadeOut = 1f;
                }
                else
                {
                    var outT = Mathf.Clamp((_elapsed - (_shatterStart + 0.10f)) / Math.Max(0.01f, _totalDuration - (_shatterStart + 0.10f)), 0f, 1f);
                    fadeOut = 1f - outT * outT;
                }

                var alpha = openEase * fadeOut;
                if (alpha <= 0.005f)
                    return;

                var expand = Mathf.Lerp(0.28f, 1.04f, openEase);
                if (_elapsed >= _shatterStart)
                {
                    var shatterT = Mathf.Clamp((_elapsed - _shatterStart) / 0.55f, 0f, 1f);
                    expand *= Mathf.Lerp(1.04f, 1.18f, shatterT);
                }

                DrawFilledEllipse(Vector2.Zero, 330f * expand, 225f * expand, 0f, new Color(0.02f, 0.02f, 0.03f, 0.56f * alpha), 32);
                DrawFilledEllipse(Vector2.Zero, 225f * expand, 155f * expand, 0f, new Color(0.01f, 0.01f, 0.015f, 0.72f * alpha), 28);

                for (var i = 0; i < _voidLobes.Count; i++)
                {
                    var lobe = _voidLobes[i];
                    var wobble = 1f + 0.06f * Mathf.Sin(_elapsed * 4.5f + lobe.Phase);
                    var pos = lobe.Offset * expand;
                    var rx = lobe.RadiusX * expand * wobble;
                    var ry = lobe.RadiusY * expand * wobble;

                    DrawFilledEllipse(pos, rx, ry, lobe.Angle, new Color(0.015f, 0.015f, 0.02f, 0.58f * alpha), 18);

                    if (i % 2 == 0)
                        DrawArcRim(pos, rx * 1.03f, ry * 1.03f, lobe.Angle, lobe.Phase + _elapsed * 0.4f, 2.2f, new Color(0.86f, 0.88f, 0.92f, 0.28f * alpha), 14);
                }
            }

            private void DrawFilledEllipse(Vector2 center, float rx, float ry, float rot, Color color, int segments)
            {
                var pts = new Vector2[segments];
                var cosR = Mathf.Cos(rot);
                var sinR = Mathf.Sin(rot);
                for (var i = 0; i < segments; i++)
                {
                    var a = Mathf.Tau * i / segments;
                    var lx = Mathf.Cos(a) * rx;
                    var ly = Mathf.Sin(a) * ry;
                    pts[i] = center + new Vector2(lx * cosR - ly * sinR, lx * sinR + ly * cosR);
                }

                DrawColoredPolygon(pts, color);
            }

            private void DrawArcRim(Vector2 center, float rx, float ry, float rot, float startAng, float width, Color color, int segments)
            {
                var pts = new Vector2[segments + 1];
                var cosR = Mathf.Cos(rot);
                var sinR = Mathf.Sin(rot);
                for (var i = 0; i <= segments; i++)
                {
                    var a = startAng + (float)i / segments * 1.85f;
                    var lx = Mathf.Cos(a) * rx;
                    var ly = Mathf.Sin(a) * ry;
                    pts[i] = center + new Vector2(lx * cosR - ly * sinR, lx * sinR + ly * cosR);
                }

                DrawPolyline(pts, color, width, true);
            }
        }

        private sealed partial class HorizonSlashAndShatterNode : Node2D
        {
            private readonly struct SlashArcData
            {
                public readonly Vector2 Center;
                public readonly float RadiusX;
                public readonly float RadiusY;
                public readonly float Rotation;
                public readonly float StartAngle;
                public readonly float SweepAngle;
                public readonly float MaxWidth;
                public readonly float SpawnTime;
                public readonly float Duration;

                public SlashArcData(
                    Vector2 center,
                    float radiusX,
                    float radiusY,
                    float rotation,
                    float startAngle,
                    float sweepAngle,
                    float maxWidth,
                    float spawnTime,
                    float duration)
                {
                    Center = center;
                    RadiusX = radiusX;
                    RadiusY = radiusY;
                    Rotation = rotation;
                    StartAngle = startAngle;
                    SweepAngle = sweepAngle;
                    MaxWidth = maxWidth;
                    SpawnTime = spawnTime;
                    Duration = duration;
                }
            }

            private readonly struct StraightCutData
            {
                public readonly Vector2 From;
                public readonly Vector2 To;
                public readonly float Width;
                public readonly float SpawnTime;
                public readonly float Duration;

                public StraightCutData(Vector2 from, Vector2 to, float width, float spawnTime, float duration)
                {
                    From = from;
                    To = to;
                    Width = width;
                    SpawnTime = spawnTime;
                    Duration = duration;
                }
            }

            private readonly struct GlassShardData
            {
                public readonly Vector2 Origin;
                public readonly Vector2 Velocity;
                public readonly float InitialAngle;
                public readonly float AngularSpeed;
                public readonly Vector2[] LocalPoly;
                public readonly float SpawnTime;
                public readonly float Lifetime;
                public readonly float FillShade;

                public GlassShardData(
                    Vector2 origin,
                    Vector2 velocity,
                    float initialAngle,
                    float angularSpeed,
                    Vector2[] localPoly,
                    float spawnTime,
                    float lifetime,
                    float fillShade)
                {
                    Origin = origin;
                    Velocity = velocity;
                    InitialAngle = initialAngle;
                    AngularSpeed = angularSpeed;
                    LocalPoly = localPoly;
                    SpawnTime = spawnTime;
                    Lifetime = lifetime;
                    FillShade = fillShade;
                }
            }

            private readonly Vector2 _center;
            private readonly int _hitCount;
            private readonly float _slashStart;
            private readonly float _slashInterval;
            private readonly float _shatterStart;
            private readonly float _totalDuration;
            private readonly List<SlashArcData> _slashArcs = [];
            private readonly List<StraightCutData> _straightCuts = [];
            private readonly List<GlassShardData> _shards = [];
            private readonly List<(float Angle, float RadiusX, float RadiusY, float Speed, float Width)> _accretionRings = [];
            private float _elapsed;
            private int _lastShakeWave = -1;
            private bool _shatterShook;

            public HorizonSlashAndShatterNode(
                Vector2 center,
                IReadOnlyList<Vector2> targetWorldPositions,
                int hitCount,
                float slashStart,
                float slashInterval,
                float shatterStart,
                float totalDuration)
            {
                _center = center;
                _hitCount = hitCount;
                _slashStart = slashStart;
                _slashInterval = slashInterval;
                _shatterStart = shatterStart;
                _totalDuration = totalDuration;
                GlobalPosition = center;

                var rng = new RandomNumberGenerator();
                rng.Randomize();

                _accretionRings.Add((-0.05f, 168f, 22f, 5.2f, 4.2f));
                _accretionRings.Add((0.08f, 134f, 18f, -6.5f, 3.2f));
                _accretionRings.Add((-0.14f, 205f, 27f, 4.1f, 2.4f));
                _accretionRings.Add((0.02f, 108f, 14f, 7.8f, 2.6f));

                var localTargets = new List<Vector2>(targetWorldPositions.Count);
                foreach (var worldPos in targetWorldPositions)
                    localTargets.Add(worldPos - center);

                for (var wave = 0; wave < hitCount; wave++)
                {
                    var waveTime = slashStart + wave * slashInterval;
                    var arcsInWave = wave == hitCount - 1 ? 6 : 4;

                    for (var a = 0; a < arcsInWave; a++)
                    {
                        var rx = rng.RandfRange(95f, 285f);
                        var ry = rng.RandfRange(42f, 220f);
                        var rot = rng.RandfRange(-Mathf.Pi, Mathf.Pi);
                        var startA = rng.RandfRange(0f, Mathf.Tau);
                        var sweep = (rng.Randf() > 0.5f ? 1f : -1f) * rng.RandfRange(1.35f, 2.75f);
                        var offset = new Vector2(rng.RandfRange(-95f, 95f), rng.RandfRange(-70f, 70f));
                        var width = rng.RandfRange(2.4f, 6.2f);
                        var dur = rng.RandfRange(0.26f, 0.42f);

                        _slashArcs.Add(new SlashArcData(
                            offset, rx, ry, rot, startA, sweep, width, waveTime + rng.RandfRange(0f, 0.045f), dur));
                    }

                    foreach (var lt in localTargets)
                    {
                        var cutCount = hitCount <= 4 ? 2 : 1;
                        for (var c = 0; c < cutCount; c++)
                        {
                            var ang = rng.RandfRange(-Mathf.Pi, Mathf.Pi);
                            var halfLen = rng.RandfRange(90f, 175f);
                            var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                            var jitter = new Vector2(rng.RandfRange(-26f, 26f), rng.RandfRange(-26f, 26f));
                            var pt = lt + jitter;
                            _straightCuts.Add(new StraightCutData(
                                pt - dir * halfLen,
                                pt + dir * halfLen,
                                rng.RandfRange(3.2f, 6.4f),
                                waveTime + rng.RandfRange(0f, 0.035f),
                                rng.RandfRange(0.22f, 0.34f)));
                        }
                    }

                    for (var s = 0; s < 4; s++)
                    {
                        var ang = rng.RandfRange(0f, Mathf.Tau);
                        var origin = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rng.RandfRange(45f, 150f);
                        var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rng.RandfRange(180f, 410f);
                        _shards.Add(new GlassShardData(
                            origin,
                            vel,
                            rng.RandfRange(0f, Mathf.Tau),
                            rng.RandfRange(-6.5f, 6.5f),
                            BuildShardPoly(rng, rng.RandfRange(10f, 24f)),
                            waveTime + 0.02f,
                            rng.RandfRange(0.40f, 0.65f),
                            rng.RandfRange(0.08f, 0.24f)));
                    }
                }

                for (var s = 0; s < 44; s++)
                {
                    var ang = Mathf.Tau * s / 44f + rng.RandfRange(-0.14f, 0.14f);
                    var radialDist = rng.RandfRange(18f, 125f);
                    var origin = new Vector2(Mathf.Cos(ang) * radialDist * 1.25f, Mathf.Sin(ang) * radialDist * 0.92f);
                    var speed = rng.RandfRange(240f, 680f);
                    var vel = new Vector2(Mathf.Cos(ang) * speed * 1.15f, Mathf.Sin(ang) * speed * 0.88f);
                    var size = s % 4 == 0 ? rng.RandfRange(22f, 40f) : rng.RandfRange(11f, 25f);

                    _shards.Add(new GlassShardData(
                        origin,
                        vel,
                        rng.RandfRange(0f, Mathf.Tau),
                        rng.RandfRange(-7.5f, 7.5f),
                        BuildShardPoly(rng, size),
                        shatterStart + rng.RandfRange(0f, 0.045f),
                        rng.RandfRange(0.48f, 0.74f),
                        rng.RandfRange(0.06f, 0.28f)));
                }
            }

            public override void _Ready()
            {
                NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= _totalDuration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                if (_elapsed >= _slashStart && _elapsed < _shatterStart)
                {
                    var wave = Math.Min(_hitCount - 1, (int)((_elapsed - _slashStart) / _slashInterval));
                    if (wave > _lastShakeWave)
                    {
                        _lastShakeWave = wave;
                        NGame.Instance?.ScreenShake(ShakeStrength.VeryWeak, ShakeDuration.Short);
                    }
                }

                if (!_shatterShook && _elapsed >= _shatterStart)
                {
                    _shatterShook = true;
                    NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Normal);
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                DrawSingularityCore();
                DrawSlashArcs();
                DrawStraightCuts();
                DrawShatterShockwaves();
                DrawGlassShards();
            }

            private void DrawSingularityCore()
            {
                if (_elapsed > _shatterStart + 0.14f)
                    return;

                var openT = Mathf.Clamp(_elapsed / Math.Max(0.01f, _slashStart), 0f, 1f);
                var openEase = 1f - Mathf.Pow(1f - openT, 3f);

                var radius = 58f * openEase;
                var pillarAlpha = openEase;
                var ringAlpha = openEase;

                if (_elapsed >= _shatterStart - 0.12f && _elapsed < _shatterStart)
                {
                    var pinchT = (_elapsed - (_shatterStart - 0.12f)) / 0.12f;
                    radius *= Mathf.Lerp(1f, 0.34f, pinchT * pinchT);
                    pillarAlpha *= Mathf.Lerp(1f, 1.45f, pinchT);
                }
                else if (_elapsed >= _shatterStart)
                {
                    var popT = Mathf.Clamp((_elapsed - _shatterStart) / 0.14f, 0f, 1f);
                    radius = Mathf.Lerp(20f, 130f, popT);
                    ringAlpha = 1f - popT;
                    pillarAlpha = 1f - popT;
                }

                var pulse = 1f;
                if (_elapsed >= _slashStart && _elapsed < _shatterStart - 0.12f)
                {
                    var localWave = (_elapsed - _slashStart) % _slashInterval;
                    pulse = 1f + 0.12f * Mathf.Exp(-localWave * 22f);
                }

                radius *= pulse;

                var pillarHalfH = 290f * openEase;
                var pillarW = Mathf.Lerp(24f, 9f, openEase) * pulse;
                DrawLine(new Vector2(0f, -pillarHalfH), new Vector2(0f, pillarHalfH), new Color(1f, 1f, 1f, 0.22f * pillarAlpha), pillarW * 2.2f, true);
                DrawLine(new Vector2(0f, -pillarHalfH * 0.92f), new Vector2(0f, pillarHalfH * 0.92f), new Color(1f, 1f, 1f, 0.85f * pillarAlpha), pillarW * 0.55f, true);

                for (var i = 0; i < _accretionRings.Count; i++)
                {
                    var ring = _accretionRings[i];
                    var scale = openEase * (radius / 58f);
                    var phase = _elapsed * ring.Speed + i * 1.4f;
                    DrawTiltedRibbon(
                        ring.RadiusX * scale,
                        ring.RadiusY * scale,
                        ring.Angle,
                        phase,
                        2.6f,
                        ring.Width,
                        new Color(1f, 1f, 1f, 0.88f * ringAlpha));
                    DrawTiltedRibbon(
                        ring.RadiusX * scale * 1.04f,
                        ring.RadiusY * scale * 1.08f,
                        ring.Angle,
                        phase + Mathf.Pi,
                        2.1f,
                        ring.Width * 0.72f,
                        new Color(0.85f, 0.87f, 0.92f, 0.55f * ringAlpha));
                }

                if (_elapsed < _shatterStart)
                {
                    DrawCircle(Vector2.Zero, radius * 1.18f, new Color(1f, 1f, 1f, 0.14f * ringAlpha));
                    DrawCircle(Vector2.Zero, radius, new Color(0.01f, 0.01f, 0.015f, 0.98f * ringAlpha));
                    DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 48, new Color(1f, 1f, 1f, 0.98f * ringAlpha), 4.2f, true);
                    DrawArc(Vector2.Zero, radius + 3.5f, 0f, Mathf.Tau, 48, new Color(0.85f, 0.88f, 0.94f, 0.42f * ringAlpha), 2.2f, true);
                }
                else
                {
                    DrawCircle(Vector2.Zero, radius * 0.62f, new Color(1f, 1f, 1f, 0.75f * ringAlpha));
                    DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 48, new Color(1f, 1f, 1f, 0.95f * ringAlpha), 6f * ringAlpha, true);
                }
            }

            private void DrawTiltedRibbon(float rx, float ry, float rot, float startA, float sweep, float width, Color color)
            {
                const int steps = 20;
                var pts = new Vector2[steps + 1];
                var cosR = Mathf.Cos(rot);
                var sinR = Mathf.Sin(rot);
                for (var i = 0; i <= steps; i++)
                {
                    var frac = (float)i / steps;
                    var a = startA + sweep * frac;
                    var lx = Mathf.Cos(a) * rx;
                    var ly = Mathf.Sin(a) * ry;
                    pts[i] = new Vector2(lx * cosR - ly * sinR, lx * sinR + ly * cosR);
                }

                DrawPolyline(pts, color, width, true);
            }

            private void DrawSlashArcs()
            {
                foreach (var arc in _slashArcs)
                {
                    var age = _elapsed - arc.SpawnTime;
                    if (age < 0f || age > arc.Duration)
                        continue;

                    var t = age / arc.Duration;
                    var drawFrac = Mathf.Clamp(t / 0.34f, 0f, 1f);
                    var tailFrac = Mathf.Clamp((t - 0.25f) / 0.75f, 0f, 1f);
                    var alpha = t < 0.22f ? t / 0.22f : 1f - Mathf.Pow((t - 0.22f) / 0.78f, 1.4f);

                    var headA = arc.StartAngle + arc.SweepAngle * (1f - Mathf.Pow(1f - drawFrac, 2.2f));
                    var tailA = arc.StartAngle + arc.SweepAngle * (tailFrac * tailFrac);
                    var widthNow = arc.MaxWidth * Mathf.Lerp(1.05f, 0.32f, t);

                    DrawTaperedSlashArc(arc.Center, arc.RadiusX, arc.RadiusY, arc.Rotation, tailA, headA, widthNow + 3.2f, new Color(0.02f, 0.02f, 0.03f, 0.72f * alpha));
                    DrawTaperedSlashArc(arc.Center, arc.RadiusX, arc.RadiusY, arc.Rotation, tailA, headA, widthNow * 1.65f, new Color(0.84f, 0.89f, 0.96f, 0.45f * alpha));
                    DrawTaperedSlashArc(arc.Center, arc.RadiusX, arc.RadiusY, arc.Rotation, tailA, headA, widthNow, new Color(1f, 1f, 1f, 0.98f * alpha));
                }
            }

            private void DrawTaperedSlashArc(
                Vector2 center,
                float rx,
                float ry,
                float rot,
                float a0,
                float a1,
                float maxHalfWidth,
                Color color)
            {
                const int steps = 16;
                var poly = new Vector2[(steps + 1) * 2];
                var cosR = Mathf.Cos(rot);
                var sinR = Mathf.Sin(rot);

                for (var i = 0; i <= steps; i++)
                {
                    var frac = (float)i / steps;
                    var a = Mathf.Lerp(a0, a1, frac);
                    var taper = Mathf.Pow(Mathf.Sin(frac * Mathf.Pi), 1.3f);
                    var hw = maxHalfWidth * taper;
                    var ca = Mathf.Cos(a);
                    var sa = Mathf.Sin(a);
                    var bx = ca * rx;
                    var by = sa * ry;
                    var tx = -sa * rx;
                    var ty = ca * ry;
                    var len = Mathf.Sqrt(tx * tx + ty * ty);
                    if (len < 0.001f)
                        len = 1f;
                    var nx = -ty / len * hw;
                    var ny = tx / len * hw;

                    var ox = bx + nx;
                    var oy = by + ny;
                    var ix = bx - nx;
                    var iy = by - ny;

                    poly[i] = center + new Vector2(ox * cosR - oy * sinR, ox * sinR + oy * cosR);
                    poly[poly.Length - 1 - i] = center + new Vector2(ix * cosR - iy * sinR, ix * sinR + iy * cosR);
                }

                DrawColoredPolygon(poly, color);
            }

            private void DrawStraightCuts()
            {
                foreach (var cut in _straightCuts)
                {
                    var age = _elapsed - cut.SpawnTime;
                    if (age < 0f || age > cut.Duration)
                        continue;

                    var t = age / cut.Duration;
                    var headT = Mathf.Clamp(t / 0.28f, 0f, 1f);
                    var tailT = Mathf.Clamp((t - 0.22f) / 0.78f, 0f, 1f);
                    var alpha = 1f - t * t;

                    var p0 = cut.From.Lerp(cut.To, tailT * tailT);
                    var p1 = cut.From.Lerp(cut.To, 1f - Mathf.Pow(1f - headT, 2.5f));
                    var w = cut.Width * Mathf.Lerp(1.1f, 0.22f, t);

                    DrawTaperedCut(p0, p1, w + 3.4f, new Color(0.02f, 0.02f, 0.03f, 0.75f * alpha));
                    DrawTaperedCut(p0, p1, w * 1.7f, new Color(0.84f, 0.89f, 0.96f, 0.48f * alpha));
                    DrawTaperedCut(p0, p1, w, new Color(1f, 1f, 1f, 0.98f * alpha));
                }
            }

            private void DrawTaperedCut(Vector2 p0, Vector2 p1, float halfWidth, Color color)
            {
                var diff = p1 - p0;
                var len = diff.Length();
                if (len < 0.5f)
                    return;

                var perp = new Vector2(-diff.Y, diff.X) / len * halfWidth;
                var mid = (p0 + p1) * 0.5f;
                DrawColoredPolygon([p0, mid + perp, p1, mid - perp], color);
            }

            private void DrawShatterShockwaves()
            {
                if (_elapsed < _shatterStart)
                    return;

                var age = _elapsed - _shatterStart;
                if (age > 0.52f)
                    return;

                var t = age / 0.52f;
                var ease = 1f - Mathf.Pow(1f - t, 2.6f);
                var alpha = 1f - t * t;

                var r1 = Mathf.Lerp(32f, 385f, ease);
                var r2 = Mathf.Lerp(24f, 275f, ease);

                DrawArc(Vector2.Zero, r1, 0f, Mathf.Tau, 56, new Color(0.02f, 0.02f, 0.03f, 0.7f * alpha), 12f * alpha, true);
                DrawArc(Vector2.Zero, r1, 0f, Mathf.Tau, 56, new Color(1f, 1f, 1f, 0.96f * alpha), 5.5f * alpha, true);
                DrawArc(Vector2.Zero, r2, 0f, Mathf.Tau, 48, new Color(0.92f, 0.94f, 0.98f, 0.72f * alpha), 2.8f * alpha, true);

                if (age < 0.14f)
                {
                    var flashAlpha = (1f - age / 0.14f) * 0.45f;
                    DrawCircle(Vector2.Zero, Mathf.Lerp(180f, 320f, age / 0.14f), new Color(1f, 1f, 1f, flashAlpha));
                }
            }

            private void DrawGlassShards()
            {
                foreach (var shard in _shards)
                {
                    var age = _elapsed - shard.SpawnTime;
                    if (age < 0f || age > shard.Lifetime)
                        continue;

                    var t = age / shard.Lifetime;
                    var drag = (1f - Mathf.Exp(-3.1f * age)) / 3.1f;
                    var pos = shard.Origin + shard.Velocity * drag + new Vector2(0f, 45f * age * age);
                    var angle = shard.InitialAngle + shard.AngularSpeed * age;
                    var scale = Mathf.Lerp(1f, 0.55f, t * t);
                    var alpha = t < 0.12f ? t / 0.12f : 1f - Mathf.Pow((t - 0.12f) / 0.88f, 1.8f);

                    var cosA = Mathf.Cos(angle) * scale;
                    var sinA = Mathf.Sin(angle) * scale;
                    var poly = shard.LocalPoly;
                    var worldPoly = new Vector2[poly.Length];
                    var outline = new Vector2[poly.Length + 1];
                    for (var i = 0; i < poly.Length; i++)
                    {
                        var p = poly[i];
                        var wp = pos + new Vector2(p.X * cosA - p.Y * sinA, p.X * sinA + p.Y * cosA);
                        worldPoly[i] = wp;
                        outline[i] = wp;
                    }

                    outline[poly.Length] = worldPoly[0];

                    DrawColoredPolygon(worldPoly, new Color(shard.FillShade, shard.FillShade, shard.FillShade + 0.02f, 0.82f * alpha));
                    DrawPolyline(outline, new Color(1f, 1f, 1f, 0.96f * alpha), 2.0f, true);
                    DrawLine(worldPoly[0], worldPoly[1], new Color(1f, 1f, 1f, 0.95f * alpha), 2.6f, true);
                }
            }

            private static Vector2[] BuildShardPoly(RandomNumberGenerator rng, float size)
            {
                var longTip = new Vector2(size * rng.RandfRange(0.9f, 1.35f), rng.RandfRange(-size * 0.18f, size * 0.18f));
                var backTop = new Vector2(-size * rng.RandfRange(0.55f, 0.9f), -size * rng.RandfRange(0.32f, 0.62f));
                var backBot = new Vector2(-size * rng.RandfRange(0.35f, 0.8f), size * rng.RandfRange(0.24f, 0.55f));

                if (rng.Randf() > 0.45f)
                {
                    var midSide = new Vector2(size * rng.RandfRange(0.05f, 0.45f), size * rng.RandfRange(0.28f, 0.55f));
                    return [longTip, backTop, backBot, midSide];
                }

                return [longTip, backTop, backBot];
            }
        }
    }
}
