using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Mechanics;
using STS2RitsuLib.Patching.Models;

namespace STS2_WineFox.Patches
{
    internal sealed class SpellStretchBlockPatch : IPatchMethod
    {
        public static string PatchId => "winefox_spell_stretch_block";

        public static string Description =>
            "Allow loaded MagicWineFox block spells to apply and consume StretchPower";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(StretchPower), nameof(StretchPower.ModifyBlockAdditive), null, true),
        ];

        public static bool Prefix(
            StretchPower __instance,
            Creature target,
            ValueProp props,
            ref decimal __result)
        {
            var state = SpellBlockContext.CurrentFor(__instance.Owner);
            if (state == null || state.StretchMode == SpellBlockOverride.None)
                return true;

            if (!ReferenceEquals(target, __instance.Owner) || !props.IsPoweredCardOrMonsterMoveBlock())
            {
                __result = 0m;
                return false;
            }

            if (state.StretchMode == SpellBlockOverride.ForceSuppress)
            {
                __result = 0m;
                return false;
            }

            var amount = __instance.Amount;
            if (amount <= 0)
            {
                __result = 0m;
                return false;
            }

            __result = amount;
            if (!state.IsPreview)
            {
                state.AppliedStretchPower = __instance;
                state.AppliedStretchAmount = amount;
            }

            return false;
        }
    }

    internal sealed class SpellVambraceBlockPatch : IPatchMethod
    {
        public static string PatchId => "winefox_spell_vambrace_block";

        public static string Description =>
            "Allow loaded MagicWineFox block spells to apply Vambrace accurately without repeated doubling";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(Vambrace), nameof(Vambrace.ModifyBlockMultiplicative), null, true),
        ];

        public static bool Prefix(
            Vambrace __instance,
            ValueProp props,
            CardModel? cardSource,
            ref decimal __result)
        {
            var state = SpellBlockContext.CurrentFor(__instance.Owner?.Creature);
            if (state == null || state.VambraceMode == SpellBlockOverride.None)
                return true;

            if (!props.IsCardOrMonsterMove())
            {
                __result = 1m;
                return false;
            }

            if (state.VambraceMode == SpellBlockOverride.ForceSuppress)
            {
                __result = 1m;
                return false;
            }

            if (__instance.BlockGainedThisCombat)
            {
                __result = 1m;
                return false;
            }

            if (__instance.TriggeringCard != null
                && !ReferenceEquals(__instance.TriggeringCard, state.Card)
                && !ReferenceEquals(__instance.TriggeringCard, cardSource))
            {
                __result = 1m;
                return false;
            }

            __result = 2m;
            return false;
        }
    }

    internal sealed class SpellVambraceAfterBlockPatch : IPatchMethod
    {
        public static string PatchId => "winefox_spell_vambrace_after_block";

        public static string Description =>
            "Record Vambrace activation during loaded MagicWineFox block spell release so it consumes properly";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(Vambrace), nameof(Vambrace.AfterModifyingBlockAmount), null, true),
        ];

        public static bool Prefix(
            Vambrace __instance,
            decimal modifiedAmount,
            CardModel? cardSource,
            ref Task __result)
        {
            var state = SpellBlockContext.CurrentFor(__instance.Owner?.Creature);
            if (state == null || state.IsPreview || state.VambraceMode == SpellBlockOverride.None)
                return true;

            if (modifiedAmount > 0m)
            {
                __instance.Flash();
                __instance.Status = RelicStatus.Normal;
                __instance.TriggeringCard = cardSource ?? state.Card;
                state.TriggeredVambrace = __instance;
            }

            __result = Task.CompletedTask;
            return false;
        }
    }
}
