using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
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
    public class EnergyRay() : MagicWineFoxSpellCard(
        1, CardType.Attack, CardRarity.Common, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(8m, ValueProp.Move),
            new("Charge", 3m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardEnergyRay);

        public override string SpellIconPath => Const.Paths.SpellIconEnergyRay;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [
            HoverTipFactory.FromPower<ChargePower>(),
        ];

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            var owner = context.Owner;
            if (owner?.Creature == null)
                return;

            if (owner.Creature.CombatState is not { } combatState)
                return;

            var targets = ResolveSpellTargets(context);
            if (targets.Count == 0)
                return;

            var totalHits = ResolveHitCount(context);
            if (totalHits > 0)
            {
                if (context.TargetsAllEnemies && context.OthersDamageRatio > 0m)
                {
                    var beamTarget = targets[^1];
                    await EnergyRayVfx.PlayAsync(owner.Creature, beamTarget, targets);
                    await DealSpellDamage(context, DynamicVars.Damage.BaseValue);
                }
                else
                {
                    var playedBeam = false;
                    var attack = MagicWineFoxSpellCmd.PrepareSpellAttack(
                        DamageCmd.Attack(context.DamageWithModifiers(DynamicVars.Damage.BaseValue))
                            .FromCard(context.SourceCard, context.Play)
                            .WithHitCount(totalHits)
                            .WithAttackerAnim("Cast", 0.35f)
                            .BeforeDamage(async () =>
                            {
                                if (playedBeam)
                                    return;

                                playedBeam = true;
                                var beamTarget = targets[^1];
                                await EnergyRayVfx.PlayAsync(owner.Creature, beamTarget, targets);
                            }));

                    if (context.TargetsAllEnemies)
                        await attack.TargetingAllOpponents(combatState).Execute(context.ChoiceContext);
                    else if (context.RandomTargets)
                        await attack.TargetingRandomOpponents(combatState).Execute(context.ChoiceContext);
                    else
                        await attack.Targeting(targets[0]).Execute(context.ChoiceContext);
                }
            }

            await ChargePower.Gain(
                context.ChoiceContext,
                owner.Creature,
                DynamicVars["Charge"].BaseValue,
                context.SourceCard);
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Damage.UpgradeValueBy(3m);
            DynamicVars["Charge"].UpgradeValueBy(2m);
        }
    }
}
