using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2_WineFox.Commands;
using STS2_WineFox.Powers;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     火焰修正：本张法术结算后，按法杖内法术数量给予烧伤。
    /// </summary>
    public sealed class FlameCorrectionCastListener(decimal bonus) : IMagicWineFoxSpellCastListener
    {
        public int Order => SpellCastOrder.StrengthDown;

        public bool AllowMultiple => true;

        public async Task OnSpellCastAsync(SpellCastStage stage, MagicWineFoxSpellCastFrame frame)
        {
            if (stage != SpellCastStage.AfterCast)
                return;

            if (frame.Context.Owner?.Creature is not { } owner)
                return;

            var amount = frame.State.WandSpellCount + bonus;

            if (amount <= 0m)
                return;

            var targets = ResolveTargets(frame);

            foreach (var target in targets)
            {
                await PowerCmd.Apply<BurningPower>(
                    frame.Context.ChoiceContext,
                    target,
                    amount,
                    owner,
                    frame.Snapshot.Card);
            }
        }

        private static List<Creature> ResolveTargets(MagicWineFoxSpellCastFrame frame)
        {
            if (frame.AttackedEnemies is { Count: > 0 })
                return frame.AttackedEnemies.Where(enemy => enemy.IsAlive).ToList();

            if (frame.HitCounts is { Count: > 0 })
                return frame.HitCounts.Keys.Where(enemy => enemy.IsAlive && enemy.IsEnemy).ToList();

            if (frame.Context.TargetsAllEnemies)
                return frame.Context.Owner?.Creature?.CombatState?.HittableEnemies
                    .Where(enemy => enemy.IsAlive)
                    .ToList() ?? [];

            if (frame.Context.Target is { IsAlive: true } target)
                return [target];

            return [];
        }
    }
}
