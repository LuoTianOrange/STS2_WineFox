using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class Lightsaber() : MagicWineFoxSpellCard(
        1, CardType.Attack, CardRarity.Uncommon, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(4m, ValueProp.Move),
            new("Bonus", 2m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardLightsaber);

        public override string SpellIconPath => Const.Paths.SpellIconLightsaber;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        public override SpellTraits Traits => new() { HitCount = 3 };

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            var owner = context.Owner;
            var target = ResolveSpellTarget(context);
            if (owner?.Creature is not { CombatState: { } combatState } caster || target == null)
                return;

            var bonus = DynamicVars["Bonus"].BaseValue;
            var hits = ResolveHitCount(context);
            if (hits <= 0)
                return;

            MagicBeamAndStrikeSpellVfx.PlayLightsaberTriBeam(caster, target, hits);

            await using var attackContext = await SpellAttackContext.CreateAsync(
                combatState, context.ChoiceContext, context.SourceCard, context.Play);

            await MagicWineFoxSpellCmd.TriggerSpellAttackAnimAsync(caster);

            for (var hit = 0; hit < hits; hit++)
            {
                if (!target.IsAlive)
                    break;

                var blockBefore = target.Block;

                await attackContext.DealDamageAsync(
                    [target],
                    context.DamageWithModifiers(DynamicVars.Damage.BaseValue));

                if (!target.IsAlive)
                    break;

                if (target.Block >= blockBefore)
                    continue;

                await attackContext.DealDamageAsync(
                    [target],
                    context.DamageWithModifiers(bonus));
            }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Bonus"].UpgradeValueBy(1m);
        }
    }
}
