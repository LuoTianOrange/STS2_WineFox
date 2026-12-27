using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Nodes;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class EternalMelodyPower : WineFoxPower, IMagicWineFoxSpellReleaseObserver
    {
        public override PowerType Type => PowerType.Buff;
        public override PowerStackType StackType => PowerStackType.Counter;
        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.EternalMelodyPowerIcon);

        public async Task AfterSpellCastAsync(MagicWineFoxSpellCastFrame frame)
        {
            var loss = Amount > 0m ? Amount : 4m;
            if (loss <= 0m)
                return;

            var targets = frame.AttackedEnemies
                .Where(enemy => enemy.IsAlive)
                .Distinct()
                .ToList();
            if (targets.Count == 0)
                return;

            Flash();
            NEternalMelodyVfx.PlayCosmicDrainBurst(Owner, targets);

            foreach (var enemy in targets)
            {
                if (!enemy.IsAlive)
                    continue;

                await CreatureCmd.SetMaxAndCurrentHp(enemy, enemy.CurrentHp);
                await CreatureCmd.SetCurrentHp(enemy, Math.Max(0m, enemy.CurrentHp - loss));

                if (!enemy.IsAlive)
                    continue;

                if (enemy.CurrentHp <= 0m)
                {
                    await CreatureCmd.Damage(
                        new ThrowingPlayerChoiceContext(),
                        enemy,
                        enemy.MaxHp,
                        ValueProp.Unblockable | ValueProp.Unpowered,
                        null,
                        null);

                    continue;
                }

                await CreatureCmd.SetMaxAndCurrentHp(enemy, enemy.CurrentHp);
            }
        }
    }
}
