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
    public class VoidCore() : WineFoxCardBase(
        2, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("BlockGain", VoidCorePower.BlockPerStack),
            new("DamageGain", VoidCorePower.DamagePerStack),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardVoidCore);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            RarePowerSpellVfx.PlayVoidCoreCast(Owner.Creature);
            await PowerCmd.Apply<VoidCorePower>(
                choiceContext,
                Owner.Creature,
                1m,
                Owner.Creature,
                this);
        }

        protected override void OnUpgrade()
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}
