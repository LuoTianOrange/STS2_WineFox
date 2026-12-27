using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2_WineFox.Powers;
using STS2_WineFox.Utils;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace STS2_WineFox.Nodes
{
    [RegisterNodeAttachment(typeof(NCreature), AttachmentId,
        NodeName = NodeName,
        DuplicatePolicy = NodeAttachmentDuplicatePolicy.ReuseExistingByName,
        SetupTiming = NodeAttachmentSetupTiming.AfterAdd)]
    public partial class NEternalMelodyVfx : Node2D
    {
        public const string AttachmentId = "winefox_eternal_melody_vfx";
        public const string NodeName = "WineFoxEternalMelodyVfx";
#if DEBUG
        internal static bool DebugForcePreview { get; set; }
#endif

        private const string CosmicBackdropShaderCode = """
shader_type canvas_item;
render_mode blend_mix;

uniform float pulse_boost = 0.0;
uniform vec2 quad_aspect = vec2(1.14, 1.0);

float hash11(float p) {
    return fract(sin(p) * 43758.5453123);
}

float hash21(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

float noise21(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

vec2 rot2(vec2 p, float a) {
    float s = sin(a);
    float c = cos(a);
    return vec2(c * p.x - s * p.y, s * p.x + c * p.y);
}

float fbm(vec2 p) {
    float val = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 4; i++) {
        val += noise21(p) * amp;
        p = rot2(p * 2.04, 0.61) + vec2(11.3, 7.7);
        amp *= 0.5;
    }
    return val;
}

float fbm_warped(vec2 p) {
    vec2 q = vec2(
        fbm(p + vec2(0.0, 0.0)),
        fbm(p + vec2(5.2, 1.3))
    );
    return fbm(p + q * 2.35 + vec2(1.7, 4.9));
}

vec3 star_tint(float seed) {
    float h = fract(seed * 0.61803398875 + 0.07);
    vec3 cold = vec3(0.70, 0.85, 1.00);
    vec3 warm = vec3(1.00, 0.89, 0.72);
    vec3 violet = vec3(0.84, 0.72, 1.00);
    vec3 m = mix(cold, warm, smoothstep(0.0, 0.55, h));
    return mix(m, violet, smoothstep(0.62, 1.0, h));
}

vec3 star_layer(vec2 uv, float scale, float seed_off, float drift, float threshold, float star_sz, bool spikes) {
    vec2 p = uv;
    p.x += TIME * drift;
    p.y -= TIME * drift * 0.30;

    vec2 cell_uv = p * scale;
    vec2 cid = floor(cell_uv);
    vec2 local = fract(cell_uv) - 0.5;

    float seed = hash21(cid + vec2(seed_off, seed_off * 1.37));
    if (seed < threshold) {
        return vec3(0.0);
    }

    vec2 jitter = vec2(
        hash21(cid + vec2(seed_off + 13.1, seed_off + 7.2)),
        hash21(cid + vec2(seed_off + 5.4, seed_off + 19.7))
    ) - 0.5;

    vec2 d = local - jitter * 0.66;
    float dist = length(d);
    float rad = mix(star_sz * 0.45, star_sz, hash11(seed * 91.3));
    float core = smoothstep(rad, 0.0, dist);
    float halo = smoothstep(rad * 2.9, 0.0, dist) * 0.55;

    float cross_glow = 0.0;
    if (spikes && seed > threshold + (1.0 - threshold) * 0.52) {
        float sx = smoothstep(rad * 0.40, 0.0, abs(d.y)) * smoothstep(rad * 4.2, 0.0, abs(d.x));
        float sy = smoothstep(rad * 0.40, 0.0, abs(d.x)) * smoothstep(rad * 4.2, 0.0, abs(d.y));
        cross_glow = (sx + sy) * 0.72;
    }

    float twinkle = 0.40 + 0.60 * (0.5 + 0.5 * sin(TIME * (1.7 + hash11(seed * 37.1) * 2.8) + seed * 41.0));
    return star_tint(seed) * (core + halo + cross_glow) * twinkle;
}

void fragment() {
    vec2 centered = UV - vec2(0.5);
    float r = length(centered * 2.08);
    vec2 uv_iso = centered * quad_aspect + vec2(0.5);

    float angle = atan(centered.y, centered.x);
    vec2 swirl_uv = rot2(centered * quad_aspect, r * 0.45 - TIME * 0.06) + vec2(0.5);

    vec2 flow_uv = swirl_uv * 2.55 + vec2(TIME * 0.024, -TIME * 0.016);
    float n_base = fbm_warped(flow_uv);
    float n_detail = fbm(flow_uv * 1.90 + vec2(6.4, 3.1) - vec2(TIME * 0.014, 0.0));
    float n_ridge = 1.0 - abs(n_base * 2.0 - 1.0);

    float edge_noise = (n_base - 0.5) * 0.22 + (n_detail - 0.5) * 0.11;
    float outer_mask = smoothstep(0.96, 0.40, r + edge_noise);
    float void_mask = smoothstep(0.90, 0.32, r + edge_noise * 0.72);
    float hard_clip = smoothstep(1.0, 0.88, r);
    outer_mask *= hard_clip;
    void_mask *= hard_clip;

    float spiral_wave = 0.5 + 0.5 * sin(angle * 2.0 - r * 4.6 + TIME * 0.48 + n_base * 3.0);
    float nebula_shape = n_base * 0.54 + n_detail * 0.28 + n_ridge * 0.22 + spiral_wave * 0.14;
    float nebula_mask = smoothstep(0.38, 0.94, nebula_shape) * outer_mask;

    vec3 deep_space = vec3(0.014, 0.018, 0.068);
    vec3 nebula_cold = vec3(0.08, 0.34, 0.95);
    vec3 nebula_hot = vec3(0.62, 0.38, 1.00);
    vec3 nebula_cyan = vec3(0.24, 0.78, 1.00);

    vec3 neb_col = mix(nebula_cold, nebula_hot, smoothstep(0.22, 0.80, n_detail));
    neb_col = mix(neb_col, nebula_cyan, smoothstep(0.66, 0.95, n_ridge) * 0.45);

    vec3 stars = vec3(0.0);
    stars += star_layer(uv_iso, 15.0, 2.3, 0.009, 0.72, 0.072, true) * 1.18;
    stars += star_layer(uv_iso, 28.0, 6.7, 0.015, 0.60, 0.064, false) * 0.92;
    stars += star_layer(uv_iso, 46.0, 11.9, 0.021, 0.52, 0.058, false) * 0.68;

    float breath = 1.0 + 0.12 * sin(TIME * 1.6) + pulse_boost * 0.50;
    float rim_glow = smoothstep(0.78, 0.46, abs(r - 0.62 + edge_noise * 0.5)) * 0.16 * outer_mask;

    vec3 col = deep_space * (0.98 * void_mask);
    col += neb_col * (nebula_mask * 1.02 + rim_glow) * breath;
    col += stars * outer_mask * (1.02 + pulse_boost * 0.45);

    float alpha = clamp(void_mask * 0.82 + nebula_mask * 0.48 + length(stars) * outer_mask * 0.48, 0.0, 0.94);
    COLOR = vec4(clamp(col, 0.0, 1.4), alpha * COLOR.a);
}
""";

        private const string SingularityShaderCode = """
shader_type canvas_item;
render_mode blend_mix;

uniform float pulse_boost = 0.0;
uniform vec2 quad_aspect = vec2(1.14, 1.0);

float hash21(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

float noise21(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void fragment() {
    vec2 p = (UV - vec2(0.5)) * 2.0;
    float r = length(p);
    float ang = atan(p.y, p.x);

    float breath = 1.0 + 0.05 * sin(TIME * 2.1) + pulse_boost * 0.14;
    float core_r = 0.145 * breath;

    float bh_core = smoothstep(core_r + 0.024, core_r - 0.014, r);
    float photon_ring = exp(-abs(r - core_r * 1.18) * 34.0) * (1.35 + pulse_boost * 0.65);

    float swirl = noise21(vec2(ang * 3.0 + r * 7.5 - TIME * 2.6, r * 6.0));
    float inner_halo = exp(-abs(r - core_r * 1.95) * 14.0) * (0.48 + 0.35 * swirl);

    vec2 lens_center = p - vec2(-0.18, 0.16);
    float lens_r = length(lens_center);
    float lens_ang = atan(lens_center.y, lens_center.x);
    float outer_ring = exp(-abs(lens_r - 0.56) * 24.0) * (0.68 + 0.18 * sin(TIME * 1.8));
    float ring_grad = 0.5 + 0.5 * sin(lens_ang - 0.9);
    vec3 ring_col = mix(vec3(0.76, 0.72, 1.00), vec3(1.00, 0.92, 0.72), ring_grad);

    float collapse_wave_r = mix(0.62, core_r * 1.1, fract(TIME * 0.34));
    float wave_env = sin(fract(TIME * 0.34) * 3.14159265);
    float collapse_wave = exp(-abs(r - collapse_wave_r) * 30.0) * wave_env * 0.36;

    vec3 photon_col = vec3(1.00, 0.96, 0.88);
    vec3 halo_col = vec3(0.56, 0.44, 1.00);
    vec3 wave_col = vec3(0.68, 0.88, 1.00);

    vec3 col = vec3(0.0);
    col += halo_col * inner_halo;
    col += ring_col * outer_ring;
    col += wave_col * collapse_wave;
    col = mix(col, vec3(0.01, 0.01, 0.03), bh_core);
    col += photon_col * photon_ring;

    float alpha = max(bh_core * 0.94, clamp(photon_ring * 0.95 + inner_halo * 0.65 + outer_ring * 0.82 + collapse_wave * 0.55, 0.0, 0.94));
    float edge_fade = smoothstep(1.0, 0.86, r);
    COLOR = vec4(clamp(col, 0.0, 1.4), alpha * edge_fade * COLOR.a);
}
""";

        private static readonly Color AstrolabeOuterColor = new(0.36f, 0.60f, 1.00f, 0.56f);
        private static readonly Color AstrolabeInnerColor = new(0.74f, 0.54f, 1.00f, 0.64f);
        private static readonly Color AstrolabeGoldColor = new(1.00f, 0.88f, 0.58f, 0.68f);
        private static readonly Color FloorGlowColor = new(0.22f, 0.34f, 0.92f, 0.30f);

        private static readonly Color[] StarPalette =
        [
            new(0.74f, 0.90f, 1.00f, 0.96f),
            new(1.00f, 0.90f, 0.64f, 0.96f),
            new(0.84f, 0.68f, 1.00f, 0.96f),
        ];

        private static ImageTexture? _solidWhiteTexture;
        private static Shader? _cosmicBackdropShader;
        private static Shader? _singularityShader;

        private sealed class ActiveShootingStar
        {
            public required Node2D Root { get; init; }
            public required Line2D Trail { get; init; }
            public required Sprite2D Head { get; init; }
            public required Vector2 Start { get; init; }
            public required Vector2 Velocity { get; init; }
            public required float Duration { get; init; }
            public required float TailLength { get; init; }
            public float Elapsed;
        }

        private NCreature? _creatureNode;
        private Node2D? _backRoot;
        private Sprite2D? _backdropSprite;
        private ShaderMaterial? _backdropMaterial;
        private Node2D? _singularityRoot;
        private ShaderMaterial? _singularityMaterial;
        private Line2D? _singularityJetGlow;
        private Line2D? _singularityJetCore;
        private Sprite2D? _singularityCoreFlare;
        private Node2D? _floorRoot;
        private Node2D? _floorOuterSpin;
        private Node2D? _floorInnerSpin;
        private Sprite2D? _floorGlow;
        private readonly List<ActiveShootingStar> _shootingStars = [];
        private bool _wasActive;
        private float _visibility;
        private float _elapsed;
        private float _pulseBoost;
        private float _sparkTimer;
        private float _meteorTimer;

        private static ImageTexture SolidWhiteTexture
        {
            get
            {
                if (_solidWhiteTexture == null || !GodotObject.IsInstanceValid(_solidWhiteTexture))
                {
                    var img = Image.CreateEmpty(2, 2, false, Image.Format.Rgba8);
                    img.Fill(Colors.White);
                    _solidWhiteTexture = ImageTexture.CreateFromImage(img);
                }

                return _solidWhiteTexture;
            }
        }

        private static Shader CosmicBackdropShader
        {
            get
            {
                if (_cosmicBackdropShader == null || !GodotObject.IsInstanceValid(_cosmicBackdropShader))
                    _cosmicBackdropShader = new Shader { Code = CosmicBackdropShaderCode };

                return _cosmicBackdropShader;
            }
        }

        private static Shader SingularityShader
        {
            get
            {
                if (_singularityShader == null || !GodotObject.IsInstanceValid(_singularityShader))
                    _singularityShader = new Shader { Code = SingularityShaderCode };

                return _singularityShader;
            }
        }

        public static void PlayCosmicDrainBurst(Creature? owner, IReadOnlyList<Creature> targets)
        {
            var ownerNode = owner?.GetCreatureNode();
            if (ownerNode != null && GodotObject.IsInstanceValid(ownerNode))
            {
                var vfx = ownerNode.GetNodeOrNull<NEternalMelodyVfx>(NodeName);
                vfx?.TriggerPulse();
            }

            var container = NCombatRoom.Instance?.CombatVfxContainer;
            if (container == null || !GodotObject.IsInstanceValid(container))
                return;

            foreach (var target in targets)
            {
                var targetNode = target.GetCreatureNode();
                if (targetNode == null || !GodotObject.IsInstanceValid(targetNode))
                    continue;

                var center = targetNode.VfxSpawnPosition;
                var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(targetNode);

                PixelVfxPrimitives.SpawnShockwaveRing(
                    container,
                    center,
                    new Color(0.68f, 0.44f, 1.00f, 0.82f),
                    0.95f * scale,
                    0.22f * scale,
                    0.28f);
                PixelVfxPrimitives.SpawnMuzzleFlash(
                    container,
                    center,
                    new Color(1.00f, 0.94f, 0.78f, 0.95f),
                    new Color(0.28f, 0.56f, 1.00f, 0.75f),
                    0.58f * scale,
                    0.24f);

                for (var i = 0; i < 6; i++)
                {
                    var ang = Mathf.Tau * i / 6f + (float)GD.RandRange(-0.22, 0.22);
                    var offset = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (float)GD.RandRange(38.0, 64.0) * scale;
                    var vel = -offset.Normalized() * (float)GD.RandRange(95.0, 155.0) * scale;
                    PixelVfxPrimitives.SpawnPixelSpark(
                        container,
                        center + offset,
                        vel,
                        StarPalette[i % StarPalette.Length],
                        (float)GD.RandRange(0.75, 1.15) * scale,
                        (float)GD.RandRange(0.22, 0.34),
                        gravity: 0f,
                        cross: i % 2 == 0,
                        flicker: true);
                }
            }
        }

        public void TriggerPulse()
        {
            _pulseBoost = 1.0f;
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            if (backContainer == null || !IsInstanceValid(backContainer))
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);
            var center = _creatureNode.GlobalPosition + new Vector2(138f, -155f) * scale;
            var ring = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.RingTexture,
                new Color(0.72f, 0.82f, 1.00f, 0.72f),
                Vector2.One * (0.28f * scale));
            ring.GlobalPosition = center;
            ring.ZIndex = 0;
            backContainer.AddChildSafely(ring);

            var tween = ring.CreateTween();
            tween.SetParallel();
            tween.TweenProperty(ring, "scale", Vector2.One * (1.85f * scale), 0.36f)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(ring, "modulate:a", 0f, 0.36f);
            tween.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(ring))
                    ring.QueueFreeSafely();
            }));
        }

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
            ClearShootingStars();
            if (_backRoot != null && IsInstanceValid(_backRoot))
                _backRoot.QueueFreeSafely();

            _backRoot = null;
            _backdropSprite = null;
            _backdropMaterial = null;
            _singularityRoot = null;
            _singularityMaterial = null;
            _singularityJetGlow = null;
            _singularityJetCore = null;
            _singularityCoreFlare = null;
            _floorRoot = null;
            _floorOuterSpin = null;
            _floorInnerSpin = null;
            _floorGlow = null;
        }

        private void EnsureLayersBuilt()
        {
            if (_backRoot != null && IsInstanceValid(_backRoot))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            if (backContainer == null || !IsInstanceValid(backContainer))
                return;

            _backRoot = new Node2D
            {
                Name = "WineFoxEternalMelodyBack",
                Visible = false,
                ZIndex = 0,
            };
            backContainer.AddChildSafely(_backRoot);

            _backdropMaterial = new ShaderMaterial
            {
                Shader = CosmicBackdropShader,
            };
            _backdropMaterial.SetShaderParameter("pulse_boost", 0.0f);
            _backdropMaterial.SetShaderParameter("quad_aspect", new Vector2(360f / 315f, 1.0f));

            _backdropSprite = new Sprite2D
            {
                Texture = SolidWhiteTexture,
                Position = new Vector2(18f, -150f),
                Scale = new Vector2(360f, 315f),
                Material = _backdropMaterial,
                ZIndex = 0,
            };
            _backRoot.AddChild(_backdropSprite);

            BuildSingularity(_backRoot);

            _floorRoot = new Node2D
            {
                Position = new Vector2(0f, -6f),
                ZIndex = 0,
            };
            _backRoot.AddChild(_floorRoot);
            BuildFloorAstrolabe(_floorRoot);
        }

        private void BuildSingularity(Node2D parent)
        {
            _singularityRoot = new Node2D
            {
                Position = new Vector2(138f, -155f),
                ZIndex = 0,
            };
            parent.AddChild(_singularityRoot);

            _singularityMaterial = new ShaderMaterial
            {
                Shader = SingularityShader,
            };
            _singularityMaterial.SetShaderParameter("pulse_boost", 0.0f);

            var body = new Sprite2D
            {
                Texture = SolidWhiteTexture,
                Scale = Vector2.One * 76f,
                Material = _singularityMaterial,
                ZIndex = 0,
            };
            _singularityRoot.AddChild(body);

            var jetGlowGrad = new Gradient();
            jetGlowGrad.SetColor(0, new Color(0.56f, 0.46f, 1.00f, 0f));
            jetGlowGrad.SetColor(1, new Color(0.56f, 0.46f, 1.00f, 0f));
            jetGlowGrad.AddPoint(0.5f, new Color(0.82f, 0.88f, 1.00f, 0.62f));

            _singularityJetGlow = PixelVfxPrimitives.CreateAdditiveLine(
                6.5f,
                Colors.Transparent,
                Colors.Transparent,
                tapered: false,
                zIndex: 0);
            _singularityJetGlow.Gradient = jetGlowGrad;
            _singularityRoot.AddChild(_singularityJetGlow);

            var jetCoreGrad = new Gradient();
            jetCoreGrad.SetColor(0, new Color(0.76f, 0.82f, 1.00f, 0f));
            jetCoreGrad.SetColor(1, new Color(0.76f, 0.82f, 1.00f, 0f));
            jetCoreGrad.AddPoint(0.5f, new Color(1.00f, 0.98f, 0.92f, 0.94f));

            _singularityJetCore = PixelVfxPrimitives.CreateAdditiveLine(
                2.4f,
                Colors.Transparent,
                Colors.Transparent,
                tapered: false,
                zIndex: 0);
            _singularityJetCore.Gradient = jetCoreGrad;
            _singularityRoot.AddChild(_singularityJetCore);

            _singularityCoreFlare = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.FlareTexture,
                new Color(1.00f, 0.97f, 0.90f, 0.88f),
                Vector2.One * 0.46f);
            _singularityCoreFlare.ZIndex = 0;
            _singularityRoot.AddChild(_singularityCoreFlare);
        }

        private void BuildFloorAstrolabe(Node2D parent)
        {
            _floorGlow = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.GlowTexture,
                FloorGlowColor,
                new Vector2(6.4f, 2.0f));
            _floorGlow.ZIndex = 0;
            parent.AddChild(_floorGlow);

            var floorSpace = new Node2D { Scale = new Vector2(1f, 0.30f), ZIndex = 0 };
            parent.AddChild(floorSpace);

            _floorOuterSpin = new Node2D { ZIndex = 0 };
            floorSpace.AddChild(_floorOuterSpin);

            var outerRing = CreateFloorLine(3.0f, AstrolabeOuterColor);
            outerRing.Points = PixelVfxPrimitives.BuildPolygonRingPoints(158f, 158f, 48);
            _floorOuterSpin.AddChild(outerRing);

            var midRing = CreateFloorLine(1.8f, AstrolabeInnerColor);
            midRing.Points = PixelVfxPrimitives.BuildPolygonRingPoints(142f, 142f, 48);
            _floorOuterSpin.AddChild(midRing);

            for (var i = 0; i < 12; i++)
            {
                var ang = Mathf.Tau * i / 12f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var major = i % 3 == 0;
                var tick = CreateFloorLine(major ? 2.6f : 1.5f, major ? AstrolabeGoldColor : AstrolabeOuterColor);
                tick.Points = [dir * (major ? 128f : 138f), dir * (major ? 166f : 158f)];
                _floorOuterSpin.AddChild(tick);

                if (major)
                {
                    var nodeFlare = PixelVfxPrimitives.CreateAdditiveSprite(
                        PixelVfxPrimitives.FlareTexture,
                        AstrolabeGoldColor,
                        Vector2.One * 0.36f);
                    nodeFlare.Position = dir * 158f;
                    nodeFlare.ZIndex = 0;
                    _floorOuterSpin.AddChild(nodeFlare);
                }
            }

            _floorInnerSpin = new Node2D { ZIndex = 0 };
            floorSpace.AddChild(_floorInnerSpin);

            var innerRing = CreateFloorLine(2.4f, AstrolabeInnerColor);
            innerRing.Points = PixelVfxPrimitives.BuildPolygonRingPoints(102f, 102f, 36);
            _floorInnerSpin.AddChild(innerRing);

            var triA = CreateFloorLine(1.9f, AstrolabeGoldColor);
            triA.Points = BuildStarTriangle(100f, 0f);
            _floorInnerSpin.AddChild(triA);

            var triB = CreateFloorLine(1.9f, AstrolabeOuterColor);
            triB.Points = BuildStarTriangle(100f, Mathf.Pi);
            _floorInnerSpin.AddChild(triB);
        }

        public override void _Process(double delta)
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
            {
                HideLayers();
                return;
            }

            var entity = _creatureNode.Entity;
            var active = entity is { IsAlive: true } && entity.HasPower<EternalMelodyPower>();
#if DEBUG
            if (DebugForcePreview && entity is { IsAlive: true, IsPlayer: true })
                active = true;
#endif

            if (active && !_wasActive)
            {
                EnsureLayersBuilt();
                _pulseBoost = 1.0f;
                SpawnActivationBurst();
                _meteorTimer = 0.45f;
                _sparkTimer = 0.10f;
            }

            _wasActive = active;

            var dt = (float)delta;
            _visibility = active
                ? Mathf.Min(1f, _visibility + dt / 0.38f)
                : Mathf.Max(0f, _visibility - dt / 0.42f);

            if (_visibility <= 0.001f)
            {
                HideLayers();
                ClearShootingStars();
                return;
            }

            EnsureLayersBuilt();
            if (_backRoot == null || !IsInstanceValid(_backRoot))
                return;

            _backRoot.Visible = true;
            _elapsed += dt;
            _pulseBoost = Mathf.Max(0f, _pulseBoost - dt * 2.1f);

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);
            _backRoot.GlobalPosition = _creatureNode.GlobalPosition;
            _backRoot.Scale = Vector2.One * scale;

            _backdropMaterial?.SetShaderParameter("pulse_boost", _pulseBoost);
            _singularityMaterial?.SetShaderParameter("pulse_boost", _pulseBoost);

            UpdateSingularity();

            if (_floorOuterSpin != null)
                _floorOuterSpin.Rotation = _elapsed * 0.15f;
            if (_floorInnerSpin != null)
                _floorInnerSpin.Rotation = -_elapsed * 0.25f;
            if (_floorGlow != null)
            {
                var floorPulse = 0.92f + 0.12f * Mathf.Sin(_elapsed * 2.0f) + _pulseBoost * 0.18f;
                _floorGlow.Scale = new Vector2(6.4f, 2.0f) * floorPulse;
            }

            UpdateShootingStars(dt);

            _backRoot.Modulate = new Color(1f, 1f, 1f, _visibility);

            if (!active)
                return;

            _meteorTimer -= dt;
            if (_meteorTimer <= 0f)
            {
                SpawnShootingStar();
                _meteorTimer = (float)GD.RandRange(1.10, 2.10);
            }

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                SpawnAmbientStarMote(scale);
                _sparkTimer = (float)GD.RandRange(0.11, 0.22);
            }
        }

        private void UpdateSingularity()
        {
            if (_singularityRoot == null || !IsInstanceValid(_singularityRoot))
                return;

            var floatY = Mathf.Sin(_elapsed * 1.4f) * 4.5f;
            _singularityRoot.Position = new Vector2(138f, -155f + floatY);

            var breath = 0.92f + 0.10f * Mathf.Sin(_elapsed * 2.2f) + _pulseBoost * 0.28f;
            var tilt = 0.50f + 0.03f * Mathf.Sin(_elapsed * 0.9f);
            var dir = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
            var halfLen = 88f * breath;
            Vector2[] pts = [-dir * halfLen, Vector2.Zero, dir * halfLen];

            if (_singularityJetGlow != null)
            {
                _singularityJetGlow.Points = pts;
                _singularityJetGlow.Width = 6.2f * breath;
            }

            if (_singularityJetCore != null)
            {
                _singularityJetCore.Points = pts;
                _singularityJetCore.Width = 2.3f * breath;
            }

            if (_singularityCoreFlare != null)
            {
                _singularityCoreFlare.Rotation = _elapsed * 0.85f;
                _singularityCoreFlare.Scale = Vector2.One * (0.44f * breath);
            }
        }

        private void SpawnActivationBurst()
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            if (backContainer == null || !IsInstanceValid(backContainer))
                return;

            var scale = PixelVfxPrimitives.ResolveCreatureVisualScale(_creatureNode);
            var center = _creatureNode.GlobalPosition + new Vector2(18f, -135f) * scale;

            var ring = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.RingTexture,
                new Color(0.32f, 0.60f, 1.00f, 0.80f),
                Vector2.One * (0.25f * scale));
            ring.GlobalPosition = center;
            ring.ZIndex = 0;
            backContainer.AddChildSafely(ring);

            var tween = ring.CreateTween();
            tween.SetParallel();
            tween.TweenProperty(ring, "scale", Vector2.One * (2.65f * scale), 0.45f)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(ring, "modulate:a", 0f, 0.45f);
            tween.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(ring))
                    ring.QueueFreeSafely();
            }));

            for (var i = 0; i < 10; i++)
            {
                var ang = Mathf.Tau * i / 10f + (float)GD.RandRange(-0.14, 0.14);
                var speed = (float)GD.RandRange(95.0, 185.0) * scale;
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed;
                SpawnBackStarSpark(
                    backContainer,
                    center,
                    vel,
                    StarPalette[i % StarPalette.Length],
                    (float)GD.RandRange(0.75, 1.20) * scale,
                    (float)GD.RandRange(0.32, 0.56),
                    i % 2 == 0);
            }
        }

        private void SpawnShootingStar()
        {
            if (_backRoot == null || !IsInstanceValid(_backRoot))
                return;

            var root = new Node2D { ZIndex = 0 };
            _backRoot.AddChild(root);

            var tint = StarPalette[(int)(GD.Randi() % (uint)StarPalette.Length)];
            var trail = PixelVfxPrimitives.CreateAdditiveLine(
                3.2f,
                tint with { A = 0f },
                new Color(1f, 0.98f, 1f, 0.92f),
                tapered: true,
                zIndex: 0);
            var head = PixelVfxPrimitives.CreateAdditiveSprite(
                PixelVfxPrimitives.FlareTexture,
                tint,
                Vector2.One * 0.30f);
            head.ZIndex = 0;

            root.AddChild(trail);
            root.AddChild(head);

            var leftToRight = GD.Randf() < 0.65f;
            var startX = leftToRight ? (float)GD.RandRange(-235.0, -35.0) : (float)GD.RandRange(65.0, 265.0);
            var startY = (float)GD.RandRange(-340.0, -160.0);
            var dir = new Vector2(leftToRight ? 1f : -1f, (float)GD.RandRange(0.42, 0.72)).Normalized();
            var speed = (float)GD.RandRange(275.0, 390.0);

            _shootingStars.Add(new ActiveShootingStar
            {
                Root = root,
                Trail = trail,
                Head = head,
                Start = new Vector2(startX, startY),
                Velocity = dir * speed,
                Duration = (float)GD.RandRange(0.42, 0.68),
                TailLength = (float)GD.RandRange(56.0, 92.0),
            });
        }

        private void UpdateShootingStars(float dt)
        {
            for (var i = _shootingStars.Count - 1; i >= 0; i--)
            {
                var star = _shootingStars[i];
                star.Elapsed += dt;
                var t = star.Elapsed / star.Duration;
                if (t >= 1f || !IsInstanceValid(star.Root))
                {
                    if (IsInstanceValid(star.Root))
                        star.Root.QueueFreeSafely();
                    _shootingStars.RemoveAt(i);
                    continue;
                }

                var headPos = star.Start + star.Velocity * star.Elapsed;
                var dir = star.Velocity.Normalized();
                var tailFactor = Mathf.Sin(Mathf.Min(1f, t * 2.2f) * Mathf.Pi * 0.5f);
                var tailPos = headPos - dir * (star.TailLength * tailFactor);

                star.Trail.Points = [tailPos, headPos];
                star.Head.Position = headPos;
                star.Head.Rotation = star.Elapsed * 6f;

                var fadeIn = Mathf.Clamp(t / 0.18f, 0f, 1f);
                var fadeOut = Mathf.Clamp((1f - t) / 0.34f, 0f, 1f);
                var alpha = fadeIn * fadeOut;
                star.Root.Modulate = new Color(1f, 1f, 1f, alpha);
            }
        }

        private void ClearShootingStars()
        {
            for (var i = 0; i < _shootingStars.Count; i++)
            {
                if (IsInstanceValid(_shootingStars[i].Root))
                    _shootingStars[i].Root.QueueFreeSafely();
            }

            _shootingStars.Clear();
        }

        private void SpawnAmbientStarMote(float scale)
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
                return;

            var backContainer = NCombatRoom.Instance?.BackCombatVfxContainer;
            if (backContainer == null || !IsInstanceValid(backContainer))
                return;

            var ang = (float)GD.RandRange(0.0, Mathf.Tau);
            var rx = (float)GD.RandRange(35.0, 265.0);
            var ry = (float)GD.RandRange(25.0, 225.0);
            var offset = new Vector2(18f + Mathf.Cos(ang) * rx, -150f + Mathf.Sin(ang) * ry) * scale;
            var tint = StarPalette[(int)(GD.Randi() % (uint)StarPalette.Length)];

            SpawnBackStarSpark(
                backContainer,
                _creatureNode.GlobalPosition + offset,
                new Vector2((float)GD.RandRange(-14.0, 14.0), (float)GD.RandRange(-36.0, -12.0)) * scale,
                tint,
                (float)GD.RandRange(0.50, 0.95) * scale,
                (float)GD.RandRange(0.65, 1.20),
                GD.Randf() < 0.65f);
        }

        private static void SpawnBackStarSpark(
            Node parent,
            Vector2 globalPosition,
            Vector2 velocity,
            Color color,
            float scale,
            float duration,
            bool cross)
        {
            var visualScale = scale * 1.65f;
            var spark = PixelVfxPrimitives.CreateAdditiveSprite(
                cross ? PixelVfxPrimitives.PixelCrossTexture : PixelVfxPrimitives.PixelSquareTexture,
                color,
                Vector2.One * visualScale,
                nearest: true);
            spark.GlobalPosition = globalPosition;
            spark.ZIndex = 0;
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
                spark.GlobalPosition = startPos + velocity * (t * drag);
                spark.Scale = Vector2.One * Mathf.Lerp(visualScale, visualScale * 0.25f, progress);

                var alpha = baseAlpha * (1f - progress * progress);
                alpha *= 0.55f + 0.45f * Mathf.Sin(progress * 24f + flickerPhase);
                spark.Modulate = new Color(color.R, color.G, color.B, Mathf.Clamp(alpha, 0f, 1f));
            }), 0f, 1f, duration);

            tween.TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(spark))
                    spark.QueueFreeSafely();
            }));
        }

        private void HideLayers()
        {
            if (_backRoot != null && IsInstanceValid(_backRoot))
                _backRoot.Visible = false;
        }

        private static Line2D CreateFloorLine(float width, Color color)
        {
            var line = PixelVfxPrimitives.CreateAdditiveLine(width, color, color, false, 0);
            line.JointMode = Line2D.LineJointMode.Sharp;
            return line;
        }

        private static Vector2[] BuildStarTriangle(float radius, float angleOffset)
        {
            var pts = new Vector2[4];
            for (var i = 0; i < 4; i++)
            {
                var ang = angleOffset + Mathf.Tau * (i % 3) / 3f;
                pts[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
            }

            return pts;
        }
    }
}
