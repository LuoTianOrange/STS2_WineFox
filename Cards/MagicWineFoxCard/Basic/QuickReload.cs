using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Cards.WineFoxCard;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    [RegisterCharacterStarterCard(typeof(MagicWineFox))]
    public class QuickReload() : WineFoxCardBase(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
    {
        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardQuickReload);

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new CardsVar(1),
        ];

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (Owner is not { } owner)
                return;

            await MagicWineFoxSpellCmd.DrawSpellsIntoHand(
                choiceContext, owner, (int)DynamicVars.Cards.BaseValue, true);

            await SpellModifierFactory.ChooseOneOfRandomToHand(
                choiceContext, owner, CardRarity.Common, exactRarity: CardRarity.Common);
        }

        protected override void OnUpgrade()
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}
