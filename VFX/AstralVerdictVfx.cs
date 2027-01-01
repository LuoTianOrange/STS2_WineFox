using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static partial class AstralVerdictVfx
    {
        public static void PlayCastAurora(
            Creature caster,
            IReadOnlyList<Creature> targets,
            int hitCount,
            float interval = 0.08f)
        {
            var room = NCombatRoom.Instance;
            var frontContainer = room?.CombatVfxContainer;
            var backContainer = room?.BackCombatVfxContainer ?? frontContainer;
            if (frontContainer == null || !GodotObject.IsInstanceValid(frontContainer))
                return;

            var casterNode = caster.GetCreatureNode();
            var staffOrigin = casterNode != null && GodotObject.IsInstanceValid(casterNode)
                ? MagicWandVfxOrigin.Resolve(casterNode)
                : Vector2.Zero;

            var center = Vector2.Zero;
            var count = 0;
            foreach (var t in targets)
            {
                var node = t.GetCreatureNode();
                if (node != null && GodotObject.IsInstanceValid(node))
                {
                    center += node.VfxSpawnPosition;
                    count++;
                }
            }

            if (count == 0)
                center = staffOrigin + new Vector2(460f, -40f);
            else
                center /= count;

            var skyCenter = center + new Vector2(-45f, -290f);
            var duration = Math.Clamp(0.45f + Math.Max(1, hitCount) * interval + 0.42f, 0.95f, 2.8f);

            if (backContainer != null && GodotObject.IsInstanceValid(backContainer))
            {
                var aurora = new AstralAuroraSkyNode(skyCenter, duration) { ZIndex = 0 };
                backContainer.AddChildSafely(aurora);
            }

            var beacon = new StaffStarBeaconNode(staffOrigin, skyCenter, duration) { ZIndex = 1 };
            frontContainer.AddChildSafely(beacon);

            PixelVfxPrimitives.SpawnMuzzleFlash(
                frontContainer,
                staffOrigin,
                new Color(0.92f, 0.98f, 1f, 0.95f),
                new Color(0.28f, 0.68f, 1f, 0.80f),
                1.35f,
                0.24f);
        }

        public static void PlayStarLance(Creature caster, Creature target)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var targetNode = target.GetCreatureNode();
            if (targetNode == null || !GodotObject.IsInstanceValid(targetNode))
                return;

            var impactPos = targetNode.VfxSpawnPosition + new Vector2(
                (float)GD.RandRange(-28.0, 28.0),
                (float)GD.RandRange(-20.0, 18.0));

            var lance = new StarLanceNode(impactPos) { ZIndex = 1 };
            container.AddChildSafely(lance);

            PixelVfxPrimitives.SpawnMuzzleFlash(
                container,
                impactPos,
                new Color(0.96f, 0.99f, 1f, 0.96f),
                new Color(0.32f, 0.74f, 1f, 0.82f),
                1.38f,
                0.24f);

            PixelVfxPrimitives.SpawnGroundShockwave(
                container,
                impactPos + new Vector2(0f, 18f),
                new Color(0.45f, 0.86f, 1f, 0.82f),
                96f,
                26f,
                0.26f,
                3.2f,
                0.20f);

            for (var i = 0; i < 7; i++)
            {
                var ang = Mathf.Tau * i / 7f + (float)GD.RandRange(-0.28, 0.28);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(125.0, 270.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    impactPos,
                    vel,
                    i % 3 == 0
                        ? Colors.White
                        : i % 3 == 1
                            ? new Color(0.48f, 0.88f, 1f, 0.96f)
                            : new Color(0.35f, 0.95f, 0.85f, 0.90f),
                    (float)GD.RandRange(1.0, 1.5),
                    (float)GD.RandRange(0.26, 0.42),
                    gravity: 40f,
                    cross: i % 2 == 0,
                    flicker: true);
            }

            NGame.Instance?.ScreenShake(ShakeStrength.VeryWeak, ShakeDuration.Short);
        }

        public static void PlayPreviewBarrage(Creature caster, IReadOnlyList<Creature> targets, int hitCount = 6)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container) || targets.Count == 0)
                return;

            var interval = Math.Clamp(0.11f - hitCount * 0.005f, 0.055f, 0.10f);
            PlayCastAurora(caster, targets, hitCount, interval);

            var driver = new PreviewBarrageDriver(caster, targets, hitCount, interval);
            container.AddChildSafely(driver);
        }

        public static void PlayConvergenceBurst(Creature caster, IReadOnlyList<Creature> targets, int absorbedCount)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            var casterNode = caster.GetCreatureNode();
            var origin = casterNode != null && GodotObject.IsInstanceValid(casterNode)
                ? MagicWandVfxOrigin.Resolve(casterNode)
                : Vector2.Zero;

            var targetPos = targets.Count > 0 && targets[0].GetCreatureNode() is { } tNode && GodotObject.IsInstanceValid(tNode)
                ? tNode.VfxSpawnPosition
                : origin + new Vector2(440f, 0f);

            var burst = new ConvergenceBurstNode(origin, targetPos, Math.Max(1, absorbedCount)) { ZIndex = 1 };
            container.AddChildSafely(burst);

            PixelVfxPrimitives.SpawnMuzzleFlash(
                container,
                targetPos,
                new Color(1f, 0.98f, 0.88f, 0.96f),
                new Color(1f, 0.82f, 0.36f, 0.82f),
                1.55f + absorbedCount * 0.14f,
                0.32f);
        }

        private sealed partial class PreviewBarrageDriver : Node
        {
            private readonly Creature _caster;
            private readonly IReadOnlyList<Creature> _targets;
            private readonly int _totalHits;
            private readonly float _interval;
            private float _timer = 0.06f;
            private int _fired;

            public PreviewBarrageDriver(Creature caster, IReadOnlyList<Creature> targets, int totalHits, float interval)
            {
                _caster = caster;
                _targets = targets;
                _totalHits = totalHits;
                _interval = interval;
            }

            public override void _Process(double delta)
            {
                _timer -= (float)delta;
                if (_timer > 0f)
                    return;

                var alive = _targets.Where(t => t.IsAlive).ToList();
                if (alive.Count == 0 || _fired >= _totalHits)
                {
                    this.QueueFreeSafely();
                    return;
                }

                var pick = alive[(int)(GD.Randi() % (uint)alive.Count)];
                PlayStarLance(_caster, pick);
                _fired++;
                _timer = _interval;

                if (_fired >= _totalHits)
                    this.QueueFreeSafely();
            }
        }

        private sealed partial class AstralAuroraSkyNode : Node2D
        {
            private readonly float _duration;
            private float _elapsed;
            private readonly Vector2[] _ribbonBuf = new Vector2[24];
            private readonly (Vector2 Offset, float Phase, float Size)[] _stars;

            public AstralAuroraSkyNode(Vector2 skyCenter, float duration)
            {
                GlobalPosition = skyCenter;
                _duration = duration;

                var rng = new RandomNumberGenerator();
                rng.Randomize();
                _stars = new (Vector2, float, float)[22];
                for (var i = 0; i < _stars.Length; i++)
                {
                    _stars[i] = (
                        new Vector2(rng.RandfRange(-290f, 290f), rng.RandfRange(-115f, 115f)),
                        rng.RandfRange(0f, Mathf.Tau),
                        rng.RandfRange(1.6f, 4.2f));
                }
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= _duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var fadeIn = Mathf.Clamp(_elapsed / 0.20f, 0f, 1f);
                var fadeOut = Mathf.Clamp((_duration - _elapsed) / 0.34f, 0f, 1f);
                var alpha = fadeIn * fadeOut;
                if (alpha <= 0.005f)
                    return;

                var expand = Mathf.Lerp(0.45f, 1f, 1f - Mathf.Pow(1f - fadeIn, 3f));

                DrawCircle(Vector2.Zero, 260f * expand, new Color(0.03f, 0.07f, 0.18f, 0.34f * alpha));
                DrawCircle(Vector2.Zero, 170f * expand, new Color(0.05f, 0.14f, 0.32f, 0.32f * alpha));

                for (var band = 0; band < 3; band++)
                {
                    var yOff = (band - 1) * 34f;
                    var col = band == 1
                        ? new Color(0.18f, 0.72f, 0.68f, 0.26f * alpha)
                        : new Color(0.16f, 0.44f, 0.88f, 0.24f * alpha);

                    for (var i = 0; i < _ribbonBuf.Length; i++)
                    {
                        var f = (float)i / (_ribbonBuf.Length - 1);
                        var x = Mathf.Lerp(-275f, 275f, f) * expand;
                        var wave = Mathf.Sin(f * Mathf.Tau * 1.4f + _elapsed * (2.6f + band * 0.7f) + band * 1.5f) * (16f + band * 6f);
                        _ribbonBuf[i] = new Vector2(x, yOff + wave);
                    }

                    DrawPolyline(_ribbonBuf, col, 18f - band * 3f, true);
                    DrawPolyline(_ribbonBuf, new Color(0.68f, 0.94f, 1f, 0.32f * alpha), 2.2f, true);
                }

                var ringRx = 185f * expand;
                var ringRy = 48f * expand;
                var rot = _elapsed * 1.15f;
                DrawAstrolabeEllipse(ringRx, ringRy, rot, 0.80f * alpha);
                DrawAstrolabeEllipse(ringRx * 0.66f, ringRy * 0.66f, -rot * 1.45f, 0.62f * alpha);

                for (var i = 0; i < _stars.Length; i++)
                {
                    var st = _stars[i];
                    var twinkle = 0.45f + 0.55f * Mathf.Sin(_elapsed * 7.5f + st.Phase);
                    var pos = st.Offset * expand;
                    var sz = st.Size * twinkle;
                    var sc = new Color(0.82f, 0.96f, 1f, 0.82f * twinkle * alpha);
                    DrawLine(pos - new Vector2(sz * 1.6f, 0f), pos + new Vector2(sz * 1.6f, 0f), sc, 1.3f, true);
                    DrawLine(pos - new Vector2(0f, sz * 1.6f), pos + new Vector2(0f, sz * 1.6f), sc, 1.3f, true);
                }
            }

            private void DrawAstrolabeEllipse(float rx, float ry, float phase, float alpha)
            {
                const int segs = 36;
                var prev = Vector2.Zero;
                for (var i = 0; i <= segs; i++)
                {
                    var a = Mathf.Tau * i / segs;
                    var pt = new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    if (i > 0)
                        DrawLine(prev, pt, new Color(0.56f, 0.88f, 1f, alpha), 1.8f, true);
                    prev = pt;
                }

                for (var k = 0; k < 6; k++)
                {
                    var a1 = phase + Mathf.Tau * k / 6f;
                    var a2 = phase + Mathf.Tau * ((k + 2) % 6) / 6f;
                    var p1 = new Vector2(Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry);
                    var p2 = new Vector2(Mathf.Cos(a2) * rx, Mathf.Sin(a2) * ry);
                    DrawLine(p1, p2, new Color(0.42f, 0.82f, 1f, alpha * 0.58f), 1.3f, true);
                }
            }
        }

        private sealed partial class StaffStarBeaconNode : Node2D
        {
            private readonly Vector2 _origin;
            private readonly Vector2 _skyCenter;
            private readonly float _duration;
            private float _elapsed;

            public StaffStarBeaconNode(Vector2 origin, Vector2 skyCenter, float duration)
            {
                _origin = origin;
                _skyCenter = skyCenter;
                _duration = Math.Min(0.42f, duration);
                GlobalPosition = Vector2.Zero;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                if (_elapsed >= _duration)
                {
                    this.QueueFreeSafely();
                    return;
                }

                QueueRedraw();
            }

            public override void _Draw()
            {
                var t = Mathf.Clamp(_elapsed / _duration, 0f, 1f);
                var alpha = 1f - t * t;
                var tip = _origin.Lerp(_skyCenter, Mathf.Clamp(t * 2.2f, 0f, 1f));

                DrawLine(_origin, tip, new Color(0.28f, 0.70f, 1f, 0.34f * alpha), 16f * alpha + 2f, true);
                DrawLine(_origin, tip, new Color(0.84f, 0.96f, 1f, 0.90f * alpha), 4.2f * alpha + 1.2f, true);
                DrawCircle(_origin, Mathf.Lerp(26f, 6f, t), new Color(0.75f, 0.95f, 1f, 0.65f * alpha));
            }
        }

        private sealed partial class StarLanceNode : Node2D
        {
            private readonly Vector2 _impact;
            private readonly Vector2 _start;
            private readonly Vector2 _dir;
            private readonly Vector2 _perp;
            private readonly float _crystalAngle;
            private float _elapsed;
            private const float Duration = 0.34f;

            public StarLanceNode(Vector2 impact)
            {
                _impact = impact;
                _start = impact + new Vector2((float)GD.RandRange(-210.0, -95.0), (float)GD.RandRange(-540.0, -430.0));
                _dir = (_impact - _start).Normalized();
                _perp = new Vector2(-_dir.Y, _dir.X);
                _crystalAngle = (float)GD.RandRange(-0.35, 0.35);
                GlobalPosition = Vector2.Zero;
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
                var headT = Mathf.Clamp(t * 3.1f, 0f, 1f);
                var tailT = Mathf.Clamp((t - 0.14f) * 1.35f, 0f, 1f);

                var head = _start.Lerp(_impact, headT);
                var tail = _start.Lerp(_impact, tailT);

                DrawLine(tail, head, new Color(0.18f, 0.56f, 0.96f, 0.34f * alpha), 18f * alpha + 2.5f, true);
                DrawLine(tail, head, new Color(0.45f, 0.88f, 1f, 0.72f * alpha), 7.5f * alpha + 1.8f, true);
                DrawLine(tail, head, new Color(1f, 1f, 1f, 0.98f * alpha), 2.8f, true);

                var spearLen = 44f * (1f - t * 0.45f);
                var spearHalfW = 9.5f * (1f - t * 0.35f);
                Vector2[] spearHead =
                [
                    head + _dir * (spearLen * 0.45f),
                    head - _dir * (spearLen * 0.25f) + _perp * spearHalfW,
                    head - _dir * spearLen,
                    head - _dir * (spearLen * 0.25f) - _perp * spearHalfW,
                ];
                DrawColoredPolygon(spearHead, new Color(0.88f, 0.97f, 1f, 0.95f * alpha));

                if (headT >= 0.88f)
                {
                    var impactT = Mathf.Clamp((t - 0.28f) / 0.72f, 0f, 1f);
                    var impactAlpha = (1f - impactT) * (1f - impactT);
                    var crossLen = Mathf.Lerp(26f, 88f, 1f - Mathf.Pow(1f - impactT, 2.4f));
                    var c1 = new Vector2(Mathf.Cos(_crystalAngle), Mathf.Sin(_crystalAngle));
                    var c2 = new Vector2(-c1.Y, c1.X);

                    DrawLine(_impact - c1 * crossLen, _impact + c1 * crossLen, new Color(0.45f, 0.88f, 1f, 0.65f * impactAlpha), 4.5f * impactAlpha + 1f, true);
                    DrawLine(_impact - c1 * crossLen * 0.85f, _impact + c1 * crossLen * 0.85f, new Color(1f, 1f, 1f, 0.95f * impactAlpha), 1.8f, true);
                    DrawLine(_impact - c2 * crossLen * 0.75f, _impact + c2 * crossLen * 0.75f, new Color(0.35f, 0.94f, 0.86f, 0.60f * impactAlpha), 3.6f * impactAlpha + 0.8f, true);
                    DrawLine(_impact - c2 * crossLen * 0.65f, _impact + c2 * crossLen * 0.65f, new Color(1f, 1f, 1f, 0.92f * impactAlpha), 1.6f, true);

                    var ringR = Mathf.Lerp(14f, 78f, impactT);
                    DrawArc(_impact, ringR, 0f, Mathf.Tau, 28, new Color(0.58f, 0.92f, 1f, 0.76f * impactAlpha), 2.8f * impactAlpha + 0.6f, true);
                }
            }
        }

        private sealed partial class ConvergenceBurstNode : Node2D
        {
            private readonly Vector2 _origin;
            private readonly Vector2 _target;
            private readonly int _count;
            private float _elapsed;
            private const float Duration = 0.44f;

            public ConvergenceBurstNode(Vector2 origin, Vector2 target, int count)
            {
                _origin = origin;
                _target = target;
                _count = count;
                GlobalPosition = Vector2.Zero;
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
                var fade = 1f - t * t;
                var dir = (_target - _origin).Normalized();
                var perp = new Vector2(-dir.Y, dir.X);

                var ribbonCount = Math.Clamp(_count + 2, 3, 7);
                for (var i = 0; i < ribbonCount; i++)
                {
                    var hue = ((float)i / ribbonCount + _elapsed * 1.4f) % 1f;
                    var col = Color.FromHsv(hue, 0.68f, 1f, 0.78f * fade);
                    var amp = (18f + i * 7f) * (1f - t * 0.65f);
                    var pts = new Vector2[14];
                    for (var s = 0; s < pts.Length; s++)
                    {
                        var f = (float)s / (pts.Length - 1);
                        var env = Mathf.Sin(f * Mathf.Pi);
                        var wave = Mathf.Sin(f * Mathf.Tau * 1.5f + i * 1.1f - _elapsed * 14f) * amp * env;
                        pts[s] = _origin.Lerp(_target, f) + perp * wave;
                    }

                    DrawPolyline(pts, col, 3.2f * fade + 1f, true);
                }

                DrawLine(_origin, _target, new Color(1f, 0.88f, 0.45f, 0.50f * fade), 18f * fade + 3f, true);
                DrawLine(_origin, _target, new Color(1f, 1f, 1f, 0.96f * fade), 5.5f * fade + 1.5f, true);

                var ringR = Mathf.Lerp(18f, 118f, 1f - Mathf.Pow(1f - t, 3f));
                DrawArc(_target, ringR, 0f, Mathf.Tau, 36, new Color(1f, 0.92f, 0.58f, 0.85f * fade), 3.4f * fade + 0.8f, true);
            }
        }
    }
}
