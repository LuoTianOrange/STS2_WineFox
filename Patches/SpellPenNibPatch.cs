using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2_WineFox.Mechanics;
using STS2RitsuLib.Patching.Models;

namespace STS2_WineFox.Patches
{
    internal sealed class SpellPenNibBeforePlayPatch : IPatchMethod
    {
        public static string PatchId => "winefox_spell_pen_nib_before_play";

        public static string Description =>
            "Record when a loadable MagicWineFox attack spell triggers PenNib's 10th attack";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(PenNib), nameof(PenNib.BeforeCardPlayed), null, true),
        ];

        public static void Postfix(PenNib __instance, CardPlay cardPlay)
        {
            if (__instance.Owner == null || cardPlay.Card.Owner != __instance.Owner)
                return;

            if (cardPlay.Card is not MagicWineFoxSpellCard { IsLoadable: true })
                return;

            if (cardPlay.Card.Type != CardType.Attack)
                return;

            if (__instance.AttacksPlayed == 0 && ReferenceEquals(__instance.AttackToDouble, cardPlay.Card))
                SpellPenNibContext.MarkArmedPlay(__instance.Owner, cardPlay);
        }
    }

    internal sealed class SpellPenNibAfterPlayPatch : IPatchMethod
    {
        public static string PatchId => "winefox_spell_pen_nib_after_play";

        public static string Description =>
            "Clear unconsumed PenNib armed marker after card play finishes";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(PenNib), nameof(PenNib.AfterCardPlayed), null, true),
        ];

        public static void Postfix(PenNib __instance, CardPlay cardPlay)
        {
            if (__instance.Owner == null || cardPlay.Card.Owner != __instance.Owner)
                return;

            SpellPenNibContext.ClearArmedPlay(__instance.Owner, cardPlay);
        }
    }

    internal sealed class SpellPenNibDamagePatch : IPatchMethod
    {
        public static string PatchId => "winefox_spell_pen_nib_damage";

        public static string Description =>
            "Apply PenNib 2x damage to armed loaded MagicWineFox attack spells and prevent free 2x at counter 9";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(PenNib), nameof(PenNib.ModifyDamageMultiplicative), null, true),
        ];

        public static void Postfix(
            PenNib __instance,
            ValueProp props,
            MegaCrit.Sts2.Core.Entities.Creatures.Creature? dealer,
            CardModel? cardSource,
            ref decimal __result)
        {
            if (!props.IsPoweredAttack() || cardSource == null || __instance.Owner?.Creature == null)
                return;

            if (dealer != __instance.Owner.Creature && dealer != __instance.Owner.Osty)
                return;

            var overrideMode = SpellPenNibContext.ResolveOverride(__instance.Owner.Creature, cardSource);
            if (overrideMode == SpellPenNibOverride.ForceAllow)
                __result = 2m;
            else if (overrideMode == SpellPenNibOverride.ForceSuppress)
                __result = 1m;
        }
    }
}
