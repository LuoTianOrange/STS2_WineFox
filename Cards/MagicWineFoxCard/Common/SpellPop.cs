using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Cards.WineFoxCard;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models.Capabilities;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class SpellPop() : WineFoxCardBase(
        1, CardType.Skill, CardRarity.Common, TargetType.None)
    {
        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardSpellPop);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (Owner is not { } owner)
                return;

            var power = MagicWineFoxSpellCmd.GetPower(owner);
            if (power?.DrainOldest() is { } oldest)
            {
                // 槽里那份是装填时的克隆，原卡还在弃牌堆里躺着。
                // 这里要把原卡挪回手牌，而不是把克隆当成新牌塞进来。
                var card = oldest.SourceCard is { } source && !ReferenceEquals(source, oldest.Card)
                    ? source
                    : oldest.Card;

                await CardPileCmd.Add(card, PileType.Hand);
                card.GetOrCreateCapability<TemporaryRetainCapability>();
            }

            await SpellModifierFactory.ChooseOneOfRandomToHand(
                choiceContext, owner, Rarity, exactRarity: Rarity);
        }

        protected override void OnUpgrade()
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}
