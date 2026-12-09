using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2_WineFox.Mechanics;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    /// <summary>
    ///     头脑风暴：每回合前若干次打出法术修正时抽一张牌。
    /// </summary>
    [RegisterPower]
    public class BrainstormPower : WineFoxPower
    {
        public override PowerType Type => PowerType.Buff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.BrainstormPowerIcon);

        private int _triggeredThisTurn;

        protected override Task OnAfterPlayerTurnStart(
            PlayerChoiceContext choiceContext,
            Player player)
        {
            if (player.Creature == Owner)
                _triggeredThisTurn = 0;

            return Task.CompletedTask;
        }

        public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
        {
            if (Owner?.Player is not { } player)
                return;

            if (cardPlay.Card?.Owner != player)
                return;

            if (cardPlay.Card is not IMagicWineFoxSpellModifierCard)
                return;

            if (_triggeredThisTurn >= Amount)
                return;

            _triggeredThisTurn++;
            Flash();

            await CardPileCmd.Draw(context, 1, player);
        }
    }
}
