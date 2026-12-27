using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class InviteTheFlamePower : WineFoxPower
    {
        public override PowerType Type => PowerType.Buff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.InviteTheFlamePowerIcon);

        public override async Task AfterDamageReceived(
            PlayerChoiceContext choiceContext,
            Creature target,
            DamageResult result,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource)
        {
            if (target != Owner)
                return;

            if (result.UnblockedDamage <= 0)
                return;

            if (dealer == null || dealer == Owner || !dealer.IsAlive || !dealer.IsEnemy)
                return;

            if (Amount <= 0m)
                return;

            Flash();

            await PowerCmd.Apply<BurningPower>(
                choiceContext,
                dealer,
                Amount,
                Owner,
                cardSource);
        }
    }
}
