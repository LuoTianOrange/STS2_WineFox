using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class GatheringLight() : MagicWineFoxSpellCard(
        1, CardType.Attack, CardRarity.Uncommon, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(9m, ValueProp.Move),
            new("BonusPerCast", 3m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardGatheringLight);

        public override string SpellIconPath => Const.Paths.SpellIconGatheringLight;

        [SavedProperty]
        public int CastsThisCombat { get; set; }

        public override decimal PreviewDamage =>
            DynamicVars.Damage.BaseValue + DynamicVars["BonusPerCast"].BaseValue * CastsThisCombat;

        public override decimal PreviewDamageFor(CardModel? source, int extraCasts)
        {
            var bonus = DynamicVars["BonusPerCast"].BaseValue;
            var casts = (source as GatheringLight)?.CastsThisCombat ?? CastsThisCombat;

            return DynamicVars.Damage.BaseValue + bonus * (casts + extraCasts);
        }

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner is not { } owner)
                return;

            var targets = ResolveSpellTargets(context);
            if (targets.Count == 0)
                return;

            if (owner.Creature is { } caster && targets[0] is { } beamTarget)
                GatheringLightVfx.Play(caster, beamTarget);

            var bonus = DynamicVars["BonusPerCast"].BaseValue;
            var origin = context.OriginalCard as GatheringLight;
            var casts = origin?.CastsThisCombat ?? CastsThisCombat;

            await DealSpellDamage(context, DynamicVars.Damage.BaseValue + bonus * casts);

            if (origin != null)
                origin.CastsThisCombat = casts + 1;
            else
                CastsThisCombat = casts + 1;
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["BonusPerCast"].UpgradeValueBy(1m);
        }
    }
}
