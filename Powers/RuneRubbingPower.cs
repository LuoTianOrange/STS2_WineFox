using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    /// <summary>
    ///     符文拓印：每个回合开始时随机获得法术修正，有小概率获得更高品质。
    /// </summary>
    [RegisterPower]
    public class RuneRubbingPower : WineFoxPower
    {
        private const int HigherQualityPercent = 10;

        public override PowerType Type => PowerType.Buff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.RuneRubbingPowerIcon);

        protected override async Task OnAfterPlayerTurnStart(
            PlayerChoiceContext choiceContext,
            Player player)
        {
            if (player.Creature != Owner)
                return;

            var count = (int)Math.Max(0m, Amount);

            for (var i = 0; i < count; i++)
            {
                var rarity = RollRarity(player);

                await SpellModifierFactory.GrantRandomToHand(
                    choiceContext,
                    player,
                    null,
                    rarity,
                    rarity);
            }
        }

        private static CardRarity RollRarity(Player player)
        {
            var rng = player.RunState.Rng.CombatCardGeneration;

            if (rng.NextInt(100) >= HigherQualityPercent)
                return CardRarity.Common;

            return rng.NextInt(2) == 0 ? CardRarity.Uncommon : CardRarity.Rare;
        }
    }
}
