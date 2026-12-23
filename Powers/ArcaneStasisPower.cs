using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class ArcaneStasisPower : WineFoxPower
    {
        private static readonly HashSet<Type> ProtectedBuffTypes =
        [
            typeof(SandpitPower),
            typeof(BurrowedPower),
            typeof(SlumberPower),
            typeof(AsleepPower),
            typeof(MinionPower),
            typeof(ReattachPower),
            typeof(AdaptablePower),
            typeof(IllusionPower),
            typeof(HatchPower),
            typeof(BattlewornDummyTimeLimitPower),
            typeof(CountdownPower),
            typeof(DieForYouPower),
            typeof(SteamEruptionPower),
            typeof(BackAttackLeftPower),
            typeof(BackAttackRightPower),
        ];

        private List<SuspendedBuff> _suspended = [];

        public override PowerType Type => PowerType.Debuff;

        public override PowerStackType StackType => PowerStackType.Single;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.ArcaneStasisPowerIcon);

        public static bool IsRemovableBuff(PowerModel power, Creature owner)
        {
            if (!power.IsVisible)
                return false;

            if (power.TypeForCurrentAmount != PowerType.Buff)
                return false;

            if (power.InstanceType == PowerInstanceType.Instanced)
                return false;

            if (power.OwnerIsSecondaryEnemy
                || !power.ShouldPowerBeRemovedAfterOwnerDeath()
                || !power.ShouldCreatureBeRemovedFromCombatAfterDeath(owner))
                return false;

            return !ProtectedBuffTypes.Contains(power.GetType());
        }

        internal void RecordSuspended(IEnumerable<SuspendedBuff> entries)
        {
            _suspended.AddRange(entries);
            Flash();
        }

        protected override void DeepCloneFields()
        {
            base.DeepCloneFields();
            _suspended = [.. _suspended];
        }

        public override Task AfterRemoved(Creature oldOwner)
        {
            _suspended.Clear();
            return base.AfterRemoved(oldOwner);
        }

        public override async Task AfterSideTurnStart(
            CombatSide side,
            IReadOnlyList<Creature> participants,
            ICombatState combatState)
        {
            if (side != CombatSide.Player)
                return;

            if (Owner is not { IsAlive: true } owner || !ReferenceEquals(owner.CombatState, combatState))
            {
                _suspended.Clear();
                return;
            }

            var entries = _suspended.ToList();
            _suspended.Clear();

            Flash();
            await PowerCmd.Remove(this);

            if (CombatManager.Instance.ShouldSkipCombatEffect || !owner.IsAlive)
                return;

            var choiceContext = new ThrowingPlayerChoiceContext();

            foreach (var entry in entries)
            {
                try
                {
                    var existing = owner.GetPower(entry.PowerId);
                    if (existing != null)
                    {
                        if (existing.StackType == PowerStackType.Counter)
                            await PowerCmd.ModifyAmount(choiceContext, existing, entry.Amount, entry.Applier, null);

                        continue;
                    }

                    var canonical = ModelDb.GetById<PowerModel>(entry.PowerId);
                    var restored = canonical.ToMutable();
                    var applyAmount = (decimal)entry.Amount;

                    if (combatState.Players.Count > 1
                        && (owner.IsPrimaryEnemy || owner.IsSecondaryEnemy)
                        && restored.ShouldScaleInMultiplayer)
                    {
                        var scaledUnit = restored.GetScaledAmountForMultiplayer(
                            combatState, entry.Applier, 1m, owner, null);
                        if (scaledUnit > 0m)
                            applyAmount = Math.Max(1m, Math.Round(entry.Amount / scaledUnit, 4));
                    }

                    await PowerCmd.Apply(choiceContext, restored, owner, applyAmount, entry.Applier, null);

                    if (owner.GetPower(entry.PowerId) is { StackType: PowerStackType.Counter } applied
                        && applied.Amount != entry.Amount)
                        applied.SetAmount(entry.Amount, silent: true);
                }
                catch (Exception ex)
                {
                    Main.Logger.Error($"[ArcaneStasis] Failed to restore power {entry.PowerId}: {ex.Message}");
                }
            }
        }

        internal readonly record struct SuspendedBuff(ModelId PowerId, int Amount, Creature? Applier);
    }
}
