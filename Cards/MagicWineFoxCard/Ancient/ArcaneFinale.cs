using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class ArcaneFinale() : WineFoxCardBase(
        2, CardType.Power, CardRarity.Ancient, TargetType.Self)
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("CastCount", ArcaneFinalePower.CastBonusPerStack),
            new("SlotLoss", 1m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardArcaneFinale);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (Owner is not { } owner || owner.Creature is not { } creature)
                return;

            await MagicWineFoxSpellCmd.EnsurePower(owner, choiceContext);

            await PowerCmd.Apply<ArcaneFinalePower>(
                choiceContext,
                creature,
                DynamicVars["SlotLoss"].BaseValue,
                creature,
                this);
        }

        protected override void OnUpgrade()
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}
