using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Powers;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     攻防一体：下一个法术为攻击牌时给格挡，为技能牌时给等量临时荆棘。
    /// </summary>
    public class CombinedArmsCastListener : IMagicWineFoxSpellCastListener
    {
        public int Order => SpellCastOrder.Guard;

        public async Task OnSpellCastAsync(SpellCastStage stage, MagicWineFoxSpellCastFrame frame)
        {
            if (stage != SpellCastStage.BeforeCast)
                return;

            var guard = frame.State.TakeShareGuard();

            if (guard <= 0m)
                return;

            if (frame.Context.Owner?.Creature is not { } creature)
                return;

            if (frame.Snapshot.Card.Type == CardType.Attack)
            {
                await CreatureCmd.GainBlock(creature, guard, ValueProp.Move, frame.Snapshot.SourcePlay);
                return;
            }

            await PowerCmd.Apply<CombinedArmsThornsPower>(
                frame.Context.ChoiceContext, creature, guard, creature, frame.Snapshot.Card);
        }
    }
}
