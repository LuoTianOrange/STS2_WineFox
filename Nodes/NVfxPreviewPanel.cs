using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2_WineFox.Settings;
using STS2_WineFox.Utils;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace STS2_WineFox.Nodes
{
    [RegisterNodeAttachment(typeof(NCombatUi), AttachmentId,
        NodeName = NodeName,
        DuplicatePolicy = NodeAttachmentDuplicatePolicy.ReuseExistingByName,
        SetupTiming = NodeAttachmentSetupTiming.AfterAdd)]
    public partial class NVfxPreviewPanel : Control
    {
        public const string AttachmentId = "winefox_vfx_preview_panel";
        public const string NodeName = "WineFoxVfxPreviewPanel";

        private static Vector2? _savedPosition;
        private static bool _savedCollapsed;

        private CanvasLayer? _canvasLayer;
        private PanelContainer? _panel;
        private Control? _header;
        private Control? _body;
        private Label? _statusLabel;
        private Button? _collapseButton;
        private Button? _autoPlayButton;
        private Button? _sanctuaryButton;
        private Button? _stasisButton;
        private Button? _melodyButton;
        private Button? _cataclysmButton;
        private Button? _voidCoreButton;
        private Button? _mirrorArrayButton;
        private Button? _painSealingButton;
        private Button? _enlargeButton;
        private bool _enlarged;
        private bool _autoPlaying;
        private int _autoIndex;
        private float _autoTimer;
        private bool _dragging;
        private Vector2 _dragOffset;

        private readonly List<(string Label, Action<Creature, Creature, IReadOnlyList<Creature>> Play)> _entries = [];

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            AnchorLeft = 0f;
            AnchorTop = 0f;
            AnchorRight = 1f;
            AnchorBottom = 1f;

            RegisterEntries();
            BuildUi();
            if (_panel != null)
            {
                _panel.Visible = false;
                ApplyCollapsedState();
            }
        }

        public override void _ExitTree()
        {
            _dragging = false;
            NPreservedDomainVfx.DebugForcePreview = false;
            NArcaneStasisVfx.DebugForcePreview = false;
            NEternalMelodyVfx.DebugForcePreview = false;
            NElementalCataclysmVfx.DebugForcePreview = false;
            NVoidCoreVfx.DebugForcePreview = false;
            NMirrorArrayVfx.DebugForcePreview = false;
            NPainSealingVfx.DebugForcePreview = false;
        }

        public override void _Input(InputEvent @event)
        {
            if (!WineFoxModSettingsStore.DebugModeEnabled)
                return;

            if (@event is InputEventKey { Pressed: true, Echo: false } key
                && (key.Keycode == Key.F8 || key.PhysicalKeycode == Key.F8))
            {
                if (_panel != null)
                {
                    _panel.Visible = !_panel.Visible;
                    if (_panel.Visible)
                        _panel.Position = ClampPosition(_savedPosition ?? _panel.Position);
                    else
                    {
                        _dragging = false;
                        _autoPlaying = false;
                        UpdateAutoButton();
                    }
                }

                return;
            }

            if (_panel == null || !IsInstanceValid(_panel) || !_panel.Visible)
                return;

            if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb)
            {
                if (mb.Pressed && !_dragging && _header != null && IsInstanceValid(_header))
                {
                    if (_header.GetGlobalRect().HasPoint(mb.GlobalPosition))
                    {
                        var onAnyButton = false;
                        foreach (var child in _header.GetChildren())
                        {
                            if (child is Button btn && IsInstanceValid(btn) && btn.GetGlobalRect().HasPoint(mb.GlobalPosition))
                            {
                                onAnyButton = true;
                                break;
                            }
                        }

                        if (!onAnyButton)
                        {
                            _dragging = true;
                            _dragOffset = mb.GlobalPosition - _panel.Position;
                            GetViewport()?.SetInputAsHandled();
                            return;
                        }
                    }
                }
                else if (!mb.Pressed && _dragging)
                {
                    FinishDrag();
                    return;
                }
            }

            if (!_dragging)
                return;

            if (@event is InputEventMouseMotion motion)
            {
                _panel.Position = ClampPosition(motion.GlobalPosition - _dragOffset);
                _savedPosition = _panel.Position;
            }
        }

        public override void _Process(double delta)
        {
            if (!WineFoxModSettingsStore.DebugModeEnabled)
            {
                if (_panel is { Visible: true } || _autoPlaying || _dragging
                    || NPreservedDomainVfx.DebugForcePreview
                    || NArcaneStasisVfx.DebugForcePreview
                    || NEternalMelodyVfx.DebugForcePreview
                    || NElementalCataclysmVfx.DebugForcePreview
                    || NVoidCoreVfx.DebugForcePreview
                    || NMirrorArrayVfx.DebugForcePreview
                    || NPainSealingVfx.DebugForcePreview)
                {
                    _dragging = false;
                    _autoPlaying = false;
                    UpdateAutoButton();
                    if (_panel != null && IsInstanceValid(_panel))
                        _panel.Visible = false;
                    ResetPersistentPreviews();
                }

                return;
            }

            if (_dragging && !Input.IsMouseButtonPressed(MouseButton.Left))
                FinishDrag();

            if (!_autoPlaying || _panel is not { Visible: true })
                return;

            _autoTimer -= (float)delta;
            if (_autoTimer > 0f)
                return;

            _autoTimer = 0.90f;
            if (_autoIndex >= _entries.Count)
            {
                _autoPlaying = false;
                UpdateAutoButton();
                SetStatus("轮播完成");
                return;
            }

            TriggerEntry(_autoIndex);
            _autoIndex++;
        }

        private void RegisterEntries()
        {
            _entries.Add(("能量弹", (c, t, _) => FoxfireBoltVfx.Play(c, t)));
            _entries.Add(("奥术炸弹", (c, _, all) => ArcaneBombVfx.Play(c, all)));
            _entries.Add(("汇聚之光", (c, t, _) => GatheringLightVfx.Play(c, t)));
            _entries.Add(("高能光束", (c, t, all) => TaskHelper.RunSafely(EnergyRayVfx.PlayAsync(c, t, all))));
            _entries.Add(("充能长枪", (c, t, _) => MagicProjectileSpellVfx.PlayRechargeableSpear(c, [t])));
            _entries.Add(("诅咒之球", (c, t, _) => MagicProjectileSpellVfx.PlayCursedOrb(c, [t])));
            _entries.Add(("魔法飞弹", (c, t, _) => MagicProjectileSpellVfx.PlayMagicMissile(c, [t])));
            _entries.Add(("圆锯", (c, t, _) => MagicProjectileSpellVfx.PlayCircularSaw(c, [t])));
            _entries.Add(("毒液泡泡", (c, t, _) => MagicProjectileSpellVfx.PlayVenomBubble(c, [t])));
            _entries.Add(("冰球", (c, t, _) => MagicProjectileSpellVfx.PlayFrozenBall(c, t, false)));
            _entries.Add(("冰球(碎烧)", (c, t, _) => MagicProjectileSpellVfx.PlayFrozenBall(c, t, true)));
            _entries.Add(("灼热冲击", (c, t, _) => MagicProjectileSpellVfx.PlaySearingJolt(c, t)));
            _entries.Add(("应急术式", (c, t, _) => MagicProjectileSpellVfx.PlayEmergencyProcedure(c, [t])));
            _entries.Add(("激光剑(3束)", (c, t, _) => MagicBeamAndStrikeSpellVfx.PlayLightsaberTriBeam(c, t, 3)));
            _entries.Add(("链式闪电", (c, _, all) => MagicBeamAndStrikeSpellVfx.PlayChainLightning(c, all)));
            _entries.Add(("链锯", (c, t, _) => MagicBeamAndStrikeSpellVfx.PlayChainsaw(c, [t], 6)));
            _entries.Add(("陨石术", (c, t, _) => MagicBeamAndStrikeSpellVfx.PlayMeteor(c, [t])));
            _entries.Add(("召唤巨石", (c, t, _) => MagicBeamAndStrikeSpellVfx.PlaySummonBoulder(c, t)));
            _entries.Add(("战术核弹", (c, _, all) => MagicBeamAndStrikeSpellVfx.PlayNuclearWeapon(c, all, 3)));
            _entries.Add(("引力奇点", (c, t, _) => MagicBeamAndStrikeSpellVfx.PlayGravitationalSingularity(c, [t])));
            _entries.Add(("终焉视界(5段)", (c, _, all) => TerminalHorizonVfx.Play(c, all, 5)));
            _entries.Add(("星坠裁决(6段)", (c, _, all) => AstralVerdictVfx.PlayPreviewBarrage(c, all, 6)));
            _entries.Add(("万法归一", (c, _, all) => AstralVerdictVfx.PlayConvergenceBurst(c, all, 4)));
            _entries.Add(("元素灾变", (c, _, all) => RarePowerSpellVfx.PlayElementalCataclysmCast(c, all)));
            _entries.Add(("虚空核心", (c, _, _) => { RarePowerSpellVfx.PlayVoidCoreCast(c); RarePowerSpellVfx.PlayVoidCoreExhaustPulse(c); }));
            _entries.Add(("镜面魔阵", (c, _, _) => { RarePowerSpellVfx.PlayMirrorArrayCast(c); RarePowerSpellVfx.PlayMirrorArrayTrigger(c); }));
            _entries.Add(("痛觉封存", (c, _, _) => { RarePowerSpellVfx.PlayPainSealingCast(c); RarePowerSpellVfx.PlayPainSealingDeferPulse(c); RarePowerSpellVfx.PlayPainSealingClearPulse(c); }));
            _entries.Add(("混乱光环(X1)", (c, _, all) => MagicBeamAndStrikeSpellVfx.PlayAuraOfChaos(c, all, 1, [(int)(GD.Randi() % 3)])));
            _entries.Add(("混乱光环(X2)", (c, _, all) => MagicBeamAndStrikeSpellVfx.PlayAuraOfChaos(c, all, 2, [(int)(GD.Randi() % 3), (int)(GD.Randi() % 3)])));
            _entries.Add(("混乱光环(X4)", (c, _, all) => MagicBeamAndStrikeSpellVfx.PlayAuraOfChaos(c, all, 4)));
            _entries.Add(("奥术屏障", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayArcaneBarrier(c)));
            _entries.Add(("充能护盾", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayRechargeShield(c)));
            _entries.Add(("纯净护盾", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayPureShield(c)));
            _entries.Add(("符文护壁", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayRuneWard(c)));
            _entries.Add(("日全食", (c, _, all) => MagicSupportAndShieldSpellVfx.PlayEclipse(c, all)));
            _entries.Add(("治疗术", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayHealingSpell(c, c)));
            _entries.Add(("虚弱诅咒", (c, _, all) => MagicSupportAndShieldSpellVfx.PlayWeaknessCurse(c, all)));
            _entries.Add(("符能汲取", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayRuneSiphon(c)));
            _entries.Add(("全视之眼", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayEyeOfProvidence(c)));
            _entries.Add(("物资补充", (c, _, _) => MagicSupportAndShieldSpellVfx.PlaySuppliesReplenishment(c)));
            _entries.Add(("调和魔药", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayHarmonizingPotion(c)));
            _entries.Add(("法力恢复", (c, _, _) => MagicSupportAndShieldSpellVfx.PlayManaRegeneration(c)));
            _entries.Add(("过载", (c, _, _) => MagicSupportAndShieldSpellVfx.PlaySpellOverload(c, 3)));
        }

        private void BuildUi()
        {
            var style = new StyleBoxFlat
            {
                BgColor = new Color(0.06f, 0.08f, 0.13f, 0.88f),
                BorderColor = new Color(0.42f, 0.70f, 1f, 0.72f),
                BorderWidthLeft = 1,
                BorderWidthTop = 1,
                BorderWidthRight = 1,
                BorderWidthBottom = 1,
                CornerRadiusTopLeft = 8,
                CornerRadiusTopRight = 8,
                CornerRadiusBottomLeft = 8,
                CornerRadiusBottomRight = 8,
                ContentMarginLeft = 10,
                ContentMarginTop = 6,
                ContentMarginRight = 10,
                ContentMarginBottom = 8,
            };

            _canvasLayer = new CanvasLayer
            {
                Name = "WineFoxVfxPreviewCanvasLayer",
                Layer = 110,
            };
            AddChild(_canvasLayer);

            var layerRoot = new Control
            {
                MouseFilter = MouseFilterEnum.Ignore,
                AnchorLeft = 0f,
                AnchorTop = 0f,
                AnchorRight = 1f,
                AnchorBottom = 1f,
            };
            _canvasLayer.AddChild(layerRoot);

            _panel = new PanelContainer
            {
                Position = _savedPosition ?? new Vector2(1380f, 130f),
                CustomMinimumSize = new Vector2(500f, 0f),
                MouseFilter = MouseFilterEnum.Stop,
            };
            _panel.AddThemeStyleboxOverride("panel", style);
            layerRoot.AddChild(_panel);

            var root = new VBoxContainer();
            root.AddThemeConstantOverride("separation", 6);
            _panel.AddChild(root);

            var header = new HBoxContainer
            {
                CustomMinimumSize = new Vector2(0f, 32f),
                MouseFilter = MouseFilterEnum.Stop,
                MouseDefaultCursorShape = CursorShape.Move,
            };
            header.AddThemeConstantOverride("separation", 6);
            header.GuiInput += OnHeaderInput;
            _header = header;

            var grip = new Label
            {
                Text = "⋮⋮",
                Modulate = new Color(0.65f, 0.78f, 0.95f, 0.85f),
                MouseFilter = MouseFilterEnum.Ignore,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var title = new Label
            {
                Text = "法术特效预览 (F8 / 拖动移动)",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                MouseFilter = MouseFilterEnum.Ignore,
                VerticalAlignment = VerticalAlignment.Center,
            };

            _collapseButton = new Button
            {
                Text = _savedCollapsed ? "+" : "-",
                CustomMinimumSize = new Vector2(30f, 26f),
            };
            _collapseButton.Pressed += ToggleCollapsed;

            var closeBtn = new Button
            {
                Text = "×",
                CustomMinimumSize = new Vector2(30f, 26f),
            };
            closeBtn.Pressed += () =>
            {
                _dragging = false;
                _autoPlaying = false;
                UpdateAutoButton();
                if (_panel != null)
                    _panel.Visible = false;
            };

            header.AddChild(grip);
            header.AddChild(title);
            header.AddChild(_collapseButton);
            header.AddChild(closeBtn);
            root.AddChild(header);

            var accent = new ColorRect
            {
                Color = new Color(0.45f, 0.76f, 1f, 0.55f),
                CustomMinimumSize = new Vector2(0f, 2f),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            root.AddChild(accent);

            var bodyBox = new VBoxContainer();
            bodyBox.AddThemeConstantOverride("separation", 6);
            _body = bodyBox;
            root.AddChild(bodyBox);

            _statusLabel = new Label { Text = "点击任意法术立即从法杖预览" };
            bodyBox.AddChild(_statusLabel);

            var controls = new HBoxContainer();
            controls.AddThemeConstantOverride("separation", 6);

            _autoPlayButton = new Button { Text = "轮播全部", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _autoPlayButton.Pressed += ToggleAutoPlay;
            controls.AddChild(_autoPlayButton);

            _enlargeButton = new Button { Text = "人物放大:关", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _enlargeButton.Pressed += ToggleEnlarge;
            controls.AddChild(_enlargeButton);

            var attackBtn = new Button { Text = "挥杖" };
            attackBtn.Pressed += TriggerAttackAnim;
            controls.AddChild(attackBtn);

            bodyBox.AddChild(controls);

            var persistentControls = new HBoxContainer();
            persistentControls.AddThemeConstantOverride("separation", 6);

            _sanctuaryButton = new Button { Text = "保存神域:关", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _sanctuaryButton.Pressed += ToggleSanctuary;
            persistentControls.AddChild(_sanctuaryButton);

            _stasisButton = new Button { Text = "魔力静滞:关", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _stasisButton.Pressed += ToggleStasis;
            persistentControls.AddChild(_stasisButton);

            _melodyButton = new Button { Text = "永恒旋律:关", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _melodyButton.Pressed += ToggleMelody;
            persistentControls.AddChild(_melodyButton);

            bodyBox.AddChild(persistentControls);

            var rarePersistentControls = new HBoxContainer();
            rarePersistentControls.AddThemeConstantOverride("separation", 6);

            _cataclysmButton = new Button { Text = "元素灾变:关", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _cataclysmButton.Pressed += ToggleCataclysm;
            rarePersistentControls.AddChild(_cataclysmButton);

            _voidCoreButton = new Button { Text = "虚空核心:关", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _voidCoreButton.Pressed += ToggleVoidCore;
            rarePersistentControls.AddChild(_voidCoreButton);

            _mirrorArrayButton = new Button { Text = "镜面魔阵:关", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _mirrorArrayButton.Pressed += ToggleMirrorArray;
            rarePersistentControls.AddChild(_mirrorArrayButton);

            _painSealingButton = new Button { Text = "痛觉封存:关", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _painSealingButton.Pressed += TogglePainSealing;
            rarePersistentControls.AddChild(_painSealingButton);

            bodyBox.AddChild(rarePersistentControls);

            var grid = new GridContainer { Columns = 4 };
            grid.AddThemeConstantOverride("h_separation", 6);
            grid.AddThemeConstantOverride("v_separation", 5);
            bodyBox.AddChild(grid);

            for (var i = 0; i < _entries.Count; i++)
            {
                var idx = i;
                var btn = new Button
                {
                    Text = _entries[i].Label,
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                };
                btn.Pressed += () =>
                {
                    _autoPlaying = false;
                    UpdateAutoButton();
                    TriggerEntry(idx);
                };
                grid.AddChild(btn);
            }
        }

        private void OnHeaderInput(InputEvent input)
        {
            if (_panel == null || !IsInstanceValid(_panel))
                return;

            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb)
            {
                if (mb.Pressed)
                {
                    _dragging = true;
                    _dragOffset = mb.GlobalPosition - _panel.Position;
                    GetViewport()?.SetInputAsHandled();
                }
                else
                {
                    FinishDrag();
                }
            }
        }

        private void FinishDrag()
        {
            if (!_dragging)
                return;

            _dragging = false;
            if (_panel != null && IsInstanceValid(_panel))
                _savedPosition = _panel.Position;
        }

        private Vector2 ClampPosition(Vector2 position)
        {
            if (_panel == null || !IsInstanceValid(_panel))
                return position;

            var viewportSize = GetViewportRect().Size;
            var panelSize = _panel.Size;
            if (panelSize.X < 100f)
                panelSize.X = _panel.CustomMinimumSize.X;
            if (panelSize.Y < 40f)
                panelSize.Y = 48f;

            var maxX = Mathf.Max(8f, viewportSize.X - panelSize.X - 8f);
            var maxY = Mathf.Max(8f, viewportSize.Y - panelSize.Y - 8f);
            return new Vector2(
                Mathf.Clamp(position.X, 8f, maxX),
                Mathf.Clamp(position.Y, 8f, maxY));
        }

        private void ToggleCollapsed()
        {
            _savedCollapsed = !_savedCollapsed;
            ApplyCollapsedState();
        }

        private void ApplyCollapsedState()
        {
            if (_body != null)
                _body.Visible = !_savedCollapsed;
            if (_collapseButton != null)
                _collapseButton.Text = _savedCollapsed ? "+" : "-";
            if (_panel != null)
            {
                _panel.Size = Vector2.Zero;
                _panel.Position = ClampPosition(_panel.Position);
            }
        }

        private void ToggleAutoPlay()
        {
            _autoPlaying = !_autoPlaying;
            if (_autoPlaying)
            {
                _autoIndex = 0;
                _autoTimer = 0f;
            }

            UpdateAutoButton();
        }

        private void UpdateAutoButton()
        {
            if (_autoPlayButton != null)
                _autoPlayButton.Text = _autoPlaying ? "停止轮播" : "轮播全部";
        }

        private void ToggleSanctuary()
        {
            NPreservedDomainVfx.DebugForcePreview = !NPreservedDomainVfx.DebugForcePreview;
            if (_sanctuaryButton != null)
                _sanctuaryButton.Text = NPreservedDomainVfx.DebugForcePreview ? "保存神域:开" : "保存神域:关";
            SetStatus(NPreservedDomainVfx.DebugForcePreview ? "已开启保存神域持续特效" : "已关闭保存神域持续特效");
        }

        private void ToggleStasis()
        {
            NArcaneStasisVfx.DebugForcePreview = !NArcaneStasisVfx.DebugForcePreview;
            if (_stasisButton != null)
                _stasisButton.Text = NArcaneStasisVfx.DebugForcePreview ? "魔力静滞:开" : "魔力静滞:关";
            SetStatus(NArcaneStasisVfx.DebugForcePreview ? "已开启魔力静滞持续特效" : "已关闭魔力静滞持续特效");
        }

        private void ToggleMelody()
        {
            NEternalMelodyVfx.DebugForcePreview = !NEternalMelodyVfx.DebugForcePreview;
            if (_melodyButton != null)
                _melodyButton.Text = NEternalMelodyVfx.DebugForcePreview ? "永恒旋律:开" : "永恒旋律:关";
            SetStatus(NEternalMelodyVfx.DebugForcePreview ? "已开启永恒旋律持续特效" : "已关闭永恒旋律持续特效");
        }

        private void ToggleCataclysm()
        {
            NElementalCataclysmVfx.DebugForcePreview = !NElementalCataclysmVfx.DebugForcePreview;
            if (_cataclysmButton != null)
                _cataclysmButton.Text = NElementalCataclysmVfx.DebugForcePreview ? "元素灾变:开" : "元素灾变:关";
            SetStatus(NElementalCataclysmVfx.DebugForcePreview ? "已开启元素灾变持续特效" : "已关闭元素灾变持续特效");
        }

        private void ToggleVoidCore()
        {
            NVoidCoreVfx.DebugForcePreview = !NVoidCoreVfx.DebugForcePreview;
            if (_voidCoreButton != null)
                _voidCoreButton.Text = NVoidCoreVfx.DebugForcePreview ? "虚空核心:开" : "虚空核心:关";
            SetStatus(NVoidCoreVfx.DebugForcePreview ? "已开启虚空核心持续特效" : "已关闭虚空核心持续特效");
        }

        private void ToggleMirrorArray()
        {
            NMirrorArrayVfx.DebugForcePreview = !NMirrorArrayVfx.DebugForcePreview;
            if (_mirrorArrayButton != null)
                _mirrorArrayButton.Text = NMirrorArrayVfx.DebugForcePreview ? "镜面魔阵:开" : "镜面魔阵:关";
            SetStatus(NMirrorArrayVfx.DebugForcePreview ? "已开启镜面魔阵持续特效" : "已关闭镜面魔阵持续特效");
        }

        private void TogglePainSealing()
        {
            NPainSealingVfx.DebugForcePreview = !NPainSealingVfx.DebugForcePreview;
            if (_painSealingButton != null)
                _painSealingButton.Text = NPainSealingVfx.DebugForcePreview ? "痛觉封存:开" : "痛觉封存:关";
            SetStatus(NPainSealingVfx.DebugForcePreview ? "已开启痛觉封存持续特效" : "已关闭痛觉封存持续特效");
        }

        private void ToggleEnlarge()
        {
            var (caster, _, _) = ResolveParticipants();
            var node = caster?.GetCreatureNode();
            if (node == null)
                return;

            _enlarged = !_enlarged;
            node.ScaleTo(_enlarged ? 1.6f : 1.0f, 0.25);
            if (_enlargeButton != null)
                _enlargeButton.Text = _enlarged ? "人物放大:开" : "人物放大:关";
            SetStatus(_enlarged ? "人物缩放 1.6x" : "人物缩放 1.0x");
        }

        private void TriggerAttackAnim()
        {
            var (caster, _, _) = ResolveParticipants();
            caster?.GetCreatureNode()?.SetAnimationTrigger("Attack");
        }

        private void TriggerEntry(int index)
        {
            var (caster, primary, all) = ResolveParticipants();
            if (caster == null || primary == null)
            {
                SetStatus("未找到战斗中的角色或敌人");
                return;
            }

            var entry = _entries[index];
            SetStatus($"正在播放 ({index + 1}/{_entries.Count}): {entry.Label}");
            entry.Play(caster, primary, all);
        }

        private static (Creature? Caster, Creature? PrimaryTarget, IReadOnlyList<Creature> AllTargets) ResolveParticipants()
        {
            var state = CombatManager.Instance?.DebugOnlyGetState();
            if (state == null)
                return (null, null, []);

            var player = state.Players.FirstOrDefault(LocalContext.IsMe) ?? state.Players.FirstOrDefault();
            var caster = player?.Creature;
            var enemies = state.HittableEnemies.Where(e => e.IsAlive).ToList();
            return (caster, enemies.FirstOrDefault(), enemies);
        }

        private void ResetPersistentPreviews()
        {
            NPreservedDomainVfx.DebugForcePreview = false;
            NArcaneStasisVfx.DebugForcePreview = false;
            NEternalMelodyVfx.DebugForcePreview = false;
            NElementalCataclysmVfx.DebugForcePreview = false;
            NVoidCoreVfx.DebugForcePreview = false;
            NMirrorArrayVfx.DebugForcePreview = false;
            NPainSealingVfx.DebugForcePreview = false;
            if (_sanctuaryButton != null)
                _sanctuaryButton.Text = "保存神域:关";
            if (_stasisButton != null)
                _stasisButton.Text = "魔力静滞:关";
            if (_melodyButton != null)
                _melodyButton.Text = "永恒旋律:关";
            if (_cataclysmButton != null)
                _cataclysmButton.Text = "元素灾变:关";
            if (_voidCoreButton != null)
                _voidCoreButton.Text = "虚空核心:关";
            if (_mirrorArrayButton != null)
                _mirrorArrayButton.Text = "镜面魔阵:关";
            if (_painSealingButton != null)
                _painSealingButton.Text = "痛觉封存:关";
        }

        private void SetStatus(string text)
        {
            if (_statusLabel != null)
                _statusLabel.Text = text;
        }
    }
}
