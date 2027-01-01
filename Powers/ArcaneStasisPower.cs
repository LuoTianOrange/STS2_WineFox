using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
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
        private bool _discardedOnTransition;
        private int _capturedTestSubjectRespawns = -1;
        private bool _capturedCeremonialBeastSecondPhase;

        public override PowerType Type => PowerType.Debuff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.ArcaneStasisPowerIcon);

        public static bool IsRemovableBuff(PowerModel power, Creature owner)
        {
            if (!power.IsVisible)
                return false;

            if (power.TypeForCurrentAmount != PowerType.Buff)
                return false;

            if (power.InstanceType == PowerInstanceType.Instanced && power is not WitheringPresencePower)
                return false;

            if (power.OwnerIsSecondaryEnemy
                || !power.ShouldPowerBeRemovedAfterOwnerDeath()
                || !power.ShouldCreatureBeRemovedFromCombatAfterDeath(owner))
                return false;

            return !ProtectedBuffTypes.Contains(power.GetType());
        }

        internal void RecordSuspended(IEnumerable<SuspendedBuff> entries)
        {
            if (_discardedOnTransition || Owner is not { IsAlive: true } || !Owner.Powers.Contains(this))
                return;

            _suspended.AddRange(entries);
            InvokeDisplayAmountChanged();
            Flash();
        }

        internal void AddSuspendedPowersArg(LocString description)
        {
            if (_suspended.Count == 0)
            {
                description.Add("SuspendedPowersClause", string.Empty);
                return;
            }

            var separator = LocString.Exists("powers", $"{Id.Entry}.separator")
                ? new LocString("powers", $"{Id.Entry}.separator").GetFormattedText()
                : ", ";

            var formatted = FormatSuspendedEntries();
            var clause = new LocString("powers", $"{Id.Entry}.suspendedClause");
            clause.Add("PowerList", string.Join(separator, formatted));

            description.Add("SuspendedPowersClause", clause.GetFormattedText());
        }

        private List<string> FormatSuspendedEntries()
        {
            var result = new List<string>();
            var grouped = new Dictionary<ModelId, (PowerModel Canonical, int TotalAmount)>();
            var order = new List<ModelId>();

            foreach (var entry in _suspended)
            {
                var canonical = ModelDb.GetById<PowerModel>(entry.PowerId);

                if (canonical is WitheringPresencePower)
                {
                    var title = canonical.Title.GetFormattedText();
                    var count = entry.CardsLeft.HasValue ? (int)entry.CardsLeft.Value : entry.Amount;
                    result.Add($"{title}({count})");
                    continue;
                }

                if (grouped.TryGetValue(entry.PowerId, out var existing))
                {
                    grouped[entry.PowerId] = (existing.Canonical, existing.TotalAmount + entry.Amount);
                }
                else
                {
                    grouped[entry.PowerId] = (canonical, entry.Amount);
                    order.Add(entry.PowerId);
                }
            }

            foreach (var powerId in order)
            {
                var (canonical, totalAmount) = grouped[powerId];
                var title = canonical.Title.GetFormattedText();
                result.Add(canonical.StackType == PowerStackType.Counter
                    ? $"{title}×{totalAmount}"
                    : title);
            }

            return result;
        }

        protected override void DeepCloneFields()
        {
            base.DeepCloneFields();
            _suspended = [.. _suspended];
        }

        public override Task AfterApplied(Creature? applier, CardModel? cardSource)
        {
            _discardedOnTransition = false;
            CapturePhaseSnapshot(Owner);
            return base.AfterApplied(applier, cardSource);
        }

        public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
        {
            if (creature == Owner && creature.IsDead)
                DiscardSuspended();

            return Task.CompletedTask;
        }

        public override Task BeforeDeath(Creature creature)
        {
            if (creature == Owner)
                DiscardSuspended();

            return Task.CompletedTask;
        }

        public override async Task AfterDeath(
            PlayerChoiceContext choiceContext,
            Creature creature,
            CardModel? source,
            bool wasRemovalPrevented,
            float deathAnimLength)
        {
            if (creature != Owner)
                return;

            DiscardSuspended();

            if (!creature.Powers.Contains(this))
                return;

            var staysInCombat = wasRemovalPrevented
                || (creature.CombatState != null
                    && !Hook.ShouldCreatureBeRemovedFromCombatAfterDeath(creature.CombatState, creature));

            if (staysInCombat)
                await PowerCmd.Remove(this);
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

            if (Owner is not { IsAlive: true } owner
                || !ReferenceEquals(owner.CombatState, combatState)
                || HasRevivePhaseTransitioned(owner))
            {
                DiscardSuspended();
                if (Owner != null && Owner.Powers.Contains(this))
                    await PowerCmd.Remove(this);
                return;
            }

            if (Amount > 1)
            {
                Flash();
                await PowerCmd.Decrement(this);
                return;
            }

            var entries = _suspended.ToList();
            _suspended.Clear();

            if (owner.Monster is CeremonialBeast { IsInSecondPhase: true }
                && !_capturedCeremonialBeastSecondPhase)
                entries.RemoveAll(entry => entry.PowerId == ModelDb.Power<StrengthPower>().Id);

            Flash();
            await PowerCmd.Remove(this);

            if (CombatManager.Instance.ShouldSkipCombatEffect || !owner.IsAlive || HasRevivePhaseTransitioned(owner))
                return;

            var choiceContext = new ThrowingPlayerChoiceContext();

            foreach (var entry in entries)
            {
                try
                {
                    var canonical = ModelDb.GetById<PowerModel>(entry.PowerId);

                    if (canonical is WitheringPresencePower)
                    {
                        var existingWither = owner.Powers
                            .OfType<WitheringPresencePower>()
                            .FirstOrDefault(power => power.Target == entry.Target);

                        if (existingWither != null)
                        {
                            if (entry.CardsLeft.HasValue)
                                existingWither.DynamicVars["CardsLeft"].BaseValue = entry.CardsLeft.Value;
                            continue;
                        }

                        var restoredWither = (WitheringPresencePower)canonical.ToMutable();
                        restoredWither.Target = entry.Target;
                        if (entry.CardsLeft.HasValue)
                            restoredWither.DynamicVars["CardsLeft"].BaseValue = entry.CardsLeft.Value;

                        await PowerCmd.Apply(choiceContext, restoredWither, owner, entry.Amount, entry.Applier, null);
                        continue;
                    }

                    var existing = owner.GetPower(entry.PowerId);
                    if (existing != null)
                    {
                        if (existing.StackType == PowerStackType.Counter)
                            await PowerCmd.ModifyAmount(choiceContext, existing, entry.Amount, entry.Applier, null);

                        continue;
                    }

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

        private void CapturePhaseSnapshot(Creature owner)
        {
            _capturedTestSubjectRespawns = owner.Monster is TestSubject testSubject ? testSubject._respawns : -1;
            _capturedCeremonialBeastSecondPhase = owner.Monster is CeremonialBeast { IsInSecondPhase: true };
        }

        private bool HasRevivePhaseTransitioned(Creature owner)
        {
            if (_discardedOnTransition)
                return true;

            if (owner.Monster is TestSubject testSubject
                && _capturedTestSubjectRespawns >= 0
                && testSubject._respawns != _capturedTestSubjectRespawns)
                return true;

            return false;
        }

        private void DiscardSuspended()
        {
            _discardedOnTransition = true;
            if (_suspended.Count == 0)
                return;

            _suspended.Clear();
            InvokeDisplayAmountChanged();
        }

        internal readonly record struct SuspendedBuff(
            ModelId PowerId,
            int Amount,
            Creature? Applier,
            Creature? Target = null,
            decimal? CardsLeft = null)
        {
            public static SuspendedBuff Capture(PowerModel power)
            {
                decimal? cardsLeft = power is WitheringPresencePower
                    ? power.DynamicVars["CardsLeft"].BaseValue
                    : null;

                return new(power.Id, power.Amount, power.Applier, power.Target, cardsLeft);
            }
        }
    }
}
