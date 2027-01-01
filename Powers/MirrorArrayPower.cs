using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2_WineFox.Nodes;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class MirrorArrayPower : WineFoxPower
    {
        private bool _consumedThisTurn;

        public override PowerType Type => PowerType.Buff;
        public override PowerStackType StackType => PowerStackType.Counter;
        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.MirrorArrayPowerIcon);

        public bool ConsumedThisTurn => _consumedThisTurn;

        public bool TryConsumeForTurn(out int extraApplies)
        {
            extraApplies = 0;
            if (_consumedThisTurn || Amount <= 0)
                return false;

            _consumedThisTurn = true;
            extraApplies = Amount;
            Flash();
            if (Owner != null)
            {
                NMirrorArrayVfx.PulseFor(Owner);
                RarePowerSpellVfx.PlayMirrorArrayTrigger(Owner);
            }
            return true;
        }

        public override Task AfterApplied(Creature? applier, CardModel? cardSource)
        {
            _consumedThisTurn = false;
            return base.AfterApplied(applier, cardSource);
        }

        public override Task AfterRemoved(Creature oldOwner)
        {
            _consumedThisTurn = false;
            return base.AfterRemoved(oldOwner);
        }

        protected override Task OnAfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
        {
            if (player.Creature == Owner)
                _consumedThisTurn = false;

            return Task.CompletedTask;
        }
    }
}
