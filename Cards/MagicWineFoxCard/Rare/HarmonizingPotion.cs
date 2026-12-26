using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard.Rare
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class HarmonizingPotion() : MagicWineFoxSpellCard(
        0, CardType.Skill, CardRarity.Rare, TargetType.Self), IMagicWineFoxSpellCard
    {
        public override SpellTraits Traits =>
            new()
            {
                AttackSpell = false,
                SupportSpell = true,
                TargetSelf = true,
                LingerCount = IsUpgraded ? 4 : 3
            };

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardHarmonizingPotion);

        public override string SpellIconPath => Const.Paths.SpellIconHarmonizingPotion;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [
            HoverTipFactory.FromCard<MegaCrit.Sts2.Core.Models.Cards.Wish>(),
        ];

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner is not { } owner || owner.Creature?.CombatState is not { } combatState)
                return;

            MagicSupportAndShieldSpellVfx.PlayHarmonizingPotion(owner.Creature);

            var wish = combatState.CreateCard<MegaCrit.Sts2.Core.Models.Cards.Wish>(owner);
            if (context.IsTurnEnd || owner.PlayerCombatState?.Phase == MegaCrit.Sts2.Core.Combat.PlayerTurnPhase.End)
                wish.GiveSingleTurnRetain();

            CardCmd.PreviewCardPileAdd(
                await CardPileCmd.AddGeneratedCardToCombat(wish, PileType.Hand, owner));
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
        }
    }
}
