using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Nodes;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class PainSealingPower : WineFoxPower, IMagicWineFoxSpellReleaseObserver
    {
        public const int BaseDeferPercent = 50;
        public const int UpgradedDeferPercent = 65;
        public const int ClearPerSpell = 2;

        private int _deferPercent = BaseDeferPercent;
        private int _dueThisTurnEnd;
        private int _dueNextTurnEnd;
        private int _pendingDeferredAmount;
        private bool _isSettlingDeferredDamage;

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("DeferPercent", BaseDeferPercent),
            new("ClearAmount", ClearPerSpell),
            new("DeferredDamage", 0m),
        ];

        public override PowerType Type => PowerType.Buff;
        public override PowerStackType StackType => PowerStackType.Counter;
        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.PainSealingPowerIcon);
        public override int DisplayAmount => TotalDeferredDamage;

        public int DeferPercent => _deferPercent;
        public int TotalDeferredDamage => _dueThisTurnEnd + _dueNextTurnEnd;

        protected override void DeepCloneFields()
        {
            base.DeepCloneFields();
        }

        public void ApplyDeferPercent(int percent)
        {
            var clamped = Math.Clamp(percent, BaseDeferPercent, 100);
            if (clamped > _deferPercent)
                _deferPercent = clamped;

            SyncDisplay();
        }

        private void SyncDisplay()
        {
            DynamicVars["DeferPercent"].BaseValue = _deferPercent;
            DynamicVars["ClearAmount"].BaseValue = ClearPerSpell;
            DynamicVars["DeferredDamage"].BaseValue = TotalDeferredDamage;
            InvokeDisplayAmountChanged();
        }

        public override Task AfterApplied(Creature? applier, CardModel? cardSource)
        {
            SyncDisplay();
            return base.AfterApplied(applier, cardSource);
        }

        public override Task AfterPowerAmountChanged(
            PlayerChoiceContext choiceContext,
            PowerModel power,
            decimal amount,
            Creature? applier,
            CardModel? cardSource)
        {
            if (power == this)
                SyncDisplay();

            return Task.CompletedTask;
        }

        public override Task AfterRemoved(Creature oldOwner)
        {
            _dueThisTurnEnd = 0;
            _dueNextTurnEnd = 0;
            _pendingDeferredAmount = 0;
            _isSettlingDeferredDamage = false;
            return base.AfterRemoved(oldOwner);
        }

        public override decimal ModifyHpLostAfterOstyLate(
            Creature target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            DamagePreviewTiming timing)
        {
            if (target != Owner || _isSettlingDeferredDamage)
                return amount;

            if (timing == DamagePreviewTiming.None)
                _pendingDeferredAmount = 0;

            if (amount <= 0m)
                return amount;

            if (cardSource is BrightestFlame)
                return amount;

            if (Owner.HasPower<BufferPower>())
                return amount;

            var deferred = Math.Floor(amount * _deferPercent / 100m);
            if (deferred <= 0m)
                return amount;

            if (timing == DamagePreviewTiming.None)
                _pendingDeferredAmount = (int)deferred;

            return amount - deferred;
        }

        public override Task AfterModifyingHpLostAfterOsty()
        {
            if (_pendingDeferredAmount <= 0)
                return Task.CompletedTask;

            var added = _pendingDeferredAmount;
            _pendingDeferredAmount = 0;

            if (CombatState.CurrentSide == Owner.Side)
                _dueNextTurnEnd += added;
            else
                _dueThisTurnEnd += added;

            SyncDisplay();
            Flash();
            NPainSealingVfx.PulseDeferFor(Owner);
            RarePowerSpellVfx.PlayPainSealingDeferPulse(Owner);
            return Task.CompletedTask;
        }

        public Task AfterSpellCastAsync(MagicWineFoxSpellCastFrame frame)
        {
            if (TotalDeferredDamage <= 0 || !Owner.IsAlive)
                return Task.CompletedTask;

            var remainingToClear = ClearPerSpell;

            if (_dueThisTurnEnd > 0)
            {
                var cleared = Math.Min(_dueThisTurnEnd, remainingToClear);
                _dueThisTurnEnd -= cleared;
                remainingToClear -= cleared;
            }

            if (remainingToClear > 0 && _dueNextTurnEnd > 0)
            {
                var cleared = Math.Min(_dueNextTurnEnd, remainingToClear);
                _dueNextTurnEnd -= cleared;
            }

            SyncDisplay();
            Flash();
            NPainSealingVfx.PulseClearFor(Owner);
            RarePowerSpellVfx.PlayPainSealingClearPulse(Owner);
            return Task.CompletedTask;
        }

        public override async Task AfterSideTurnEnd(
            PlayerChoiceContext choiceContext,
            CombatSide side,
            IEnumerable<Creature> participants)
        {
            if (side != Owner.Side || !Owner.IsAlive)
                return;

            var dueNow = _dueThisTurnEnd;
            _dueThisTurnEnd = _dueNextTurnEnd;
            _dueNextTurnEnd = 0;
            SyncDisplay();

            if (dueNow <= 0)
                return;

            Flash();
            NPainSealingVfx.PulseSettleFor(Owner);
            RarePowerSpellVfx.PlayPainSealingSettleBurst(Owner);
            _isSettlingDeferredDamage = true;
            try
            {
                await CreatureCmd.Damage(
                    choiceContext,
                    [Owner],
                    dueNow,
                    ValueProp.Unpowered,
                    null,
                    null,
                    null,
                    ModifyDamageHookType.None);
            }
            finally
            {
                _isSettlingDeferredDamage = false;
            }
        }
    }
}
