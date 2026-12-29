using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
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
    public class FrozenBall() : MagicWineFoxSpellCard(
        1, CardType.Attack, CardRarity.Uncommon, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(8m, ValueProp.Move),
            new PowerVar<WeakPower>(1m),
            new("PerBurn", 2m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardFrozenBall);

        public override string SpellIconPath => Const.Paths.SpellIconFrozenBall;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [
            HoverTipFactory.FromPower<WeakPower>(),
            HoverTipFactory.FromPower<BurningPower>(),
        ];

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner?.Creature is not { } caster)
                return;

            var target = ResolveSpellTarget(context);
            if (target == null)
                return;

            var removed = 0m;

            if (target.GetPower<BurningPower>() is { Amount: > 0 } burn)
            {
                removed = burn.Amount;
                await PowerCmd.Remove(burn);
            }

            var bonus = removed * DynamicVars["PerBurn"].BaseValue;

            MagicProjectileSpellVfx.PlayFrozenBall(caster, target, removed > 0m);

            await MagicWineFoxSpellCmd.PrepareSpellAttack(
                DamageCmd.Attack(context.DamageWithModifiers(DynamicVars.Damage.BaseValue + bonus))
                    .FromCard(context.SourceCard, context.Play))
                .Targeting(target)
                .Execute(context.ChoiceContext);

            if (!target.IsAlive)
                return;

            await PowerCmd.Apply<WeakPower>(
                context.ChoiceContext,
                target,
                DynamicVars["WeakPower"].BaseValue,
                caster,
                context.SourceCard);
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Damage.UpgradeValueBy(2m);
            DynamicVars["WeakPower"].UpgradeValueBy(1m);
        }
    }
}
