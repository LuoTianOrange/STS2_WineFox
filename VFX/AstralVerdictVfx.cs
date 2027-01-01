using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2_WineFox.Utils;

namespace STS2_WineFox.VFX
{
    public static partial class AstralVerdictVfx
    {
        public static void PlayStarLance(Creature caster, Creature target)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null)
                return;

            var targetNode = target.GetCreatureNode();
            if (targetNode == null || !GodotObject.IsInstanceValid(targetNode))
                return;

            var impactPos = targetNode.VfxSpawnPosition + new Vector2(
                (float)GD.RandRange(-24.0, 24.0),
                (float)GD.RandRange(-18.0, 18.0));

            var lance = new StarLanceNode(impactPos) { ZIndex = 1 };
            container.AddChildSafely(lance);

            PixelVfxPrimitives.SpawnMuzzleFlash(
                container,
                impactPos,
                new Color(0.95f, 0.99f, 1f, 0.95f),
                new Color(0.42f, 0.80f, 1f, 0.78f),
                1.25f,
                0.22f);

            for (var i = 0; i < 6; i++)
            {
                var ang = Mathf.Tau * i / 6f + (float)GD.RandRange(-0.25, 0.25);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(110.0, 240.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container,
                    impactPos,
                    vel,
                    i % 2 == 0 ? Colors.White : new Color(0.48f, 0.86f, 1f, 0.95f),
                    1.25f,
                    0.32f,
                    gravity: 0f,
                    cross: true,
                    flicker: true);
            }
        }

        public static void PlayConvergenceBurst(Creature caster, IReadOnlyList<Creature> targets, int absorbedCount)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null)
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

        private sealed partial class StarLanceNode : Node2D
        {
            private readonly Vector2 _impact;
            private readonly Vector2 _start;
            private float _elapsed;
            private const float Duration = 0.28f;

            public StarLanceNode(Vector2 impact)
            {
                _impact = impact;
                _start = impact + new Vector2((float)GD.RandRange(-180.0, -90.0), (float)GD.RandRange(-520.0, -420.0));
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
                var headT = Mathf.Clamp(t * 2.8f, 0f, 1f);
                var tailT = Mathf.Clamp((t - 0.18f) * 1.4f, 0f, 1f);

                var head = _start.Lerp(_impact, headT);
                var tail = _start.Lerp(_impact, tailT);

                DrawLine(tail, head, new Color(0.38f, 0.78f, 1f, 0.42f * alpha), 14f * alpha + 2f, true);
                DrawLine(tail, head, new Color(0.86f, 0.96f, 1f, 0.88f * alpha), 5.5f * alpha + 1.5f, true);
                DrawLine(tail, head, new Color(1f, 1f, 1f, alpha), 2.4f, true);

                var ringR = Mathf.Lerp(12f, 68f, t);
                DrawArc(_impact, ringR, 0f, Mathf.Tau, 28, new Color(0.65f, 0.90f, 1f, 0.72f * alpha), 2.6f * alpha + 0.6f, true);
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
