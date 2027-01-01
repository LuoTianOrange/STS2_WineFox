using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Character;
using STS2_WineFox.Powers;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class ElementalCataclysm() : WineFoxCardBase(
        3, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("Amount", 2m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardElementalCataclysm);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            RarePowerSpellVfx.PlayElementalCataclysmCast(Owner.Creature);
            await PowerCmd.Apply<ElementalCataclysmPower>(
                choiceContext,
                Owner.Creature,
                DynamicVars["Amount"].BaseValue,
                Owner.Creature,
                this);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Amount"].UpgradeValueBy(1m);
        }
    }
}
