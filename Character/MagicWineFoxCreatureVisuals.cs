using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace STS2_WineFox.Character
{
    public partial class MagicWineFoxCreatureVisuals : NCreatureVisuals
    {
        private NCreature? _creatureNode;
        private Creature? _creature;
        private bool _lastLowHealth;

        public override void _EnterTree()
        {
            base._EnterTree();
            TryBindCreature();
        }

        public override void _Ready()
        {
            base._Ready();
            TryBindCreature();
        }

        public override void _ExitTree()
        {
            UnbindCreature();
            base._ExitTree();
        }

        private void TryBindCreature()
        {
            if (_creature != null)
                return;

            if (GetParent() is not NCreature creatureNode || creatureNode.Entity == null)
                return;

            _creatureNode = creatureNode;
            _creature = creatureNode.Entity;
            _lastLowHealth = _creature.GetHpPercentRemaining() <= 0.25;
            _creature.CurrentHpChanged += OnHpChanged;
            _creature.MaxHpChanged += OnHpChanged;
        }

        private void UnbindCreature()
        {
            if (_creature != null)
            {
                _creature.CurrentHpChanged -= OnHpChanged;
                _creature.MaxHpChanged -= OnHpChanged;
                _creature = null;
            }

            _creatureNode = null;
        }

        private void OnHpChanged(int _, int __)
        {
            if (_creature == null || _creatureNode == null || !IsInstanceValid(_creatureNode) || !_creature.IsAlive)
                return;

            var isLowHealth = _creature.GetHpPercentRemaining() <= 0.25;
            if (isLowHealth == _lastLowHealth)
                return;

            _lastLowHealth = isLowHealth;

            if (!HasSpineAnimation)
                return;

            var currentAnim = SpineAnimation.GetCurrentAnimationName();
            if (currentAnim is "idle" or "idle_loop" or "low_health_loop")
                _creatureNode.SetAnimationTrigger("Idle");
        }
    }
}
