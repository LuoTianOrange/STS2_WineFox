using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Character;
using STS2_WineFox.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class Short() : WineFoxCardBase(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new CardsVar(1),
            new("Charge", 4m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardShort);

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [
            HoverTipFactory.FromPower<ChargePower>(),
        ];

        public override async Task AfterCardDrawn(
            PlayerChoiceContext choiceContext,
            CardModel card,
            bool fromHandDraw)
        {
            if (card != this || Pile?.Type != PileType.Hand)
                return;

            await CardCmd.AutoPlay(choiceContext, this, null);
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (Owner is not { } owner || owner.Creature is not { } creature)
                return;

            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, owner);

            if (CombatManager.Instance.ShouldSkipCombatEffect || !creature.IsAlive)
                return;

            await ChargePower.Gain(
                choiceContext,
                creature,
                DynamicVars["Charge"].BaseValue,
                this);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Charge"].UpgradeValueBy(2m);
        }
    }
}
