using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Patching.Models;
using STS2_WineFox.Mechanics;

namespace STS2_WineFox.Patches
{
    internal sealed class SpellHitCounterPatch : IPatchMethod
    {
        public static string PatchId => "winefox_spell_hit_counter";

        public static string Description =>
            "Count damage instances dealt by a released spell so per-hit modifiers scale with hit count";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(Hook), "AfterDamageReceived", null, true),
        ];

        public static void Prefix(Creature target, CardModel? cardSource, Creature? dealer)
        {
            try
            {
                SpellHitCounter.Record(target, cardSource, dealer);
            }
            catch
            {
            }
        }
    }
}
