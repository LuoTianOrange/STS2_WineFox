using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class Meteor() : MagicWineFoxSpellCard(
        2, CardType.Attack, CardRarity.Uncommon, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(10m, ValueProp.Move),
            new("Burn", 3m),
        ];

        [SavedProperty] public int ExtraBurnApplications { get; set; }

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardMeteor);

        public override string SpellIconPath => Const.Paths.SpellIconMeteor;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [
            HoverTipFactory.FromPower<BurningPower>(),
        ];

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner is not { } owner || owner.Creature == null)
                return;

            var origin = context.OriginalCard as Meteor;
            var applications = 1 + Math.Max(0, origin?.ExtraBurnApplications ?? ExtraBurnApplications);

            await DealSpellDamage(context, DynamicVars.Damage.BaseValue);

            var burn = DynamicVars["Burn"].BaseValue;

            for (var i = 0; i < applications; i++)
            {
                foreach (var target in ResolveSpellTargets(context).Where(target => target.IsAlive).ToList())
                {
                    await PowerCmd.Apply<BurningPower>(
                        context.ChoiceContext,
                        target,
                        burn,
                        owner.Creature,
                        context.SourceCard);
                }
            }

            if (origin != null)
                origin.ExtraBurnApplications = applications;
            else
                ExtraBurnApplications = applications;
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Burn"].UpgradeValueBy(2m);
        }
    }
}
