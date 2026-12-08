using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    /// <summary>
    ///     量子锁定：本回合内该生物受到的攻击伤害翻倍。
    /// </summary>
    [RegisterPower]
    public class QuantumLockPower : WineFoxPower
    {
        public override PowerType Type => PowerType.Debuff;

        public override PowerStackType StackType => PowerStackType.Single;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.QuantumLockPowerIcon);

        public override decimal ModifyDamageMultiplicative(
            Creature? target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            CardPlay? cardPlay)
        {
            if (!ReferenceEquals(target, Owner))
                return 1m;

            if (!props.IsPoweredAttack())
                return 1m;

            if (cardSource == null)
                return 1m;

            Flash();
            return 2m;
        }

        /// <summary>轮到施加者一方回合结束时失效。</summary>
        public override async Task AfterSideTurnEnd(
            PlayerChoiceContext choiceContext,
            CombatSide side,
            IEnumerable<Creature> participants)
        {
            if (side == Owner.Side)
                return;

            await PowerCmd.Remove(this);
        }
    }
}
