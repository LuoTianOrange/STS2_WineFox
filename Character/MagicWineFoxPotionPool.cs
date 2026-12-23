using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;
using STS2_WineFox.Potions;
using STS2_WineFox.Settings;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Character
{
    public class MagicWineFoxPotionPool : TypeListPotionPoolModel
    {
        public override string EnergyColorName => Const.MagicEnergyColorName;
        public override string? BigEnergyIconPath => Const.Paths.MagicEnergyIcon;
        public override string? TextEnergyIconPath => Const.Paths.MagicEnergyIcon;
        public override Color LabOutlineColor => MagicWineFox.Color;

        public override IEnumerable<PotionModel> GetUnlockedPotions(UnlockState unlockState)
        {
            if (!WineFoxRuntimeSettings.PotionsEnabled)
                return [];

            var own = base.GetUnlockedPotions(unlockState);
            var shared = ModelDb.PotionPool<WineFoxPotionPool>()
                .GetUnlockedPotions(unlockState)
                .Where(potion => potion is not StressPotion);

            return own.Concat(shared).Distinct();
        }
    }
}
