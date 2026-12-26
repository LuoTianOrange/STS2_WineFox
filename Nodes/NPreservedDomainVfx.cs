using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2_WineFox.Powers;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace STS2_WineFox.Nodes
{
    [RegisterNodeAttachment(typeof(NCreature), AttachmentId,
        NodeName = NodeName,
        DuplicatePolicy = NodeAttachmentDuplicatePolicy.ReuseExistingByName,
        SetupTiming = NodeAttachmentSetupTiming.AfterAdd)]
    public partial class NPreservedDomainVfx : Node2D
    {
        public const string AttachmentId = "winefox_preserved_domain_vfx";
        public const string NodeName = "WineFoxPreservedDomainVfx";
#if DEBUG
        internal static bool DebugForcePreview { get; set; }
#endif

        private static readonly Color GroundOuterColor = new(0.95f, 0.80f, 0.42f, 0.58f);
        private static readonly Color GroundInnerColor = new(1f, 0.92f, 0.62f, 0.72f);
        private static readonly Color GroundGlowColor = new(0.98f, 0.74f, 0.26f, 0.24f);
        private static readonly Color SnakeGlowColor = new(0.98f, 0.74f, 0.24f, 0.58f);
        private static readonly Color SnakeMidColor = new(1f, 0.90f, 0.52f, 0.92f);
        private static readonly Color SnakeCoreColor = new(1f, 0.99f, 0.88f, 1f);
        private static readonly Color BackSnakeColor = new(0.88f, 0.72f, 0.38f, 0.48f);
        private static readonly Color EmberGoldColor = new(1f, 0.86f, 0.42f, 0.90f);

        private sealed class ActiveSnakeTrace
        {
            public required Node2D Root { get; init; }
            public required Vector2[] Points { get; init; }
            public required float[] CumulativeLengths { get; init; }
            public required float TotalLength { get; init; }
            public required float SnakeLength { get; init; }
            public required float Speed { get; init; }
            public required Line2D? GlowLine { get; init; }
            public required Line2D? MidLine { get; init; }
            public required Line2D CoreLine { get; init; }
            public required Sprite2D? HeadFlare { get; init; }
            public float HeadDistance;
        }

        private NCreature? _creatureNode;
        private Node2D? _domainRoot;
        private Node2D? _groundRoot;
        private Node2D? _groundInnerSpin;
        private Sprite2D? _groundGlow;
        private Node2D? _snakeLayer;
        private readonly List<ActiveSnakeTrace> _snakes = [];
        private bool _wasActive;
        private float _visibility;
        private float _elapsed;
        private float _snakeSpawnTimer;
        private float _sparkTimer;

        public override void _Ready()
        {
            if (GetParent() is not NCreature creature)
            {
                SetProcess(false);
                return;
            }

            _creatureNode = creature;
        }

        public override void _ExitTree()
        {
            ClearSnakes();
            if (_domainRoot != null && IsInstanceValid(_domainRoot))
                _domainRoot.QueueFreeSafely();
            _domainRoot = null;
            _groundRoot = null;
            _groundInnerSpin = null;
            _groundGlow = null;
            _snakeLayer = null;
        }

        private void EnsureDomainBuilt()
        {
            if (_domainRoot != null && IsInstanceValid(_domainRoot))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            if (backContainer == null || !IsInstanceValid(backContainer))
                return;

            _domainRoot = new Node2D
            {
                Name = "WineFoxPreservedDomainPattern",
                Visible = false,
                ZIndex = 0,
            };
            backContainer.AddChildSafely(_domainRoot);

            _groundRoot = new Node2D { Position = new Vector2(0f, -6f) };
            _domainRoot.AddChild(_groundRoot);
            BuildGroundArray(_groundRoot);

            _snakeLayer = new Node2D();
            _domainRoot.AddChild(_snakeLayer);
        }

        private void BuildGroundArray(Node2D parent)
        {
            _groundGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                GroundGlowColor,
                new Vector2(6.4f, 2.0f));
            parent.AddChild(_groundGlow);

            var floorSpace = new Node2D { Scale = new Vector2(1f, 0.31f) };
            parent.AddChild(floorSpace);

            var outerSquare = CreateGroundLine(3.6f, GroundOuterColor);
            outerSquare.Points = BuildRotatedSquare(176f, 0f);
            floorSpace.AddChild(outerSquare);

            var outerSquareInner = CreateGroundLine(2.0f, GroundInnerColor);
            outerSquareInner.Points = BuildRotatedSquare(160f, 0f);
            floorSpace.AddChild(outerSquareInner);

            var outerDiamond = CreateGroundLine(3.2f, GroundInnerColor);
            outerDiamond.Points = BuildRotatedSquare(174f, Mathf.Pi * 0.25f);
            floorSpace.AddChild(outerDiamond);

            for (var c = 0; c < 4; c++)
            {
                var ang = c * Mathf.Pi * 0.5f + Mathf.Pi * 0.25f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var perp = new Vector2(-dir.Y, dir.X);
                var corner = dir * 138f;
                var bracket = CreateGroundLine(2.6f, GroundInnerColor);
                bracket.Points =
                [
                    corner - dir * 32f - perp * 22f,
                    corner - perp * 22f,
                    corner + dir * 24f,
                    corner + perp * 22f,
                    corner - dir * 32f + perp * 22f,
                ];
                floorSpace.AddChild(bracket);
            }

            for (var a = 0; a < 4; a++)
            {
                var ang = a * Mathf.Pi * 0.5f;
                var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var p = new Vector2(-d.Y, d.X);
                var trace = CreateGroundLine(2.2f, GroundOuterColor);
                trace.Points =
                [
                    d * 78f,
                    d * 116f,
                    d * 130f + p * 14f,
                    d * 168f + p * 14f,
                ];
                floorSpace.AddChild(trace);
            }

            _groundInnerSpin = new Node2D();
            floorSpace.AddChild(_groundInnerSpin);

            var innerRing = CreateGroundLine(3.0f, GroundInnerColor);
            innerRing.Points = PixelVfxPrimitives.BuildPolygonRingPoints(102f, 102f, 32);
            _groundInnerSpin.AddChild(innerRing);

            var innerOct = CreateGroundLine(2.2f, GroundOuterColor);
            innerOct.Points = PixelVfxPrimitives.BuildPolygonRingPoints(74f, 74f, 8);
            _groundInnerSpin.AddChild(innerOct);

            var crossH = CreateGroundLine(2.0f, GroundOuterColor);
            crossH.Points = [new Vector2(-102f, 0f), new Vector2(102f, 0f)];
            _groundInnerSpin.AddChild(crossH);

            var crossV = CreateGroundLine(2.0f, GroundOuterColor);
            crossV.Points = [new Vector2(0f, -102f), new Vector2(0f, 102f)];
            _groundInnerSpin.AddChild(crossV);
        }

        public override void _Process(double delta)
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
            {
                if (_domainRoot != null && IsInstanceValid(_domainRoot))
                    _domainRoot.Visible = false;
                return;
            }

            var entity = _creatureNode.Entity;
            var active = entity is { IsAlive: true } && entity.HasPower<PreservedEnergyPower>();
#if DEBUG
            if (DebugForcePreview && entity is { IsAlive: true, IsPlayer: true })
                active = true;
#endif

            if (active && !_wasActive)
            {
                EnsureDomainBuilt();
                SpawnInitialBurstSnakes();
                _snakeSpawnTimer = 0.24f;
            }

            _wasActive = active;

            var dt = (float)delta;
            _visibility = active
                ? Mathf.Min(1f, _visibility + dt / 0.28f)
                : Mathf.Max(0f, _visibility - dt / 0.34f);

            if (_visibility <= 0.001f)
            {
                if (_domainRoot != null && IsInstanceValid(_domainRoot))
                    _domainRoot.Visible = false;
                ClearSnakes();
                return;
            }

            EnsureDomainBuilt();
            if (_domainRoot == null || !IsInstanceValid(_domainRoot))
                return;

            _domainRoot.Visible = true;
            _elapsed += dt;

            _domainRoot.GlobalPosition = _creatureNode.GlobalPosition;
            _domainRoot.Scale = Vector2.One * PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);

            if (_groundInnerSpin != null)
                _groundInnerSpin.Rotation = _elapsed * 0.24f;
            if (_groundGlow != null)
            {
                var pulse = 0.90f + 0.14f * Mathf.Sin(_elapsed * 2.5f);
                _groundGlow.Scale = new Vector2(6.4f, 2.0f) * pulse;
            }
            if (_groundRoot != null)
                _groundRoot.Modulate = new Color(1f, 1f, 1f, 0.82f + 0.18f * Mathf.Sin(_elapsed * 2.2f));

            UpdateSnakes(dt);
            _domainRoot.Modulate = new Color(1f, 1f, 1f, _visibility);

            if (!active)
                return;

            _snakeSpawnTimer -= dt;
            if (_snakeSpawnTimer <= 0f)
            {
                _snakeSpawnTimer = (float)GD.RandRange(0.24, 0.42);
                if (_snakes.Count < 7)
                    SpawnRandomSnake();
            }

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.20f;
                EmitGoldenSpark();
            }
        }

        private void SpawnInitialBurstSnakes()
        {
            if (_snakeLayer == null || !IsInstanceValid(_snakeLayer))
                return;

            SpawnSteppedSnake(isBackground: false, sideBias: -1);
            SpawnSteppedSnake(isBackground: false, sideBias: 1);
            SpawnVerticalPillarSnake();
        }

        private void SpawnRandomSnake()
        {
            var roll = GD.Randf();
            if (roll < 0.28f)
                SpawnVerticalPillarSnake();
            else if (roll < 0.60f)
                SpawnSteppedSnake(isBackground: true, sideBias: 0);
            else
                SpawnSteppedSnake(isBackground: false, sideBias: 0);
        }

        private void SpawnSteppedSnake(bool isBackground, int sideBias)
        {
            if (_snakeLayer == null || !IsInstanceValid(_snakeLayer))
                return;

            var startX = sideBias switch
            {
                < 0 => (float)GD.RandRange(-190.0, -55.0),
                > 0 => (float)GD.RandRange(55.0, 190.0),
                _ => (float)GD.RandRange(-195.0, 195.0),
            };
            var startY = (float)GD.RandRange(-36.0, 18.0);
            var dirX = startX < 0f ? 1f : -1f;
            if (GD.Randf() < 0.35f)
                dirX = -dirX;

            var pts = new List<Vector2>(6) { new(startX, startY) };
            var cur = pts[0];
            var mainStep1 = (float)GD.RandRange(95.0, 155.0);
            cur += new Vector2(dirX * mainStep1, -mainStep1);
            pts.Add(cur);

            var jog1 = (float)GD.RandRange(22.0, 44.0);
            var jogUp = GD.Randf() < 0.55f ? -1f : 1f;
            cur += new Vector2(-dirX * jog1, jogUp * jog1);
            pts.Add(cur);

            var mainStep2 = (float)GD.RandRange(95.0, 150.0);
            cur += new Vector2(dirX * mainStep2, -mainStep2);
            pts.Add(cur);

            if (GD.Randf() < 0.65f)
            {
                var jog2 = (float)GD.RandRange(20.0, 38.0);
                cur += new Vector2(-dirX * jog2, -jog2);
                pts.Add(cur);

                var mainStep3 = (float)GD.RandRange(65.0, 115.0);
                cur += new Vector2(dirX * mainStep3, -mainStep3);
                pts.Add(cur);
            }

            CreateSnakeFromPath(
                pts.ToArray(),
                isBackground,
                snakeLengthRatio: (float)GD.RandRange(0.42, 0.58),
                speed: (float)GD.RandRange(360.0, 500.0));
        }

        private void SpawnVerticalPillarSnake()
        {
            if (_snakeLayer == null || !IsInstanceValid(_snakeLayer))
                return;

            var x = (float)GD.RandRange(-185.0, 185.0);
            var startY = (float)GD.RandRange(-24.0, 22.0);
            var height = (float)GD.RandRange(290.0, 410.0);
            Vector2[] pts = [new(x, startY), new(x, startY - height)];

            CreateSnakeFromPath(
                pts,
                isBackground: false,
                snakeLengthRatio: (float)GD.RandRange(0.45, 0.62),
                speed: (float)GD.RandRange(420.0, 580.0));
        }

        private void CreateSnakeFromPath(Vector2[] pts, bool isBackground, float snakeLengthRatio, float speed)
        {
            if (_snakeLayer == null || !IsInstanceValid(_snakeLayer) || pts.Length < 2)
                return;

            var (cum, total) = ComputePathLengths(pts);
            if (total < 40f)
                return;

            var root = new Node2D();
            _snakeLayer.AddChild(root);

            Line2D? glow = null;
            Line2D? mid = null;
            Line2D core;
            Sprite2D? headFlare = null;

            if (isBackground)
            {
                core = CreateSnakeLine(4.5f, BackSnakeColor);
                root.AddChild(core);
            }
            else
            {
                glow = CreateSnakeLine(14f, SnakeGlowColor);
                mid = CreateSnakeLine(6.2f, SnakeMidColor);
                core = CreateSnakeLine(2.8f, SnakeCoreColor);
                headFlare = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.FlareTexture,
                    SnakeCoreColor,
                    Vector2.One * 0.68f);

                root.AddChild(glow);
                root.AddChild(mid);
                root.AddChild(core);
                root.AddChild(headFlare);
            }

            _snakes.Add(new ActiveSnakeTrace
            {
                Root = root,
                Points = pts,
                CumulativeLengths = cum,
                TotalLength = total,
                SnakeLength = total * snakeLengthRatio,
                Speed = speed,
                GlowLine = glow,
                MidLine = mid,
                CoreLine = core,
                HeadFlare = headFlare,
                HeadDistance = 0f,
            });
        }

        private void UpdateSnakes(float dt)
        {
            for (var i = _snakes.Count - 1; i >= 0; i--)
            {
                var snake = _snakes[i];
                if (!IsInstanceValid(snake.Root))
                {
                    _snakes.RemoveAt(i);
                    continue;
                }

                snake.HeadDistance += snake.Speed * dt;
                var tailDistance = snake.HeadDistance - snake.SnakeLength;
                if (tailDistance >= snake.TotalLength)
                {
                    snake.Root.QueueFreeSafely();
                    _snakes.RemoveAt(i);
                    continue;
                }

                var seg = SlicePolylineRange(snake.Points, snake.CumulativeLengths, tailDistance, snake.HeadDistance);
                snake.CoreLine.Points = seg;
                if (snake.MidLine != null)
                    snake.MidLine.Points = seg;
                if (snake.GlowLine != null)
                    snake.GlowLine.Points = seg;

                var endFade = snake.HeadDistance > snake.TotalLength
                    ? Mathf.Clamp(1f - (snake.HeadDistance - snake.TotalLength) / snake.SnakeLength, 0f, 1f)
                    : 1f;
                snake.Root.Modulate = new Color(1f, 1f, 1f, endFade);

                if (snake.HeadFlare != null)
                {
                    if (seg.Length >= 2 && snake.HeadDistance < snake.TotalLength)
                    {
                        snake.HeadFlare.Visible = true;
                        snake.HeadFlare.Position = seg[^1];
                        snake.HeadFlare.Rotation = _elapsed * 3.2f;
                    }
                    else
                    {
                        snake.HeadFlare.Visible = false;
                    }
                }
            }
        }

        private void ClearSnakes()
        {
            foreach (var snake in _snakes)
            {
                if (IsInstanceValid(snake.Root))
                    snake.Root.QueueFreeSafely();
            }

            _snakes.Clear();
        }

        private void EmitGoldenSpark()
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || _creatureNode == null || !IsInstanceValid(_creatureNode))
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);
            var basePos = _creatureNode.GlobalPosition + new Vector2(
                (float)GD.RandRange(-145.0, 145.0) * scale,
                (float)GD.RandRange(-45.0, 12.0) * scale);
            var vel = new Vector2(
                (float)GD.RandRange(-22.0, 22.0) * scale,
                (float)GD.RandRange(-140.0, -60.0) * scale);
            var color = GD.Randf() < 0.65f ? EmberGoldColor : SnakeCoreColor;

            PixelVfxPrimitives.SpawnPixelSpark(
                container,
                basePos,
                vel,
                color,
                (float)GD.RandRange(0.95, 1.55),
                (float)GD.RandRange(0.50, 0.88),
                gravity: -18f,
                cross: GD.Randf() < 0.5f,
                flicker: true);
        }

        private static Line2D CreateGroundLine(float width, Color color)
        {
            return new Line2D
            {
                Width = width,
                DefaultColor = color,
                JointMode = Line2D.LineJointMode.Sharp,
                BeginCapMode = Line2D.LineCapMode.None,
                EndCapMode = Line2D.LineCapMode.None,
                Material = PixelVfxPrimitives.AdditiveMaterial,
            };
        }

        private static Line2D CreateSnakeLine(float width, Color color)
        {
            var tailZero = new Color(color.R, color.G, color.B, 0f);
            var midSoft = new Color(color.R, color.G, color.B, color.A * 0.65f);
            var gradient = new Gradient
            {
                Offsets = [0f, 0.30f, 0.85f, 1f],
                Colors = [tailZero, midSoft, color, color],
            };

            return new Line2D
            {
                Width = width,
                Gradient = gradient,
                JointMode = Line2D.LineJointMode.Sharp,
                BeginCapMode = Line2D.LineCapMode.None,
                EndCapMode = Line2D.LineCapMode.None,
                Material = PixelVfxPrimitives.AdditiveMaterial,
            };
        }

        private static Vector2[] BuildRotatedSquare(float radius, float rotation)
        {
            var pts = new Vector2[5];
            for (var i = 0; i <= 4; i++)
            {
                var ang = rotation + i * Mathf.Pi * 0.5f;
                pts[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
            }

            return pts;
        }

        private static (float[] Cumulative, float Total) ComputePathLengths(Vector2[] pts)
        {
            var cum = new float[pts.Length];
            var total = 0f;
            for (var i = 1; i < pts.Length; i++)
            {
                total += pts[i - 1].DistanceTo(pts[i]);
                cum[i] = total;
            }

            return (cum, total);
        }

        private static Vector2[] SlicePolylineRange(Vector2[] pts, float[] cum, float startDist, float endDist)
        {
            if (pts.Length < 2)
                return [];

            var total = cum[^1];
            var s = Mathf.Clamp(startDist, 0f, total);
            var e = Mathf.Clamp(endDist, 0f, total);
            if (e - s <= 1f)
                return [];

            var result = new List<Vector2>(pts.Length + 2) { SamplePolyline(pts, cum, s) };
            for (var i = 1; i < pts.Length - 1; i++)
            {
                if (cum[i] > s && cum[i] < e)
                    result.Add(pts[i]);
            }

            result.Add(SamplePolyline(pts, cum, e));
            return result.ToArray();
        }

        private static Vector2 SamplePolyline(Vector2[] pts, float[] cum, float targetDist)
        {
            if (pts.Length == 0)
                return Vector2.Zero;
            if (pts.Length == 1 || targetDist <= 0f)
                return pts[0];

            for (var i = 1; i < pts.Length; i++)
            {
                if (cum[i] >= targetDist)
                {
                    var segLen = cum[i] - cum[i - 1];
                    var frac = segLen > 0.001f ? (targetDist - cum[i - 1]) / segLen : 0f;
                    return pts[i - 1].Lerp(pts[i], Mathf.Clamp(frac, 0f, 1f));
                }
            }

            return pts[^1];
        }
    }
}
