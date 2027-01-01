using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Mechanics;
using STS2RitsuLib.Patching.Models;

namespace STS2_WineFox.Patches
{
    internal sealed class SpellLethalityPatch : IPatchMethod
    {
        public static string PatchId => "winefox_spell_lethality";

        public static string Description =>
            "Allow loaded MagicWineFox attack spells to receive LethalityPower when they are the first attack played this turn";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(LethalityPower), nameof(LethalityPower.ModifyDamageMultiplicative), null, true),
        ];

        public static void Postfix(
            LethalityPower __instance,
            ValueProp props,
            CardModel? cardSource,
            ref decimal __result)
        {
            if (!props.IsPoweredAttack() || cardSource == null || cardSource.Owner?.Creature != __instance.Owner)
                return;

            var overrideMode = SpellLethalityContext.ResolveOverride(__instance.Owner, cardSource);
            if (overrideMode == SpellLethalityOverride.ForceAllow)
                __result = 1m + (decimal)__instance.Amount / 100m;
            else if (overrideMode == SpellLethalityOverride.ForceSuppress)
                __result = 1m;
        }
    }
}
