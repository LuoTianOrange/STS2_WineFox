using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class SourceOfChaosPower : WineFoxPower
    {
        public override PowerType Type => PowerType.Buff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.SourceOfChaosPowerIcon);

        public override bool TryModifyEnergyCostInCombat(
            CardModel card,
            decimal originalCost,
            out decimal modifiedCost)
        {
            modifiedCost = originalCost;

            if (card.Owner?.Creature != Owner)
                return false;

            if (card is not MagicWineFoxSpellCard { IsLoadable: true } spell ||
                spell is IMagicWineFoxSpellModifierCard)
                return false;

            modifiedCost = Math.Max(0m, originalCost - Math.Max(0, Amount));
            return true;
        }
    }
}
