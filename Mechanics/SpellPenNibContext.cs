using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace STS2_WineFox.Mechanics
{
    internal enum SpellPenNibOverride
    {
        None,
        ForceAllow,
        ForceSuppress,
    }

    internal static class SpellPenNibContext
    {
        internal readonly record struct ScopeState(
            Creature? Owner,
            CardModel? Card,
            SpellPenNibOverride Mode);

        private static ScopeState _current;
        private static readonly Dictionary<Player, CardPlay> ArmedPlays = [];

        public readonly struct Scope : IDisposable
        {
            private readonly ScopeState _previous;
            private readonly bool _active;

            internal Scope(ScopeState previous)
            {
                _previous = previous;
                _active = true;
            }

            public void Dispose()
            {
                if (_active)
                    _current = _previous;
            }
        }

        public static Scope Push(Creature owner, CardModel card, SpellPenNibOverride mode)
        {
            if (mode == SpellPenNibOverride.None)
                return default;

            var previous = _current;
            _current = new(owner, card, mode);
            return new(previous);
        }

        public static SpellPenNibOverride ResolveOverride(Creature powerOwner, CardModel cardSource)
        {
            if (_current.Mode == SpellPenNibOverride.None)
                return SpellPenNibOverride.None;

            if (!ReferenceEquals(_current.Owner, powerOwner) || !ReferenceEquals(_current.Card, cardSource))
                return SpellPenNibOverride.None;

            return _current.Mode;
        }

        public static void MarkArmedPlay(Player? owner, CardPlay? play)
        {
            if (owner == null || play == null)
                return;

            ArmedPlays[owner] = play;
        }

        public static bool TryConsumeArmedPlay(Player? owner, CardPlay? play)
        {
            if (owner == null || play == null)
                return false;

            if (!ArmedPlays.TryGetValue(owner, out var armed) || !ReferenceEquals(armed, play))
                return false;

            ArmedPlays.Remove(owner);
            return true;
        }

        public static void ClearArmedPlay(Player? owner, CardPlay? play)
        {
            if (owner == null || play == null)
                return;

            if (ArmedPlays.TryGetValue(owner, out var armed) && ReferenceEquals(armed, play))
                ArmedPlays.Remove(owner);
        }
    }
}
