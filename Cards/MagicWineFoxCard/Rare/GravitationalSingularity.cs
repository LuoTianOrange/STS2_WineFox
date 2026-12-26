using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Powers;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class GravitationalSingularity() : MagicWineFoxSpellCard(
        2, CardType.Attack, CardRarity.Rare, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(18m, ValueProp.Move),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardGravitationalSingularity);

        public override string SpellIconPath => Const.Paths.SpellIconGravitationalSingularity;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner is not { } owner)
                return;

            var targets = ResolveSpellTargets(context);
            if (targets.Count == 0)
                return;

            if (owner.Creature is { } vfxCaster)
                MagicBeamAndStrikeSpellVfx.PlayGravitationalSingularity(vfxCaster, targets);

            await DealSpellDamage(context, DynamicVars.Damage.BaseValue);

            foreach (var enemy in targets.Where(e => e.IsAlive).ToList())
            {
                if (enemy.HasPower<GravitationalSingularityPower>())
                    continue;

                await PowerCmd.Apply<GravitationalSingularityPower>(
                    context.ChoiceContext,
                    enemy,
                    1m,
                    owner.Creature,
                    context.SourceCard);
            }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Damage.UpgradeValueBy(3);
        }
    }
}
