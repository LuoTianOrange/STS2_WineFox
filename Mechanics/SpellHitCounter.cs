using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     统计一次法术释放期间打到每个敌人的伤害次数，供按次数结算的修正使用。
    /// </summary>
    internal static class SpellHitCounter
    {
        private static Dictionary<Creature, int>? _hits;
        private static CardModel? _castCard;
        private static CardModel? _playedCard;
        private static Creature? _dealer;

        public static bool IsRunning => _hits != null;

        public static void Begin(CardModel? castCard, CardModel? playedCard, Creature? dealer)
        {
            _castCard = castCard;
            _playedCard = playedCard;
            _dealer = dealer;
            _hits = new Dictionary<Creature, int>();
        }

        public static void Record(Creature? target, CardModel? cardSource, Creature? dealer)
        {
            if (_hits == null || target == null)
                return;

            if (!ReferenceEquals(dealer, _dealer))
                return;

            if (!ReferenceEquals(cardSource, _castCard) && !ReferenceEquals(cardSource, _playedCard))
                return;

            _hits[target] = _hits.GetValueOrDefault(target) + 1;
        }

        public static Dictionary<Creature, int> End()
        {
            var hits = _hits ?? [];
            _hits = null;
            _castCard = null;
            _playedCard = null;
            _dealer = null;
            return hits;
        }
    }
}
