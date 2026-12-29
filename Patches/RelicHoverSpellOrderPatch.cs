using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Powers;
using STS2_WineFox.Relics;
using STS2_WineFox.Settings;
using STS2RitsuLib;
using STS2RitsuLib.Patching.Models;

namespace STS2_WineFox.Patches
{
    internal sealed class RelicHoverSpellOrderPatch : IPatchMethod
    {
        private const float CastIconSize = 42f;
        private const float ModifierIconSize = 28f;
        private const float ArrowWidth = 22f;
        private const float ArrowHeight = 14f;
        private const float PrefixWidth = 20f;
        private const float MaxRowWidth = 310f;
        private const int ItemSpacing = 2;
        private const int RowSpacing = 4;
        private const int DamageBadgeFontSize = 16;
        private const int DamageBadgeOutlineSize = 4;
        private const string LabelFontPath = "res://themes/kreon_bold_shared.tres";
        private static readonly Color DamageBadgeColor = new(1f, 0.86f, 0.45f);

        private static readonly HashSet<Control> HandledThisFrame = [];
        private static readonly Dictionary<string, Texture2D> TextureCache = new(StringComparer.Ordinal);
        private static Font? _badgeFont;
        private static ulong _frame;
        public static string PatchId => "winefox_relic_hover_spell_order";
        public static string Description => "Append damage line and spell cards to the starter relic hover tip";
        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets()
        {
            return
            [
                new(typeof(NHoverTipSet), "CreateAndShow",
                    [typeof(Control), typeof(IEnumerable<IHoverTip>), typeof(HoverTipAlignment)], true),
                new(typeof(NHoverTipSet), "CreateAndShow",
                    [typeof(Control), typeof(IHoverTip), typeof(HoverTipAlignment)], true),
            ];
        }

        public static void Postfix(NHoverTipSet __result, object[] __args)
        {
            if (__result == null || !GodotObject.IsInstanceValid(__result))
                return;

            var owner = FindOwner(__args);
            if (owner == null || !GodotObject.IsInstanceValid(owner))
                return;

            if (!IsStarterRelicTip(__args))
                return;

            if (!ShouldHandle(owner))
                return;

            var power = ResolvePower();
            if (power == null)
                return;

            var preview = MagicWineFoxSpellCmd.PreviewRelease(power);
            if (preview.Segments.Count == 0)
                return;

            var damageLine = new LocString("relics", "STS2_WINE_FOX_RELIC_MAGIC_WINE_FOX_WAND.ORDER_DAMAGE");
            damageLine.Add("Damage", preview.TotalDamage.ToString("0"));

            var blockLine = new LocString("relics", "STS2_WINE_FOX_RELIC_MAGIC_WINE_FOX_WAND.ORDER_BLOCK");
            blockLine.Add("Block", preview.TotalBlock.ToString("0"));

            HoverTipHelper.AddTipToOwner(
                owner,
                damageLine.GetFormattedText() + "   " + blockLine.GetFormattedText(),
                BuildOrderRows(preview));

            TryReplaceDescriptionWithIconRows(__result, preview);
        }

        private static void TryReplaceDescriptionWithIconRows(
            NHoverTipSet tipSet,
            MagicWineFoxSpellReleasePreview preview)
        {
            var container = tipSet.GetNodeOrNull<Control>("textHoverTipContainer");
            if (container == null || !GodotObject.IsInstanceValid(container) || container.GetChildCount() == 0)
                return;

            var tipControl = container.GetChildOrNull<Control>(container.GetChildCount() - 1);
            if (tipControl == null || !GodotObject.IsInstanceValid(tipControl))
                return;

            var desc = tipControl.GetNodeOrNull<Control>("%Description");
            var descParent = desc?.GetParent();
            if (desc == null || descParent == null || !GodotObject.IsInstanceValid(descParent))
                return;

            var oldHeight = tipControl.Size.Y;
            var descIndex = desc.GetIndex();
            desc.Visible = false;

            var rowsBox = BuildOrderContainer(preview);
            descParent.AddChild(rowsBox);
            descParent.MoveChild(rowsBox, descIndex);

            tipControl.ResetSize();
            var deltaY = tipControl.Size.Y - oldHeight;
            if (Math.Abs(deltaY) > 0.5f)
                container.Size = new Vector2(container.Size.X, Math.Max(0f, container.Size.Y + deltaY));
        }

        private static VBoxContainer BuildOrderContainer(MagicWineFoxSpellReleasePreview preview)
        {
            var showDamageBadge = WineFoxModSettingsStore.SpellDamageBadgeEnabled;
            var container = new VBoxContainer
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            container.AddThemeConstantOverride("separation", RowSpacing);

            foreach (var segment in preview.Segments)
            {
                var row = CreateRow();
                var rowWidth = 0f;

                if (segment.Kind is MagicWineFoxSpellPreviewSegmentKind.Replay)
                {
                    row.AddChild(BuildPrefixLabel("↪"));
                    rowWidth += PrefixWidth + ItemSpacing;
                }
                else if (segment.Kind is MagicWineFoxSpellPreviewSegmentKind.Kept)
                {
                    row.AddChild(BuildPrefixLabel("…"));
                    rowWidth += PrefixWidth + ItemSpacing;
                }

                var first = true;

                foreach (var step in segment.Steps)
                {
                    var iconPath = step.Card is IMagicWineFoxSpellIconProvider provider
                        ? provider.SpellIconPath
                        : string.Empty;

                    if (string.IsNullOrEmpty(iconPath))
                        continue;

                    var size = step.Kind is MagicWineFoxSpellPreviewKind.Modifier
                        ? ModifierIconSize
                        : CastIconSize;

                    var arrowCost = first ? 0f : ArrowWidth + ItemSpacing;
                    var neededWidth = arrowCost + size;

                    if (row.GetChildCount() > 0 && rowWidth + neededWidth > MaxRowWidth)
                    {
                        container.AddChild(row);
                        row = CreateRow();
                        rowWidth = 0f;
                        arrowCost = 0f;
                    }

                    if (!first && arrowCost > 0f)
                    {
                        row.AddChild(BuildArrowCell());
                        rowWidth += ArrowWidth + ItemSpacing;
                    }

                    first = false;

                    var totalDamage = showDamageBadge && step.Kind is MagicWineFoxSpellPreviewKind.Cast
                        or MagicWineFoxSpellPreviewKind.Replay
                        ? (int)Math.Round(step.TotalDamage, 0, MidpointRounding.AwayFromZero)
                        : 0;

                    row.AddChild(BuildIconCell(iconPath, size, totalDamage));
                    rowWidth += size + ItemSpacing;
                }

                if (row.GetChildCount() > 0)
                    container.AddChild(row);
            }

            return container;
        }

        private static HBoxContainer CreateRow()
        {
            var row = new HBoxContainer
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            row.AddThemeConstantOverride("separation", ItemSpacing);
            return row;
        }

        private static Control BuildPrefixLabel(string text)
        {
            var label = new Label
            {
                Text = text,
                CustomMinimumSize = new Vector2(PrefixWidth, CastIconSize),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            ApplyBadgeFont(label, 18, 3, Colors.White);
            return label;
        }

        private static Control BuildArrowCell()
        {
            var cell = new Control
            {
                CustomMinimumSize = new Vector2(ArrowWidth, CastIconSize),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };

            var texture = LoadTexture(Const.Paths.SpellOrderArrow);
            if (texture != null)
            {
                var rect = new TextureRect
                {
                    Texture = texture,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    Position = new Vector2(0f, (CastIconSize - ArrowHeight) * 0.5f),
                    Size = new Vector2(ArrowWidth, ArrowHeight),
                };
                cell.AddChild(rect);
            }

            return cell;
        }

        private static Control BuildIconCell(string iconPath, float size, int totalDamage)
        {
            var cell = new Control
            {
                CustomMinimumSize = new Vector2(size, CastIconSize),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };

            var offsetY = (CastIconSize - size) * 0.5f;
            var texture = LoadTexture(iconPath);
            if (texture != null)
            {
                var rect = new TextureRect
                {
                    Texture = texture,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    Position = new Vector2(0f, offsetY),
                    Size = new Vector2(size, size),
                };
                cell.AddChild(rect);
            }

            if (totalDamage > 0)
            {
                var badge = new Label
                {
                    Text = totalDamage.ToString(),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Position = new Vector2(1f, offsetY),
                    Size = new Vector2(size + 12f, size + 2f),
                };
                ApplyBadgeFont(badge, DamageBadgeFontSize, DamageBadgeOutlineSize, DamageBadgeColor);
                cell.AddChild(badge);
            }

            return cell;
        }

        private static void ApplyBadgeFont(Label label, int fontSize, int outlineSize, Color color)
        {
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

            label.AddThemeFontSizeOverride("font_size", fontSize);
            label.AddThemeColorOverride("font_color", color);
            label.AddThemeColorOverride("font_outline_color", Colors.Black);
            label.AddThemeConstantOverride("outline_size", outlineSize);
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

        private static string BuildOrderRows(MagicWineFoxSpellReleasePreview preview)
        {
            var rows = new List<string>();

            foreach (var segment in preview.Segments)
            {
                var parts = new List<string>();

                if (segment.Kind is MagicWineFoxSpellPreviewSegmentKind.Replay)
                    parts.Add("↪ ");
                else if (segment.Kind is MagicWineFoxSpellPreviewSegmentKind.Kept)
                    parts.Add("… ");

                var first = true;

                foreach (var step in segment.Steps)
                {
                    if (!first)
                        parts.Add(ImgTag(Const.Paths.SpellOrderArrow, ArrowWidth, ArrowHeight));

                    first = false;

                    var icon = step.Card is IMagicWineFoxSpellIconProvider provider
                        ? provider.SpellIconPath
                        : string.Empty;

                    var size = step.Kind is MagicWineFoxSpellPreviewKind.Modifier
                        ? ModifierIconSize
                        : CastIconSize;

                    if (!string.IsNullOrEmpty(icon))
                        parts.Add(ImgTag(icon, size, size));
                }

                rows.Add(string.Join("", parts));
            }

            return string.Join("\n", rows);
        }

        private static string ImgTag(string path, float width, float height)
        {
            return $"[img={width:0}x{height:0}]{path}[/img]";
        }

        private static bool ShouldHandle(Control owner)
        {
            var frame = Engine.GetProcessFrames();
            if (frame != _frame)
            {
                _frame = frame;
                HandledThisFrame.Clear();
            }

            return HandledThisFrame.Add(owner);
        }

        private static Control? FindOwner(object[] args)
        {
            foreach (var arg in args)
            {
                if (arg is Control control)
                    return control;
            }

            return null;
        }

        private static bool IsStarterRelicTip(object[] args)
        {
            foreach (var arg in args)
            {
                if (arg is IHoverTip single && single.CanonicalModel is MagicWineFoxWand)
                    return true;

                if (arg is not IEnumerable<IHoverTip> tips)
                    continue;

                foreach (var tip in tips)
                {
                    if (tip.CanonicalModel is MagicWineFoxWand)
                        return true;
                }
            }

            return false;
        }

        private static MagicWineFoxSpellSlotPower? ResolvePower()
        {
            var state = CombatManager.Instance?.DebugOnlyGetState();
            var player = state == null ? null : LocalContext.GetMe(state);
            return player == null ? null : MagicWineFoxSpellCmd.GetPower(player);
        }
    }
}
