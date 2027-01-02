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
    public class PainSealing() : WineFoxCardBase(
        2, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("DeferPercent", PainSealingPower.BaseDeferPercent),
            new("ClearAmount", PainSealingPower.ClearPerSpell),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardPainSealing);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (Owner?.Creature is not { } creature)
                return;

            RarePowerSpellVfx.PlayPainSealingCast(creature);

            var deferPercent = (int)DynamicVars["DeferPercent"].BaseValue;
            var existing = creature.GetPower<PainSealingPower>();
            if (existing != null)
            {
                existing.ApplyDeferPercent(deferPercent);
                existing.Flash();
                return;
            }

            var applied = await PowerCmd.Apply<PainSealingPower>(
                choiceContext,
                creature,
                1m,
                creature,
                this);

            (applied ?? creature.GetPower<PainSealingPower>())?.ApplyDeferPercent(deferPercent);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["DeferPercent"].UpgradeValueBy(
                PainSealingPower.UpgradedDeferPercent - PainSealingPower.BaseDeferPercent);
        }
    }
}
