using MegaCrit.Sts2.Core.Entities.Powers;
using STS2_WineFox.Commands;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     催化剂：本张法术新施加的负面效果额外增加层数。
    /// </summary>
    public class DebuffAmplifyCastListener : IMagicWineFoxSpellCastListener
    {
        public int Order => SpellCastOrder.DebuffAmplify;

        public async Task OnSpellCastAsync(SpellCastStage stage, MagicWineFoxSpellCastFrame frame)
        {
            var bonus = frame.State.DebuffBonus;

            if (bonus <= 0m)
                return;

            if (stage == SpellCastStage.BeforeCast)
            {
                if (frame.Context.Owner?.Creature?.CombatState is { } combatState)
                    frame.DebuffsBefore = MagicWineFoxSpellCmd.SnapshotDebuffs(combatState);

                return;
            }

            if (stage != SpellCastStage.AfterCast)
                return;

            if (frame.DebuffsBefore == null)
                return;

            if (frame.Context.Owner?.Creature is not { } creature)
                return;

            await MagicWineFoxSpellCmd.AmplifyNewDebuffs(
                frame.Context.ChoiceContext,
                creature,
                frame.DebuffsBefore,
                bonus,
                frame.Snapshot.Card);
        }
    }
}
