using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     残影：下一个法术释放后，把它的一张带消耗的复制牌置入抽牌堆顶。
    /// </summary>
    public class AfterimageCastListener : IMagicWineFoxSpellCastListener
    {
        public int Order => SpellCastOrder.Cleanup;

        public async Task OnSpellCastAsync(SpellCastStage stage, MagicWineFoxSpellCastFrame frame)
        {
            if (stage != SpellCastStage.AfterRelease)
                return;

            var count = frame.State.CopyAfterCastCount;

            if (count <= 0)
                return;

            if (frame.Context.Owner is not { } copyOwner)
                return;

            for (var index = 0; index < count; index++)
            {
                var copy = frame.Snapshot.Card.CreateClone();
                copy.AddKeyword(CardKeyword.Exhaust);

                if (frame.State.CopyCostReduction > 0)
                    copy.EnergyCost.AddThisCombat(-frame.State.CopyCostReduction);

                var instance = await CardPileCmd.AddGeneratedCardToCombat(
                    copy, PileType.Draw, copyOwner, CardPilePosition.Top);
                CardCmd.PreviewCardPileAdd(instance);
            }
        }
    }
}
