using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2_WineFox.Nodes;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class ElementalCataclysmPower : WineFoxPower
    {
        private bool _isApplyingBonus;

        public override PowerType Type => PowerType.Buff;
        public override PowerStackType StackType => PowerStackType.Counter;
        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.ElementalCataclysmPowerIcon);

        private readonly record struct DebuffCandidate(
            Type PowerType,
            Func<Creature, bool> CanApply,
            Func<PlayerChoiceContext, Creature, Creature, decimal, Task> ApplyAsync);

        private static readonly DebuffCandidate[] DebuffPool =
        [
            new(typeof(BurningPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<BurningPower>(ctx, target, amt, applier, null)),
            new(typeof(PoisonPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<PoisonPower>(ctx, target, amt, applier, null)),
            new(typeof(DoomPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<DoomPower>(ctx, target, amt, applier, null)),
            new(typeof(ConstrictPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<ConstrictPower>(ctx, target, amt, applier, null)),
            new(typeof(DisintegrationPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<DisintegrationPower>(ctx, target, amt, applier, null)),
            new(typeof(DemisePower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<DemisePower>(ctx, target, amt, applier, null)),
            new(typeof(MagicBombPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<MagicBombPower>(ctx, target, amt, applier, null)),
            new(typeof(StranglePower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<StranglePower>(ctx, target, amt, applier, null)),
            new(typeof(OblivionPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<OblivionPower>(ctx, target, amt, applier, null)),
            new(typeof(WeakPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<WeakPower>(ctx, target, amt, applier, null)),
            new(typeof(VulnerablePower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<VulnerablePower>(ctx, target, amt, applier, null)),
            new(typeof(FrailPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<FrailPower>(ctx, target, amt, applier, null)),
            new(typeof(NoBlockPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<NoBlockPower>(ctx, target, amt, applier, null)),
            new(typeof(SlowPower), target => !target.HasPower<SlowPower>(),
                (ctx, target, applier, amt) => PowerCmd.Apply<SlowPower>(ctx, target, amt, applier, null)),
            new(typeof(DebilitatePower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<DebilitatePower>(ctx, target, amt, applier, null)),
            new(typeof(ShrinkPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<ShrinkPower>(ctx, target, amt, applier, null)),
            new(typeof(TaintedPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<TaintedPower>(ctx, target, amt, applier, null)),
            new(typeof(ImbalancedPower), target => !target.HasPower<ImbalancedPower>(),
                (ctx, target, applier, _) => PowerCmd.Apply<ImbalancedPower>(ctx, target, 1m, applier, null)),
            new(typeof(StrengthPower), _ => true,
                (ctx, target, applier, amt) => PowerCmd.Apply<StrengthPower>(ctx, target, -amt, applier, null)),
            new(typeof(ArcaneStasisPower), _ => true, ApplyArcaneStasisAsync),
            new(typeof(GravitationalSingularityPower), target => !target.HasPower<GravitationalSingularityPower>(),
                (ctx, target, applier, _) => PowerCmd.Apply<GravitationalSingularityPower>(ctx, target, 1m, applier, null)),
            new(typeof(QuantumLockPower), target => !target.HasPower<QuantumLockPower>(),
                (ctx, target, applier, _) => PowerCmd.Apply<QuantumLockPower>(ctx, target, 1m, applier, null)),
        ];

        private static async Task ApplyArcaneStasisAsync(
            PlayerChoiceContext choiceContext,
            Creature target,
            Creature applier,
            decimal amount)
        {
            var removable = target.Powers
                .Where(power => ArcaneStasisPower.IsRemovableBuff(power, target))
                .ToList();

            var suspended = new List<ArcaneStasisPower.SuspendedBuff>(removable.Count);
            foreach (var buff in removable)
            {
                if (!target.IsAlive || !target.Powers.Contains(buff))
                    continue;

                suspended.Add(ArcaneStasisPower.SuspendedBuff.Capture(buff));
                await PowerCmd.Remove(buff);
            }

            if (!target.IsAlive)
                return;

            var applied = await PowerCmd.Apply<ArcaneStasisPower>(choiceContext, target, amount, applier, null);
            if (suspended.Count > 0
                && (applied ?? target.GetPower<ArcaneStasisPower>()) is { } stasis
                && target.Powers.Contains(stasis))
                stasis.RecordSuspended(suspended);
        }

        public override async Task AfterPowerAmountChanged(
            PlayerChoiceContext choiceContext,
            PowerModel power,
            decimal amount,
            Creature? applier,
            CardModel? cardSource)
        {
            if (_isApplyingBonus || Amount <= 0 || Owner == null)
                return;

            if (!ReferenceEquals(applier, Owner))
                return;

            if (power.Owner is not { IsAlive: true, IsEnemy: true } target)
                return;

            if (CombatManager.Instance.ShouldSkipCombatEffect || target.CombatState is not { } combatState)
                return;

            var isNegativeStrength = power is StrengthPower && amount < 0m;
            var isDebuffApplied = (power.TypeForCurrentAmount == PowerType.Debuff && amount > 0m) || isNegativeStrength;
            if (!isDebuffApplied)
                return;

            var sourceType = power.GetType();
            var candidates = DebuffPool
                .Where(entry => entry.PowerType != sourceType && entry.CanApply(target))
                .ToList();

            if (candidates.Count == 0)
                return;

            var chosen = combatState.RunState.Rng.CombatCardSelection.NextItem(candidates);
            if (chosen.ApplyAsync == null)
                return;

            _isApplyingBonus = true;
            try
            {
                Flash();
                NElementalCataclysmVfx.PulseFor(Owner);
                RarePowerSpellVfx.PlayElementalCataclysmDebuffPulse(target);
                await chosen.ApplyAsync(choiceContext, target, Owner, Amount);
            }
            finally
            {
                _isApplyingBonus = false;
            }
        }

        public override async Task AfterSideTurnEnd(
            PlayerChoiceContext choiceContext,
            CombatSide side,
            IEnumerable<Creature> participants)
        {
            if (Owner == null || side != Owner.Side || CombatManager.Instance.ShouldSkipCombatEffect)
                return;

            if (Owner.CombatState is not { } combatState)
                return;

            var enemiesWithBurn = combatState.HittableEnemies
                .Where(enemy => enemy.IsAlive && enemy.HasPower<BurningPower>())
                .ToList();

            if (enemiesWithBurn.Count == 0)
                return;

            Flash();
            NElementalCataclysmVfx.PulseFor(Owner);
            foreach (var enemy in enemiesWithBurn)
            {
                if (!enemy.IsAlive)
                    continue;

                var burning = enemy.GetPower<BurningPower>();
                if (burning != null && burning.Amount > 0)
                {
                    RarePowerSpellVfx.PlayElementalCataclysmBurnTrigger(enemy);
                    await burning.TriggerExtraTickAsync(choiceContext);
                }
            }
        }
    }
}
