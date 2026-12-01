using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Commands;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     伤害转化类修正（魔力夺取、燃烧轨迹、毒液轨迹）：按本次施放真正造成的伤害，
    ///     折算成格挡或负面效果层数。
    /// </summary>
    public class DamageTrailCastListener : IMagicWineFoxSpellCastListener
    {
        public int Order => SpellCastOrder.DamageTrail;

        public async Task OnSpellCastAsync(SpellCastStage stage, MagicWineFoxSpellCastFrame frame)
        {
            var state = frame.State;
            var hasRatio = state.DamageToBlockRatio > 0m ||
                           state.DamageToBurnRatio > 0m ||
                           state.DamageToPoisonRatio > 0m;

            if (!hasRatio)
                return;

            if (stage == SpellCastStage.BeforeCast)
            {
                if (frame.Context.Owner?.Creature?.CombatState is { } combatState)
                    frame.HpBefore = combatState.HittableEnemies.ToDictionary(enemy => enemy, enemy => enemy.CurrentHp);

                return;
            }

            if (stage != SpellCastStage.AfterCast || frame.HpBefore == null)
                return;

            if (frame.Context.Owner?.Creature is not { } creature)
                return;

            var dealt = frame.HpBefore.Sum(pair => Math.Max(0, pair.Value - pair.Key.CurrentHp));
            var gained = Math.Floor(dealt * state.DamageToBlockRatio);

            if (gained > 0m)
                await CreatureCmd.GainBlock(creature, gained, ValueProp.Unpowered, null);

            await MagicWineFoxSpellCmd.ApplyDamageTrailDebuffs(
                frame.Context.ChoiceContext,
                creature,
                frame.HpBefore,
                state,
                frame.Snapshot.Card);
        }
    }
}
