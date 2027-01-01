using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace STS2_WineFox.Mechanics
{
    internal enum SpellLethalityOverride
    {
        None,
        ForceAllow,
        ForceSuppress,
    }

    internal static class SpellLethalityContext
    {
        internal readonly record struct ScopeState(
            Creature? Owner,
            CardModel? Card,
            SpellLethalityOverride Mode);

        private static ScopeState _current;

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

        public static Scope Push(Creature owner, CardModel card, SpellLethalityOverride mode)
        {
            if (mode == SpellLethalityOverride.None)
                return default;

            var previous = _current;
            _current = new(owner, card, mode);
            return new(previous);
        }

        public static SpellLethalityOverride ResolveOverride(Creature powerOwner, CardModel cardSource)
        {
            if (_current.Mode == SpellLethalityOverride.None)
                return SpellLethalityOverride.None;

            if (!ReferenceEquals(_current.Owner, powerOwner) || !ReferenceEquals(_current.Card, cardSource))
                return SpellLethalityOverride.None;

            return _current.Mode;
        }

        public static CardPlay? GetFirstAttackPlayThisTurn(
            ICombatState? combatState,
            Player? player,
            out int attackPlayCount)
        {
            attackPlayCount = 0;
            if (combatState == null || player == null)
                return null;

            CardPlay? first = null;
            foreach (var entry in CombatManager.Instance.History.CardPlaysStarted)
            {
                if (!entry.HappenedThisTurn(combatState))
                    continue;

                if (entry.CardPlay.Player != player || entry.CardPlay.Card.Type != CardType.Attack)
                    continue;

                first ??= entry.CardPlay;
                attackPlayCount++;
            }

            return first;
        }
    }
}
