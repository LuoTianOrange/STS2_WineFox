using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
            var loss = (decimal)Amount;
            if (loss <= 0m)
                return;

            var hitEntries = ResolveHitEntries(frame);
            if (hitEntries.Count == 0)
                return;

            Flash();
            NEternalMelodyVfx.PlayCosmicDrainBurst(Owner, hitEntries.Select(entry => entry.Enemy).ToList());

            foreach (var (enemy, hits) in hitEntries)
            {
                if (!enemy.IsAlive || hits <= 0)
                    continue;

                var totalLoss = loss * hits;

                await CreatureCmd.SetMaxAndCurrentHp(enemy, enemy.CurrentHp);
                await CreatureCmd.SetCurrentHp(enemy, Math.Max(0m, enemy.CurrentHp - totalLoss));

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

        private static List<(Creature Enemy, int Hits)> ResolveHitEntries(MagicWineFoxSpellCastFrame frame)
        {
            if (frame.HitCounts.Count > 0)
            {
                return frame.HitCounts
                    .Where(kv => kv.Key.IsAlive && kv.Key.IsEnemy && kv.Value > 0)
                    .Select(kv => (kv.Key, kv.Value))
                    .ToList();
            }

            return frame.AttackedEnemies
                .Where(enemy => enemy.IsAlive)
                .Distinct()
                .Select(enemy => (enemy, 1))
                .ToList();
        }
    }
}
