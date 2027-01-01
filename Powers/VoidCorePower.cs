using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Commands;
using STS2_WineFox.Nodes;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class VoidCorePower : WineFoxPower
    {
        public const int BlockPerStack = 4;
        public const int DamagePerStack = 2;

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("BlockGain", BlockPerStack),
            new("DamageGain", DamagePerStack),
        ];

        public override PowerType Type => PowerType.Buff;
        public override PowerStackType StackType => PowerStackType.Counter;
        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.VoidCorePowerIcon);

        private void SyncDisplay()
        {
            var stacks = Math.Max(1, Amount);
            DynamicVars["BlockGain"].BaseValue = stacks * BlockPerStack;
            DynamicVars["DamageGain"].BaseValue = stacks * DamagePerStack;
        }

        public override Task AfterApplied(MegaCrit.Sts2.Core.Entities.Creatures.Creature? applier, CardModel? cardSource)
        {
            SyncDisplay();
            return base.AfterApplied(applier, cardSource);
        }

        public override Task AfterPowerAmountChanged(
            PlayerChoiceContext choiceContext,
            PowerModel power,
            decimal amount,
            MegaCrit.Sts2.Core.Entities.Creatures.Creature? applier,
            CardModel? cardSource)
        {
            if (power == this)
                SyncDisplay();

            return Task.CompletedTask;
        }

        public override async Task AfterCardExhausted(
            PlayerChoiceContext choiceContext,
            CardModel card,
            bool causedByEthereal)
        {
            if (Owner?.Player is not { } player || card.Owner != player)
                return;

            if (!Owner.IsAlive || CombatManager.Instance.ShouldSkipCombatEffect)
                return;

            var stacks = Math.Max(1, Amount);
            Flash();
            NVoidCoreVfx.PulseFor(Owner);
            RarePowerSpellVfx.PlayVoidCoreExhaustPulse(Owner);

            await CreatureCmd.GainBlock(Owner, stacks * BlockPerStack, ValueProp.Unpowered, null, fast: true);
            MagicWineFoxSpellCmd.GetPower(player)?.BoostLoadedSpellDamage(stacks * DamagePerStack);
        }
    }
}
