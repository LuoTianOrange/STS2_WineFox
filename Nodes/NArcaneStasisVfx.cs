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
    public partial class NArcaneStasisVfx : Node2D
    {
        public const string AttachmentId = "winefox_arcane_stasis_vfx";
        public const string NodeName = "WineFoxArcaneStasisVfx";
#if DEBUG
        internal static bool DebugForcePreview { get; set; }
#endif

        private static readonly Vector3[] UnitVertices =
        [
            new(-1f, -1f, -1f),
            new(1f, -1f, -1f),
            new(1f, 1f, -1f),
            new(-1f, 1f, -1f),
            new(-1f, -1f, 1f),
            new(1f, -1f, 1f),
            new(1f, 1f, 1f),
            new(-1f, 1f, 1f),
        ];

        private static readonly (int A, int B, int FaceA, int FaceB)[] CubeEdges =
        [
            (0, 1, 0, 2), (1, 2, 0, 5), (2, 3, 0, 3), (3, 0, 0, 4),
            (4, 5, 1, 2), (5, 6, 1, 5), (6, 7, 1, 3), (7, 4, 1, 4),
            (0, 4, 2, 4), (1, 5, 2, 5), (2, 6, 3, 5), (3, 7, 3, 4),
        ];

        private static readonly int[][] CubeFaces =
        [
            [0, 3, 2, 1],
            [4, 5, 6, 7],
            [0, 1, 5, 4],
            [3, 7, 6, 2],
            [0, 4, 7, 3],
            [1, 2, 6, 5],
        ];

        private static readonly Vector3[] FaceNormals =
        [
            new(0f, 0f, -1f),
            new(0f, 0f, 1f),
            new(0f, -1f, 0f),
            new(0f, 1f, 0f),
            new(-1f, 0f, 0f),
            new(1f, 0f, 0f),
        ];

        private static readonly Color BackFaceColor = new(0.10f, 0.44f, 0.88f, 0.28f);
        private static readonly Color FrontFaceColor = new(0.36f, 0.88f, 1f, 0.14f);
        private static readonly Color BackEdgeColor = new(0.24f, 0.72f, 1f, 0.48f);
        private static readonly Color FrontEdgeGlow = new(0.24f, 0.86f, 1f, 0.72f);
        private static readonly Color FrontEdgeCore = new(0.92f, 0.99f, 1f, 0.98f);
        private static readonly Color InnerCoreColor = new(0.45f, 0.94f, 1f, 0.42f);
        private static readonly Color ShardFillColor = new(0.32f, 0.82f, 1f, 0.78f);
        private static readonly Color ShardRimColor = new(0.92f, 0.99f, 1f, 0.95f);

        private NCreature? _creatureNode;
        private Node2D? _backRoot;
        private Node2D? _frontRoot;
        private Polygon2D[] _backFaces = [];
        private Polygon2D[] _frontFaces = [];
        private Line2D[] _backEdges = [];
        private Line2D[] _frontEdgeGlows = [];
        private Line2D[] _frontEdgeCores = [];
        private Line2D[] _innerEdges = [];
        private Sprite2D[] _vertexFlares = [];
        private Node2D[] _floatingShards = [];
        private float[] _shardAngles = [];
        private float[] _shardRadii = [];
        private float[] _shardHeights = [];
        private Line2D? _floorHex;
        private Sprite2D? _centerGlow;

        private bool _wasActive;
        private float _visibility;
        private float _clampProgress;
        private float _elapsed;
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
            if (_backRoot != null && IsInstanceValid(_backRoot))
                _backRoot.QueueFreeSafely();
            if (_frontRoot != null && IsInstanceValid(_frontRoot))
                _frontRoot.QueueFreeSafely();
            _backRoot = null;
            _frontRoot = null;
        }

        private void EnsureLayersBuilt()
        {
            if (_backRoot != null && IsInstanceValid(_backRoot)
                && _frontRoot != null && IsInstanceValid(_frontRoot))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            var frontContainer = NCombatRoom.Instance?.CombatVfxContainer;
            if (backContainer == null || frontContainer == null
                || !IsInstanceValid(backContainer) || !IsInstanceValid(frontContainer))
                return;

            _backRoot = new Node2D
            {
                Name = "WineFoxArcaneStasisBack",
                Visible = false,
                ZIndex = 0,
            };
            backContainer.AddChildSafely(_backRoot);

            _frontRoot = new Node2D
            {
                Name = "WineFoxArcaneStasisFront",
                Visible = false,
                ZIndex = 34,
            };
            frontContainer.AddChildSafely(_frontRoot);

            _floorHex = PixelVfxPrimitives.CreateAdditiveLine(3.2f, BackEdgeColor, FrontEdgeGlow, false, 0);
            _backRoot.AddChild(_floorHex);

            _centerGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                new Color(0.22f, 0.78f, 1f, 0.34f),
                Vector2.One * 3.8f);
            _backRoot.AddChild(_centerGlow);

            _backFaces = new Polygon2D[CubeFaces.Length];
            _frontFaces = new Polygon2D[CubeFaces.Length];
            for (var f = 0; f < CubeFaces.Length; f++)
            {
                var bf = new Polygon2D { Color = BackFaceColor };
                var ff = new Polygon2D
                {
                    Color = FrontFaceColor,
                    Material = PixelVfxPrimitives.AdditiveMaterial,
                };
                _backRoot.AddChild(bf);
                _frontRoot.AddChild(ff);
                _backFaces[f] = bf;
                _frontFaces[f] = ff;
            }

            _backEdges = new Line2D[CubeEdges.Length];
            _frontEdgeGlows = new Line2D[CubeEdges.Length];
            _frontEdgeCores = new Line2D[CubeEdges.Length];
            _innerEdges = new Line2D[CubeEdges.Length];
            for (var e = 0; e < CubeEdges.Length; e++)
            {
                var be = PixelVfxPrimitives.CreateAdditiveLine(3.2f, BackEdgeColor, BackEdgeColor, false, 0);
                var fg = PixelVfxPrimitives.CreateAdditiveLine(10.5f, FrontEdgeGlow, FrontEdgeGlow, false, 34);
                var fc = PixelVfxPrimitives.CreateAdditiveLine(3.2f, FrontEdgeCore, FrontEdgeCore, false, 35);
                var ie = PixelVfxPrimitives.CreateAdditiveLine(2.2f, InnerCoreColor, InnerCoreColor, false, 0);

                _backRoot.AddChild(ie);
                _backRoot.AddChild(be);
                _frontRoot.AddChild(fg);
                _frontRoot.AddChild(fc);

                _backEdges[e] = be;
                _frontEdgeGlows[e] = fg;
                _frontEdgeCores[e] = fc;
                _innerEdges[e] = ie;
            }

            _vertexFlares = new Sprite2D[UnitVertices.Length];
            for (var v = 0; v < UnitVertices.Length; v++)
            {
                var flare = PixelVfxPrimitives.CreateAdditiveSprite(
                    PixelVfxPrimitives.FlareTexture, FrontEdgeCore, Vector2.One * 0.42f);
                _frontRoot.AddChild(flare);
                _vertexFlares[v] = flare;
            }

            const int shardCount = 7;
            _floatingShards = new Node2D[shardCount];
            _shardAngles = new float[shardCount];
            _shardRadii = new float[shardCount];
            _shardHeights = new float[shardCount];
            for (var s = 0; s < shardCount; s++)
            {
                var shard = new Node2D { Rotation = (float)GD.RandRange(-0.5, 0.5) };
                var sz = (float)GD.RandRange(0.75, 1.25);
                Vector2[] poly =
                [
                    new(0f, -15f * sz),
                    new(7f * sz, -2f * sz),
                    new(0f, 15f * sz),
                    new(-7f * sz, 2f * sz),
                ];
                var body = new Polygon2D
                {
                    Polygon = poly,
                    Color = ShardFillColor,
                };
                var rim = PixelVfxPrimitives.CreateAdditiveLine(2.0f, ShardRimColor, FrontEdgeGlow, false, 35);
                rim.Points = [.. poly, poly[0]];
                shard.AddChild(body);
                shard.AddChild(rim);
                _frontRoot.AddChild(shard);

                _floatingShards[s] = shard;
                _shardAngles[s] = Mathf.Tau * s / shardCount + (float)GD.RandRange(-0.18, 0.18);
                _shardRadii[s] = (float)GD.RandRange(1.22, 1.48);
                _shardHeights[s] = (float)GD.RandRange(-0.85, 0.80);
            }
        }

        public override void _Process(double delta)
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
            {
                HideLayers();
                return;
            }

            var entity = _creatureNode.Entity;
            var active = entity is { IsAlive: true } && entity.HasPower<ArcaneStasisPower>();
#if DEBUG
            if (DebugForcePreview && entity is { IsAlive: true, IsEnemy: true })
                active = true;
#endif

            if (active && !_wasActive)
            {
                EnsureLayersBuilt();
                _clampProgress = 0f;
                SpawnClampFlash();
            }
            else if (!active && _wasActive)
            {
                SpawnShatterBurst();
            }

            _wasActive = active;

            var dt = (float)delta;
            _visibility = active
                ? Mathf.Min(1f, _visibility + dt / 0.20f)
                : Mathf.Max(0f, _visibility - dt / 0.24f);

            if (_visibility <= 0.001f)
            {
                HideLayers();
                return;
            }

            EnsureLayersBuilt();
            if (_backRoot == null || !IsInstanceValid(_backRoot)
                || _frontRoot == null || !IsInstanceValid(_frontRoot))
                return;

            _backRoot.Visible = true;
            _frontRoot.Visible = true;
            _elapsed += dt;
            if (active)
                _clampProgress = Mathf.Min(1f, _clampProgress + dt / 0.26f);

            var center = _creatureNode.VfxSpawnPosition;
            var baseRadius = ResolveCubeRadius();
            var clampScale = Mathf.Lerp(1.62f, 1f, 1f - Mathf.Pow(1f - _clampProgress, 3f));
            var hoverY = Mathf.Sin(_elapsed * 1.4f) * 3.5f;
            var cubeCenter = center + new Vector2(0f, hoverY);

            _backRoot.GlobalPosition = cubeCenter;
            _frontRoot.GlobalPosition = cubeCenter;

            UpdateCubeGeometry(baseRadius * clampScale);

            var alpha = _visibility;
            _backRoot.Modulate = new Color(1f, 1f, 1f, alpha);
            _frontRoot.Modulate = new Color(1f, 1f, 1f, alpha);

            if (!active)
                return;

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.28f;
                SpawnStasisMote(cubeCenter, baseRadius);
            }
        }

        private void UpdateCubeGeometry(float radius)
        {
            var rotY = 0.72f + _elapsed * 0.22f;
            var rotX = 0.44f + Mathf.Sin(_elapsed * 0.55f) * 0.07f;
            var rotZ = Mathf.Cos(_elapsed * 0.45f) * 0.05f;

            var rot = Basis.FromEuler(new Vector3(rotX, rotY, rotZ));
            var projected = new Vector2[UnitVertices.Length];
            var innerProjected = new Vector2[UnitVertices.Length];
            var depths = new float[UnitVertices.Length];

            for (var i = 0; i < UnitVertices.Length; i++)
            {
                var v = rot * UnitVertices[i];
                var persp = 1f / (1f - v.Z * 0.14f);
                projected[i] = new Vector2(v.X * radius * persp, v.Y * radius * persp);
                innerProjected[i] = projected[i] * 0.58f;
                depths[i] = v.Z;
            }

            var faceFront = new bool[CubeFaces.Length];
            for (var f = 0; f < CubeFaces.Length; f++)
            {
                var n = rot * FaceNormals[f];
                var isFront = n.Z >= 0f;
                faceFront[f] = isFront;

                var idx = CubeFaces[f];
                Vector2[] quad = [projected[idx[0]], projected[idx[1]], projected[idx[2]], projected[idx[3]]];

                _frontFaces[f].Visible = isFront;
                _backFaces[f].Visible = !isFront;
                if (isFront)
                {
                    var sheen = 0.10f + 0.08f * Mathf.Clamp(n.Z, 0f, 1f);
                    _frontFaces[f].Polygon = quad;
                    _frontFaces[f].Color = new Color(FrontFaceColor.R, FrontFaceColor.G, FrontFaceColor.B, sheen);
                }
                else
                {
                    _backFaces[f].Polygon = quad;
                }
            }

            var shimmer = 0.84f + 0.16f * Mathf.Sin(_elapsed * 2.6f);
            for (var e = 0; e < CubeEdges.Length; e++)
            {
                var (a, b, fa, fb) = CubeEdges[e];
                var isFrontEdge = faceFront[fa] || faceFront[fb];
                Vector2[] seg = [projected[a], projected[b]];

                _frontEdgeGlows[e].Visible = isFrontEdge;
                _frontEdgeCores[e].Visible = isFrontEdge;
                _backEdges[e].Visible = !isFrontEdge;
                if (isFrontEdge)
                {
                    _frontEdgeGlows[e].Points = seg;
                    _frontEdgeCores[e].Points = seg;
                    _frontEdgeGlows[e].Modulate = new Color(1f, 1f, 1f, shimmer);
                }
                else
                {
                    _backEdges[e].Points = seg;
                }

                _innerEdges[e].Points = [innerProjected[a], innerProjected[b]];
            }

            for (var v = 0; v < UnitVertices.Length; v++)
            {
                var show = depths[v] > -0.25f;
                _vertexFlares[v].Visible = show;
                if (show)
                {
                    _vertexFlares[v].Position = projected[v];
                    _vertexFlares[v].Rotation = _elapsed * 0.6f + v;
                }
            }

            if (_floorHex != null)
            {
                _floorHex.Position = new Vector2(0f, radius * 0.92f);
                _floorHex.Points = PixelVfxPrimitives.BuildPolygonRingPoints(radius * 1.18f, radius * 0.34f, 6);
            }

            if (_centerGlow != null)
            {
                var glowScale = radius / 26f * (0.95f + 0.08f * Mathf.Sin(_elapsed * 2.2f));
                _centerGlow.Scale = Vector2.One * glowScale;
            }

            for (var s = 0; s < _floatingShards.Length; s++)
            {
                var ang = _shardAngles[s] + _elapsed * 0.14f;
                var rx = radius * _shardRadii[s];
                var bob = Mathf.Sin(_elapsed * 1.1f + s * 1.3f) * 4.5f;
                _floatingShards[s].Position = new Vector2(
                    Mathf.Cos(ang) * rx,
                    _shardHeights[s] * radius * 0.85f + bob);
                _floatingShards[s].Rotation = Mathf.Sin(_elapsed * 0.7f + s) * 0.24f;
            }
        }

        private float ResolveCubeRadius()
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
                return 96f;

            var visualScale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);
            var hitboxSize = _creatureNode.Hitbox != null && IsInstanceValid(_creatureNode.Hitbox)
                ? _creatureNode.Hitbox.Size
                : Vector2.Zero;
            var maxDim = Mathf.Max(hitboxSize.X, hitboxSize.Y);
            if (maxDim < 40f)
                return 96f * visualScale;

            return Mathf.Clamp(maxDim * 0.44f, 76f, 165f);
        }

        private void HideLayers()
        {
            if (_backRoot != null && IsInstanceValid(_backRoot))
                _backRoot.Visible = false;
            if (_frontRoot != null && IsInstanceValid(_frontRoot))
                _frontRoot.Visible = false;
        }

        private void SpawnClampFlash()
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || _creatureNode == null || !IsInstanceValid(_creatureNode))
                return;

            var center = _creatureNode.VfxSpawnPosition;
            var radius = ResolveCubeRadius();
            PixelVfxPrimitives.SpawnMuzzleFlash(container, center, FrontEdgeCore, FrontEdgeGlow, radius / 70f, 0.24f);
            PixelVfxPrimitives.SpawnGroundShockwave(container, center + new Vector2(0f, radius * 0.85f), FrontEdgeGlow, radius * 1.4f, radius * 0.55f, 0.28f, 8f, 0.30f);
        }

        private void SpawnShatterBurst()
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || _creatureNode == null || !IsInstanceValid(_creatureNode))
                return;

            var center = _creatureNode.VfxSpawnPosition;
            var radius = ResolveCubeRadius();
            PixelVfxPrimitives.SpawnMuzzleFlash(container, center, FrontEdgeCore, FrontEdgeGlow, radius / 80f, 0.20f);

            for (var i = 0; i < 10; i++)
            {
                var ang = Mathf.Tau * i / 10f + (float)GD.RandRange(-0.22, 0.22);
                var spawnPos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (radius * 0.55f);
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(130.0, 310.0)
                          + new Vector2(0f, -60f);
                PixelVfxPrimitives.SpawnPolygonShard(
                    container,
                    spawnPos,
                    [new Vector2(18f, 0f), new Vector2(3f, -9f), new Vector2(-15f, -2f), new Vector2(-4f, 8f)],
                    vel,
                    i % 2 == 0 ? ShardFillColor : FrontEdgeCore,
                    0.44f,
                    480f,
                    12f,
                    additive: true);
            }

            for (var s = 0; s < 10; s++)
            {
                var ang = Mathf.Tau * s / 10f;
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(90.0, 220.0);
                PixelVfxPrimitives.SpawnPixelSpark(
                    container, center, vel, s % 2 == 0 ? FrontEdgeCore : FrontEdgeGlow,
                    1.5f, 0.36f, 160f, true, true);
            }
        }

        private void SpawnStasisMote(Vector2 center, float radius)
        {
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !IsInstanceValid(container))
                return;

            var pos = center + new Vector2(
                (float)GD.RandRange(-radius, radius),
                (float)GD.RandRange(-radius * 0.8, radius * 0.8));
            var vel = new Vector2(
                (float)GD.RandRange(-10.0, 10.0),
                (float)GD.RandRange(-22.0, -6.0));
            PixelVfxPrimitives.SpawnPixelSpark(
                container, pos, vel, GD.Randf() < 0.5f ? FrontEdgeCore : FrontEdgeGlow,
                (float)GD.RandRange(0.95, 1.45), (float)GD.RandRange(0.75, 1.15),
                gravity: 0f, cross: true, flicker: true);
        }
    }
}
