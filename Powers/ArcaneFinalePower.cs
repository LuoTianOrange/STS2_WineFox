using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class ArcaneFinalePower : WineFoxPower, ISpellSlotOffsetProvider
    {
        public const int CastBonusPerStack = 1;

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("CastCount", CastBonusPerStack),
        ];

        public override PowerType Type => PowerType.Buff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.ArcaneFinalePowerIcon);

        [SavedProperty]
        public int AccumulatedSlotLoss { get; private set; }

        public int CastCountBonus => Math.Max(0, Amount) * CastBonusPerStack;

        public int SlotCapacityOffset => -AccumulatedSlotLoss;

        private void SyncDisplay()
        {
            DynamicVars["CastCount"].BaseValue = CastCountBonus;
        }

        public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
        {
            SyncDisplay();

            if (Owner?.Player is not { } player)
                return;

            var slots = await MagicWineFoxSpellCmd.EnsurePower(player);
            slots?.RefreshCastCount();
        }

        public override Task AfterPowerAmountChanged(
            PlayerChoiceContext choiceContext,
            PowerModel power,
            decimal amount,
            Creature? applier,
            CardModel? cardSource)
        {
            if (power != this)
                return Task.CompletedTask;

            SyncDisplay();
            if (Owner?.Player is { } player)
                MagicWineFoxSpellCmd.GetPower(player)?.RefreshCastCount();
            return Task.CompletedTask;
        }

        public override Task AfterRemoved(Creature oldOwner)
        {
            AccumulatedSlotLoss = 0;
            if (oldOwner.Player is { } player && MagicWineFoxSpellCmd.GetPower(player) is { } slots)
            {
                slots.RefreshSlotCapacity();
                slots.RefreshCastCount();
            }

            return base.AfterRemoved(oldOwner);
        }

        protected override Task OnAfterPlayerTurnStart(
            PlayerChoiceContext choiceContext,
            Player player)
        {
            if (player.Creature != Owner || CombatManager.Instance.ShouldSkipCombatEffect)
                return Task.CompletedTask;

            var slots = MagicWineFoxSpellCmd.GetPower(player);
            if (slots == null)
                return Task.CompletedTask;

            var availableToLose = Math.Max(0, slots.SlotCapacity - 1);
            var loss = Math.Min(Amount, availableToLose);
            if (loss > 0)
            {
                AccumulatedSlotLoss += loss;
                Flash();
                slots.RefreshSlotCapacity();
            }

            return Task.CompletedTask;
        }
    }
}
