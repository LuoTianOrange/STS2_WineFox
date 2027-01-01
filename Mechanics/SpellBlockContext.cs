using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace STS2_WineFox.Mechanics
{
    internal enum SpellBlockOverride
    {
        None,
        ForceAllow,
        ForceSuppress,
    }

    internal sealed class SpellBlockScopeState
    {
        public required Creature Owner { get; init; }
        public required CardModel Card { get; init; }
        public bool IsPreview { get; init; }
        public SpellBlockOverride StretchMode { get; init; }
        public SpellBlockOverride VambraceMode { get; init; }
        public StretchPower? AppliedStretchPower { get; set; }
        public int AppliedStretchAmount { get; set; }
        public Vambrace? TriggeredVambrace { get; set; }
    }

    internal static class SpellBlockContext
    {
        private static SpellBlockScopeState? _current;

        public readonly struct Scope : IDisposable
        {
            private readonly SpellBlockScopeState? _previous;
            private readonly bool _active;

            public SpellBlockScopeState? State { get; }

            internal Scope(SpellBlockScopeState? previous, SpellBlockScopeState state)
            {
                _previous = previous;
                State = state;
                _active = true;
            }

            public void Dispose()
            {
                if (_active)
                    _current = _previous;
            }
        }

        public static Scope Push(
            Creature owner,
            CardModel card,
            bool isPreview,
            SpellBlockOverride stretchMode,
            SpellBlockOverride vambraceMode)
        {
            if (stretchMode == SpellBlockOverride.None && vambraceMode == SpellBlockOverride.None)
                return default;

            var previous = _current;
            var state = new SpellBlockScopeState
            {
                Owner = owner,
                Card = card,
                IsPreview = isPreview,
                StretchMode = stretchMode,
                VambraceMode = vambraceMode,
            };
            _current = state;
            return new(previous, state);
        }

        public static SpellBlockScopeState? CurrentFor(Creature? owner)
        {
            if (_current == null || owner == null)
                return null;

            return ReferenceEquals(_current.Owner, owner) ? _current : null;
        }
    }
}
