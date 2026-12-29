using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2_WineFox.Mechanics
{
    internal sealed class SpellAttackContext : IAsyncDisposable
    {
        private readonly ICombatState _combatState;
        private readonly PlayerChoiceContext _choiceContext;
        private readonly AttackCommand _attackCommand;
        private readonly Creature _attacker;
        private readonly bool _wasAttacking;
        private bool _disposed;

        private SpellAttackContext(
            ICombatState combatState,
            PlayerChoiceContext choiceContext,
            CardModel sourceCard,
            CardPlay? cardPlay)
        {
            _combatState = combatState;
            _choiceContext = choiceContext;
            _attackCommand = new AttackCommand(0m)
                .FromCard(sourceCard, cardPlay)
                .TargetingAllOpponents(combatState);
            _attacker = _attackCommand.Attacker!;
            _wasAttacking = _attacker.IsAttacking;
        }

        public AttackCommand Command => _attackCommand;

        public static async Task<SpellAttackContext> CreateAsync(
            ICombatState combatState,
            PlayerChoiceContext choiceContext,
            CardModel sourceCard,
            CardPlay? cardPlay)
        {
            var context = new SpellAttackContext(combatState, choiceContext, sourceCard, cardPlay);
            context._attacker.IsAttacking = true;
            await Hook.BeforeAttack(combatState, context._attackCommand);
            return context;
        }

        public async Task<IReadOnlyList<DamageResult>> DealDamageAsync(
            IEnumerable<Creature> targets,
            decimal amount,
            ValueProp props = ValueProp.Move,
            string? hitVfx = null)
        {
            if (_attacker.IsDead || (CombatManager.Instance.IsOverOrEnding && _combatState.IsLiveCombat()))
                return [];

            var targetData = targets
                .Where(target => target.IsAlive)
                .Select(target => new DamageTargetData(target) { hitVfx = hitVfx })
                .ToList();

            if (targetData.Count == 0)
                return [];

            var results = (await CreatureCmd.Damage(
                _choiceContext,
                targetData,
                amount,
                props,
                _attacker,
                _attackCommand.ModelSource as CardModel,
                _attackCommand.CardPlay)).ToList();

            _attackCommand.IncrementHitsInternal();
            _attackCommand.AddResultsInternal(results);
            return results;
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            _disposed = true;
            try
            {
                CombatManager.Instance.History.CreatureAttacked(
                    _combatState,
                    _attacker,
                    _attackCommand.Results.SelectMany(result => result).ToList());
                await Hook.AfterAttack(_combatState, _choiceContext, _attackCommand);
            }
            finally
            {
                _attacker.IsAttacking = _wasAttacking;
            }
        }
    }
}
