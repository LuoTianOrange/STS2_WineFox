using MegaCrit.Sts2.Core.Commands;
using STS2_WineFox.Powers;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     引力场附身：本张法术每次打中敌人，都让该敌人失去一档临时力量。
    /// </summary>
    public class GravitationalStrengthDownCastListener : IMagicWineFoxSpellCastListener
    {
        public int Order => SpellCastOrder.StrengthDown;

        public async Task OnSpellCastAsync(SpellCastStage stage, MagicWineFoxSpellCastFrame frame)
        {
            if (stage != SpellCastStage.AfterCast)
                return;

            var amount = frame.State.StrengthDownOnHit;

            if (amount <= 0m)
                return;

            if (frame.Context.Owner?.Creature is not { } creature)
                return;

            foreach (var (target, hitCount) in frame.HitCounts)
            {
                if (!target.IsAlive)
                    continue;

                await PowerCmd.Apply<GravitationalStrengthDownPower>(
                    frame.Context.ChoiceContext, target, amount * hitCount, creature, frame.Snapshot.Card);
            }
        }
    }
}
