using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Powers;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Settings;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace STS2_WineFox.Nodes
{
    /// <summary>
    ///     法杖槽位预览条。
    ///     <para>
    ///         渲染一排方形槽位，按装填顺序显示 <see cref="MagicWineFoxSpellSlotPower" />
    ///         中已装填法术的图标；空槽显示占位图。
    ///     </para>
    ///     <para>
    ///         视觉参考 Noita 的法杖横排：固定间距、整排水平居中。
    ///         位置以角色节点为锚——挂到 <c>Creature.GetCreatureNode()</c> 后取血条上方，
    ///         因此会跟随角色（含多人模式下的各自站位），而不是固定在屏幕某处。
    ///         它只读取 <c>Power</c> 的槽位状态，不参与任何结算。
    ///     </para>
    /// </summary>
    [RegisterNodeAttachment(typeof(NCreature), AttachmentId,
        NodeName = NodeName,
        DuplicatePolicy = NodeAttachmentDuplicatePolicy.ReuseExistingByName,
        SetupTiming = NodeAttachmentSetupTiming.AfterAdd)]
    public partial class NSpellSlotBar : Control
    {
        public const string AttachmentId = "winefox_spell_slot_bar";
        public const string NodeName = "WineFoxSpellSlotBar";

        /// <summary>单个槽位的边长与间距（像素）。</summary>
        private const float SlotSpacing = 72f;

        // 每排最多 10 个槽位，超过就换行：11–20 个排两排、21–30 个排三排，末排左对齐。
        private const int SlotsPerRow = 10;

        /// <summary>边框铺满槽位的比例。</summary>
        private const float SlotOutlineFill = 1f;

        /// <summary>法术图标占槽位的比例。</summary>
        private const float IconFill = 0.82f;

        /// <summary>滞留次数字号与描边宽度。</summary>
        private const int LingerBadgeFontSize = 22;

        private const int LingerBadgeOutlineSize = 5;

        private const int DamageBadgeFontSize = 20;

        private const int DamageBadgeOutlineSize = 5;

        private const int DamageRefreshFrames = 12;

        private static readonly Color DamageBadgeColor = new(1f, 0.86f, 0.45f);

        private const string LabelFontPath = "res://themes/kreon_bold_shared.tres";


        /// <summary>刷新可视范围缓存的帧间隔（60fps 下约 0.1 秒）。</summary>
        private const int VisualCacheRefreshFrames = 6;

        private const string ArrowScenePath = "res://scenes/combat/targeting_arrow.tscn";

        /// <summary>
        ///     整排相对锚点的偏移：垂直抬到角色头顶上方。
        ///     实测锚点在当地坐标 y≈-13（血条底边）。
        /// </summary>
        private static readonly Vector2 BarOffsetFromAnchor = new(0f, -380f);


        private static Texture2D? _outline;
        private static readonly Dictionary<string, Texture2D> TextureCache = new(StringComparer.Ordinal);
        private static Font? _badgeFont;

        private static NTargetingArrow? _arrowNode;

        /// <summary>队友的槽位默认压暗，鼠标悬浮到该角色身上时恢复原色。</summary>
        private static readonly Color RemoteModulate = new(0.55f, 0.55f, 0.6f);

        /// <summary>上一次重绘时的槽位内容,用于无分配地判断是否需要重绘。</summary>
        private readonly List<CardModel?> _lastSlots = [];

        /// <summary>上一次重绘时各槽位的滞留剩余次数，与 <see cref="_lastSlots" /> 一一对应。</summary>
        private readonly List<int> _lastLinger = [];

        private readonly List<int> _lastMirrored = [];

        private readonly List<int> _lastDamages = [];

        private readonly List<int> _pendingDamages = [];

        private int _lastPreviewVersion = -1;

        private int _damageRefreshCountdown;

        private bool _lastShowDamageBadge;

        /// <summary>
        ///     角色可视节点的缓存：只在角色节点更换时遍历一次树（缓存为空时有限次重试，
        ///     因为角色贴图可能比节点晚若干帧才创建），避免每帧递归子节点。
        /// </summary>
        private readonly List<CanvasItem> _visuals = [];

        private Player? _boundPlayer;

        /// <summary>
        ///     血条节点缓存。
        /// </summary>
        /// <summary>
        ///     角色可视范围的缓存值（缩放系数与最上沿）。
        /// </summary>
        private float? _cachedScale;

        private NCreature? _creatureNode;
        private bool _forceRedraw = true;

        private Tween? _hoverTween;
        private bool _isLocal;

        private int _lastCapacity = -1;
        private int _lastLoaded = -1;

        private Vector2? _lastLayoutPosition;

        private MagicWineFoxSpellSlotPower? _power;

        private int _visualRefreshCountdown;

        private int _visualRetryFrames;

        private void OnCreatureFocus()
        {
            TweenModulateTo(Colors.White);
        }

        private void OnCreatureUnfocus()
        {
            TweenModulateTo(_isLocal ? Colors.White : RemoteModulate);
        }

        /// <summary>过渡到目标颜色，时长与血条的悬浮过渡一致。</summary>
        private void TweenModulateTo(Color target)
        {
            _hoverTween?.Kill();
            _hoverTween = CreateTween().SetParallel();
            _hoverTween.TweenProperty(this, "modulate", target, 0.2)
                .SetEase(Tween.EaseType.Out)
                .SetTrans(Tween.TransitionType.Sine);
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Size = Vector2.Zero;
            Visible = false;

            var parent = GetParent();

            if (parent is not NCreature creature || creature.Entity.Player is not { } player)
            {
                SetProcess(false);
                return;
            }

            _creatureNode = creature;
            _boundPlayer = player;
            _isLocal = LocalContext.IsMe(player);
            _forceRedraw = true;

            Modulate = _isLocal ? Colors.White : RemoteModulate;

            if (creature.Hitbox is { } hitbox)
            {
                hitbox.Connect(Control.SignalName.MouseEntered, Callable.From(OnCreatureFocus));
                hitbox.Connect(Control.SignalName.MouseExited, Callable.From(OnCreatureUnfocus));
            }
        }

        public override void _Process(double delta)
        {
            if (_boundPlayer == null)
                return;

            var power = MagicWineFoxSpellCmd.GetPower(_boundPlayer);
            if (!ReferenceEquals(power, _power))
            {
                _power = power;
                _forceRedraw = true;
            }

            if (!ResolveCreatureNode())
            {
                Visible = false;
                return;
            }

            if (_power == null || _power.SlotCapacity <= 0)
            {
                Visible = false;
                return;
            }

            Visible = true;
            ApplyLayout();
            Refresh();
        }

        private bool ResolveCreatureNode()
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
                return false;

            if (_visuals.Count == 0 && _visualRetryFrames < 120)
            {
                _visualRetryFrames++;
                CacheVisuals();
            }

            return true;
        }

        /// <summary>遍历一次角色子节点，缓存可能代表角色本体的可视节点。</summary>
        private void CacheVisuals()
        {
            _visuals.Clear();

            if (_creatureNode != null)
                CollectVisuals(_creatureNode, _creatureNode);
        }


        private void CollectVisuals(Node? node, Node root)
        {
            if (node == null || !IsInstanceValid(node))
                return;

            if (!ReferenceEquals(node, root) && node is CanvasItem canvasItem)
                _visuals.Add(canvasItem);

            foreach (var child in node.GetChildren())
                CollectVisuals(child, root);
        }

        /// <summary>
        ///     整排水平居中到角色头顶上方。
        ///     <para>
        ///         本节点是角色节点的子节点，因此全部使用本地坐标：锚点偏移按角色缩放同比放大，
        ///         不做任何全局坐标换算，避免与父节点变换叠加。
        ///     </para>
        /// </summary>
        private void ApplyLayout()
        {
            if (_cachedScale == null || _visualRefreshCountdown <= 0)
            {
                _cachedScale = Math.Min(ResolveVisualScale(), 1.25f);
                _visualRefreshCountdown = VisualCacheRefreshFrames;
            }
            else
            {
                _visualRefreshCountdown--;
            }

            var position = new Vector2(
                -ResolveBarWidth() * 0.5f,
                BarOffsetFromAnchor.Y * _cachedScale.Value);

            if (_lastLayoutPosition == position)
                return;

            _lastLayoutPosition = position;
            Position = position;
        }

        /// <summary>角色可视缩放。只取角色节点与其可视根节点，与充能球的取法一致。</summary>
        private float ResolveVisualScale()
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
                return 1f;

            var scale = Math.Max(NodeScale(_creatureNode), NodeScale(_creatureNode.Visuals));

            return Math.Max(1f, scale);
        }

        private static float NodeScale(Node? node)
        {
            if (node == null || !IsInstanceValid(node))
                return 1f;

            return node switch
            {
                Node2D node2D => Math.Abs(node2D.Scale.Y),
                Control control => Math.Abs(control.Scale.Y),
                _ => 1f,
            };
        }


        private float ResolveBarWidth()
        {
            var count = Math.Max(1, _power?.SlotCapacity ?? 1);
            return SlotSpacing * count;
        }

        private void Refresh()
        {
            if (!HasContentChanged())
                return;

            Rebuild();
        }

        /// <summary>
        ///     槽位内容是否变化（容量 / 已装填数 / 每张卡的实例）。
        ///     用引用比较与复用的列表，不产生任何分配——本方法每帧都会调用，
        ///     原先的字符串签名会持续制造垃圾。
        /// </summary>
        private bool HasContentChanged()
        {
            if (_power == null)
                return _lastCapacity != -1;

            var slots = _power.Slots;
            var showDamageBadge = WineFoxModSettingsStore.SpellDamageBadgeEnabled;
            var changed = _forceRedraw
                          || _lastShowDamageBadge != showDamageBadge
                          || _lastCapacity != _power.SlotCapacity
                          || _lastLoaded != _power.LoadedCount
                          || _lastSlots.Count != slots.Count;

            if (!changed)
            {
                for (var i = 0; i < slots.Count; i++)
                {
                    if (ReferenceEquals(_lastSlots[i], slots[i]?.Card))
                        continue;

                    changed = true;
                    break;
                }
            }

            if (!changed)
            {
                for (var i = 0; i < slots.Count; i++)
                {
                    if (_lastLinger[i] == ResolveLinger(slots[i])
                        && i < _lastMirrored.Count
                        && _lastMirrored[i] == (slots[i]?.MirrorExtraApplies ?? 0))
                        continue;

                    changed = true;
                    break;
                }
            }

            if (showDamageBadge)
            {
                var needDamageScan = changed
                    || _lastPreviewVersion != _power.SpellPreviewVersion
                    || (_power.LoadedCount > 0 && --_damageRefreshCountdown <= 0);

                if (needDamageScan)
                {
                    _damageRefreshCountdown = DamageRefreshFrames;
                    _lastPreviewVersion = _power.SpellPreviewVersion;
                    ComputeSlotDamages(_power, slots, _pendingDamages);

                    if (!changed)
                    {
                        if (_lastDamages.Count != _pendingDamages.Count)
                        {
                            changed = true;
                        }
                        else
                        {
                            for (var i = 0; i < _pendingDamages.Count; i++)
                            {
                                if (_lastDamages[i] == _pendingDamages[i])
                                    continue;

                                changed = true;
                                break;
                            }
                        }
                    }
                }
            }
            else
            {
                _pendingDamages.Clear();
            }

            if (!changed)
                return false;

            _forceRedraw = false;
            _lastShowDamageBadge = showDamageBadge;
            _lastCapacity = _power.SlotCapacity;
            _lastLoaded = _power.LoadedCount;
            _lastSlots.Clear();
            _lastLinger.Clear();
            _lastMirrored.Clear();
            _lastDamages.Clear();

            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                _lastSlots.Add(slot?.Card);
                _lastLinger.Add(ResolveLinger(slot));
                _lastMirrored.Add(slot?.MirrorExtraApplies ?? 0);
                _lastDamages.Add(i < _pendingDamages.Count ? _pendingDamages[i] : 0);
            }

            return true;
        }

        private static void ComputeSlotDamages(
            MagicWineFoxSpellSlotPower power,
            IReadOnlyList<MagicWineFoxSpellSlotSnapshot?> slots,
            List<int> output)
        {
            output.Clear();
            if (slots.Count == 0)
                return;

            var totals = new Dictionary<CardModel, decimal>(ReferenceEqualityComparer.Instance);
            if (power.LoadedCount > 0)
            {
                var preview = MagicWineFoxSpellCmd.PreviewRelease(power);
                foreach (var segment in preview.Segments)
                {
                    foreach (var step in segment.Steps)
                    {
                        if (step.Kind is not (MagicWineFoxSpellPreviewKind.Cast or MagicWineFoxSpellPreviewKind.Replay))
                            continue;

                        var stepDamage = step.TotalDamage;
                        if (stepDamage <= 0m)
                            continue;

                        totals[step.Card] = totals.TryGetValue(step.Card, out var existing)
                            ? existing + stepDamage
                            : stepDamage;
                    }
                }
            }

            for (var i = 0; i < slots.Count; i++)
            {
                var card = slots[i]?.Card;
                if (card != null && totals.TryGetValue(card, out var total))
                    output.Add((int)Math.Round(total, 0, MidpointRounding.AwayFromZero));
                else
                    output.Add(0);
            }
        }

        private void Rebuild()
        {
            foreach (var child in GetChildren())
            {
                RemoveChild(child);
                child.QueueFree();
            }

            if (_power == null)
                return;

            var capacity = _power.SlotCapacity;
            if (capacity <= 0)
                return;

            var slots = _power.Slots;
            var columns = Math.Min(capacity, SlotsPerRow);
            var rows = (capacity + columns - 1) / columns;
            var centerX = ResolveCreatureLocalX();
            for (var i = 0; i < capacity; i++)
            {
                var snapshot = i < slots.Count ? slots[i] : null;
                var slotDamage = i < _lastDamages.Count ? _lastDamages[i] : 0;
                AddChild(BuildSlot(snapshot, slotDamage, i, columns, rows, centerX));
            }
        }

        private float ResolveCreatureLocalX()
        {
            if (_creatureNode == null || !IsInstanceValid(_creatureNode))
                return 0f;

            var local = GetGlobalTransform().AffineInverse() * _creatureNode.GlobalPosition;
            return local.X;
        }

        private static Control BuildSlot(MagicWineFoxSpellSlotSnapshot? snapshot, int slotDamage, int index, int columns, int rows,
            float centerX)
        {
            var side = new Vector2(SlotSpacing, SlotSpacing);
            var box = new Control
            {
                // 只用 Size 定位排布，不用 CustomMinimumSize——两者混用会让实际尺寸被最小尺寸顶掉，
                // 出现间距按 SlotSpacing、尺寸却按别的值的错位。
                // 横向以角色所在的中轴对齐：角色永远落在整排的中间，与排数、槽数无关。
                // 纵向按排数整体上移，最后一排压在角色头顶原来那一格上。
                Position = new(centerX - columns * SlotSpacing * 0.5f + index % columns * SlotSpacing,
                    (index / columns - (rows - 1)) * SlotSpacing),
                Size = side,
                // 需要接收鼠标才能弹悬停提示；其余区域仍穿透。
                MouseFilter = MouseFilterEnum.Stop,
            };

            // 绘制顺序 = 子节点顺序：先边框、后图标，图标才能显示在边框之上。
            // 缓存的贴图会随上一场战斗的场景卸载一起被释放，复用前必须确认句柄仍有效。
            if (_outline == null || !GodotObject.IsInstanceValid(_outline))
                _outline = LoadTexture(Const.Paths.SpellSlotOutline);

            box.AddChild(BuildLayer(_outline, SlotOutlineFill, Colors.White));

            if (snapshot is { MirrorExtraApplies: > 0 })
                box.AddChild(new RainbowSlotBorder { Size = side });

            // 空槽不贴图标层，只剩边框——避免显示任何占位图。
            // 图标一律用中性 Modulate，不做偏色：颜色相乘会污染图标本身的配色，
            // 修正器与普通法术已由各自的专属图标区分。
            var icon = ResolveIcon(snapshot);
            if (icon != null)
                box.AddChild(BuildLayer(icon, IconFill, Colors.White));

            var linger = ResolveLinger(snapshot);
            if (linger > 0)
                box.AddChild(BuildLingerBadge(linger));

            if (slotDamage > 0)
                box.AddChild(BuildDamageBadge(slotDamage));

            if (snapshot?.Card != null)
                AttachHoverTip(box, snapshot);

            return box;
        }

        /// <summary>
        ///     悬停槽位时显示该槽位法术的卡牌提示（与 Noita 的做法一致）。
        ///     <para>
        ///         显示前刷新一次法杖内卡牌的数值——卡面显示的是Power + 法术修正符
        ///         合成后的结果，因此提示里的数字与手牌一致地受加成影响。
        ///     </para>
        /// </summary>
        private static void AttachHoverTip(Control slot, MagicWineFoxSpellSlotSnapshot snapshot)
        {
            var card = snapshot.Card;

            slot.MouseEntered += () =>
            {
                if (!IsInstanceValid(slot))
                    return;

                if (card.Owner != null)
                    MagicWineFoxSpellCmd.RefreshWandCardValues(MagicWineFoxSpellCmd.GetPower(card.Owner));

                NHoverTipSet.Remove(slot);
                NHoverTipSet.CreateAndShow(slot, [new CardHoverTip(card)],
                    HoverTip.GetHoverTipAlignment(slot))?.SetFollowOwner();

                ShowTargetArrow(slot, snapshot.Target);
            };

            slot.MouseExited += () =>
            {
                HideTargetArrow();

                if (IsInstanceValid(slot))
                    NHoverTipSet.Remove(slot);
            };
        }

        /// <summary>
        ///     悬停已装填法术时，从槽位画一条原生选目标箭头指向它记录的目标。
        ///     <para>
        ///         箭头节点首次创建后一直保留，之后只切换绘制状态：<see cref="NTargetingArrow.StopDrawing" />
        ///         会把 <c>Visible</c> 置否并清空当前插值位置，因此停止后不再产生每帧开销；
        ///         <see cref="NTargetingArrow.StartDrawingFrom" /> 会重置起点并重新显示，可安全重复调用。
        ///     </para>
        /// </summary>
        private static void ShowTargetArrow(Control slot, Creature? target)
        {
            HideTargetArrow();

            if (target == null || !target.IsAlive)
                return;

            var creatureNode = target.GetCreatureNode();
            if (creatureNode == null || !IsInstanceValid(creatureNode))
                return;

            if (_arrowNode == null || !IsInstanceValid(_arrowNode))
            {
                var parent = NTargetManager.Instance;
                if (parent == null || !IsInstanceValid(parent))
                    return;

                var scene = PreloadManager.Cache.GetScene(ArrowScenePath);
                _arrowNode = scene.Instantiate<NTargetingArrow>();
                parent.AddChildSafely(_arrowNode);
            }

            // 传 true 走「非跟随鼠标」分支：_Process 会用 Lerp 趋近我们设定的目标点，
            // 而传 false 会每帧用鼠标位置覆盖 _toPosition，箭头就永远指着鼠标。
            _arrowNode.StartDrawingFrom(slot, true);
            _arrowNode.UpdateDrawingTo(creatureNode.VfxSpawnPosition);
        }

        private static void HideTargetArrow()
        {
            if (_arrowNode != null && IsInstanceValid(_arrowNode))
                _arrowNode.StopDrawing();
        }

        /// <summary>
        ///     构造槽位里的一层贴图，并让它铺满槽位。
        ///     <para>
        ///         注意两点：
        ///         一是必须先赋 <c>Texture</c> 再设 <c>Size</c>，否则尺寸会被纹理的最小尺寸覆盖；
        ///         二是不要用 <c>Scale</c>——Godot 的缩放绕控件左上角进行，会让贴图偏移到左上角。
        ///         因此这里靠固定的槽位尺寸 + <c>KeepAspectCentered</c> 来完成居中与留白。
        ///     </para>
        /// </summary>
        private static TextureRect BuildLayer(Texture2D? texture, float fillRatio, Color modulate)
        {
            var box = new Vector2(SlotSpacing, SlotSpacing);
            var side = SlotSpacing * fillRatio;
            var inset = (SlotSpacing - side) * 0.5f;

            var rect = new TextureRect
            {
                Texture = texture != null && GodotObject.IsInstanceValid(texture) ? texture : null,
                Modulate = modulate,
                MouseFilter = MouseFilterEnum.Ignore,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            };

            rect.Position = new(inset, inset);
            rect.Size = new(side, side);
            return rect;
        }

        /// <summary>
        ///     解析槽位图标。
        ///     空槽与卡牌未实现 <see cref="IMagicWineFoxSpellIconProvider" />都返回 null，
        ///     此时该层不贴图，槽位只剩外框。
        /// </summary>
        private static Texture2D? ResolveIcon(MagicWineFoxSpellSlotSnapshot? snapshot)
        {
            if (snapshot?.Card is not IMagicWineFoxSpellIconProvider provider)
                return null;

            return LoadTexture(provider.SpellIconPath);
        }

        private static Texture2D? LoadTexture(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            if (TextureCache.TryGetValue(path, out var cached) && GodotObject.IsInstanceValid(cached))
                return cached;

            if (!ResourceLoader.Exists(path))
                return null;

            var texture = ResourceLoader.Load<Texture2D>(path);
            if (texture == null || !GodotObject.IsInstanceValid(texture))
                return null;

            TextureCache[path] = texture;
            return texture;
        }

        private static Font? ResolveBadgeFont()
        {
            if (_badgeFont != null && GodotObject.IsInstanceValid(_badgeFont))
                return _badgeFont;

            if (!ResourceLoader.Exists(LabelFontPath))
                return null;

            var font = ResourceLoader.Load<Font>(LabelFontPath);
            if (font != null && GodotObject.IsInstanceValid(font))
            {
                _badgeFont = font;
                return font;
            }

            return null;
        }

        /// <summary>
        ///     槽位要显示的滞留剩余次数；0 表示该槽位不显示数字（空槽或法术不带滞留）。
        /// </summary>
        private static int ResolveLinger(MagicWineFoxSpellSlotSnapshot? snapshot)
        {
            if (snapshot?.Card is not MagicWineFoxSpellCard spell || spell.LingerCount <= 1)
                return 0;

            return Math.Max(1, snapshot.LingerRemaining ?? spell.LingerCount);
        }

        /// <summary>
        ///     槽位右下角的滞留次数：白色加粗数字、黑色描边，靠对齐方式贴住右下角。
        /// </summary>
        private static Label BuildDamageBadge(int damage)
        {
            var label = new Label
            {
                Text = damage.ToString(),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                MouseFilter = MouseFilterEnum.Ignore,
                Position = new(4f, 0f),
                Size = new(SlotSpacing - 4f, SlotSpacing - 2f),
            };

            var font = ResolveBadgeFont();
            if (font != null)
            {
                try
                {
                    label.AddThemeFontOverride("font", font);
                }
                catch (ObjectDisposedException)
                {
                    _badgeFont = null;
                }
            }

            label.AddThemeFontSizeOverride("font_size", DamageBadgeFontSize);
            label.AddThemeColorOverride("font_color", DamageBadgeColor);
            label.AddThemeColorOverride("font_outline_color", Colors.Black);
            label.AddThemeConstantOverride("outline_size", DamageBadgeOutlineSize);
            return label;
        }

        private static Label BuildLingerBadge(int remaining)
        {
            var label = new Label
            {
                Text = remaining.ToString(),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                MouseFilter = MouseFilterEnum.Ignore,
                Position = new(0f, 0f),
                Size = new(SlotSpacing - 4f, SlotSpacing - 2f),
            };

            var font = ResolveBadgeFont();
            if (font != null)
            {
                try
                {
                    label.AddThemeFontOverride("font", font);
                }
                catch (ObjectDisposedException)
                {
                    _badgeFont = null;
                }
            }

            label.AddThemeFontSizeOverride("font_size", LingerBadgeFontSize);
            label.AddThemeColorOverride("font_color", Colors.White);
            label.AddThemeColorOverride("font_outline_color", Colors.Black);
            label.AddThemeConstantOverride("outline_size", LingerBadgeOutlineSize);
            return label;
        }

        private sealed partial class RainbowSlotBorder : Control
        {
            private const int SegmentsPerEdge = 8;
            private float _elapsed;

            public RainbowSlotBorder()
            {
                MouseFilter = MouseFilterEnum.Ignore;
            }

            public override void _Process(double delta)
            {
                _elapsed += (float)delta;
                QueueRedraw();
            }

            public override void _Draw()
            {
                var w = Size.X;
                var h = Size.Y;
                if (w <= 4f || h <= 4f)
                    return;

                const float inset = 2.5f;
                var left = inset;
                var top = inset;
                var right = w - inset;
                var bottom = h - inset;

                const int totalSegs = SegmentsPerEdge * 4;
                var prev = SamplePerimeter(0f, left, top, right, bottom);

                for (var i = 1; i <= totalSegs; i++)
                {
                    var t = (float)i / totalSegs;
                    var curr = SamplePerimeter(t, left, top, right, bottom);
                    var hue = (t - _elapsed * 0.72f) % 1f;
                    if (hue < 0f)
                        hue += 1f;

                    var glow = Color.FromHsv(hue, 0.92f, 1f, 0.42f);
                    var core = Color.FromHsv(hue, 0.88f, 1f, 0.98f);
                    DrawLine(prev, curr, glow, 7.5f, true);
                    DrawLine(prev, curr, core, 2.8f, true);
                    prev = curr;
                }
            }

            private static Vector2 SamplePerimeter(float t, float left, float top, float right, float bottom)
            {
                var p = (t % 1f + 1f) % 1f * 4f;
                if (p < 1f)
                    return new Vector2(Mathf.Lerp(left, right, p), top);
                if (p < 2f)
                    return new Vector2(right, Mathf.Lerp(top, bottom, p - 1f));
                if (p < 3f)
                    return new Vector2(Mathf.Lerp(right, left, p - 2f), bottom);
                return new Vector2(left, Mathf.Lerp(bottom, top, p - 3f));
            }
        }
    }
}
