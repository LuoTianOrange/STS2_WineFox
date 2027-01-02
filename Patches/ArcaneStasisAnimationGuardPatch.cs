using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2_WineFox.Powers;
using STS2RitsuLib.Patching.Models;

namespace STS2_WineFox.Patches
{
    internal sealed class ArcaneStasisAnimationGuardPatch : IPatchMethod
    {
        private static readonly FieldInfo? SpineAnimatorField =
            typeof(NCreature).GetField("_spineAnimator", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo? AnyStateField =
            typeof(CreatureAnimator).GetField("_anyState", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo? CurrentStateField =
            typeof(CreatureAnimator).GetField("_currentState", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo? TriggerBranchedStatesField =
            typeof(AnimState).GetField("_triggerBranchedStates", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo? NextStatesField =
            typeof(AnimState).GetField("_nextStates", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly ConditionalWeakTable<AnimState, HashSet<string>> HealedTriggers = new();
        private static readonly ConditionalWeakTable<AnimState, object> HealedNextStates = new();
        private static readonly ConcurrentDictionary<string, byte> LoggedGuards = new();

        [ThreadStatic]
        private static bool _isRecovering;

        public static string PatchId => "winefox_arcane_stasis_animation_guard";

        public static string Description =>
            "Safely recover animation trigger conditions that dereference powers temporarily removed by ArcaneStasis";

        public static bool IsCritical => false;

        public static ModPatchTarget[] GetTargets() =>
        [
            new(typeof(NCreature), nameof(NCreature.SetAnimationTrigger), [typeof(string)], true),
        ];

        public static Exception? Finalizer(Exception? __exception, NCreature __instance, string trigger)
        {
            if (__exception is not NullReferenceException)
                return __exception;

            if (_isRecovering)
                return null;

            var creature = __instance.Entity;
            if (creature == null || !creature.HasPower<ArcaneStasisPower>())
                return __exception;

            if (!IsAnimatorException(__exception))
                return __exception;

            var key = $"{creature.Monster?.Id.Entry ?? creature.Name}:{trigger}";
            if (LoggedGuards.TryAdd(key, 0))
            {
                Main.Logger.Warn(
                    $"[ArcaneStasis] Guarded NullReferenceException in animation trigger '{trigger}' for '{creature.Monster?.Id.Entry ?? creature.Name}' while buffs were suspended.");
            }

            if (SpineAnimatorField?.GetValue(__instance) is not CreatureAnimator animator)
                return null;

            var healed = HealAnimator(animator, trigger, creature);
            if (!healed)
                return null;

            _isRecovering = true;
            try
            {
                animator.SetTrigger(trigger);
            }
            catch (NullReferenceException)
            {
            }
            finally
            {
                _isRecovering = false;
            }

            return null;
        }

        private static bool IsAnimatorException(Exception exception)
        {
            var stack = exception.StackTrace;
            if (string.IsNullOrEmpty(stack))
                return false;

            return stack.Contains("MegaCrit.Sts2.Core.Animation.AnimState.", StringComparison.Ordinal)
                || stack.Contains("MegaCrit.Sts2.Core.Animation.CreatureAnimator.", StringComparison.Ordinal);
        }

        private static bool HealAnimator(CreatureAnimator animator, string trigger, Creature creature)
        {
            var healed = false;

            if (AnyStateField?.GetValue(animator) is AnimState anyState)
            {
                healed |= HealTriggerBranches(anyState, trigger, creature);
                healed |= HealNextStateBranches(anyState, creature);
            }

            if (CurrentStateField?.GetValue(animator) is AnimState currentState)
            {
                healed |= HealTriggerBranches(currentState, trigger, creature);
                healed |= HealNextStateBranches(currentState, creature);
            }

            return healed;
        }

        private static bool HealTriggerBranches(AnimState animState, string trigger, Creature creature)
        {
            if (TriggerBranchedStatesField?.GetValue(animState) is not IDictionary branchesByTrigger)
                return false;

            if (!branchesByTrigger.Contains(trigger) || branchesByTrigger[trigger] is not IList branchList)
                return false;

            var healedSet = HealedTriggers.GetOrCreateValue(animState);
            if (healedSet.Contains(trigger))
                return false;

            var extracted = ExtractBranches(branchList);
            if (extracted.Count == 0)
                return false;

            var anyBroken = false;
            var firstBrokenAssigned = false;
            var wrapped = new List<(AnimState State, Func<bool>? Condition)>(extracted.Count);

            foreach (var (state, condition) in extracted)
            {
                if (condition == null)
                {
                    wrapped.Add((state, null));
                    continue;
                }

                var isBroken = ProbeThrowsNullRef(condition);
                if (isBroken)
                {
                    anyBroken = true;
                    var fallbackResult = !firstBrokenAssigned;
                    firstBrokenAssigned = true;
                    wrapped.Add((state, CreateStasisSafeCondition(creature, condition, fallbackResult, true)));
                }
                else
                {
                    wrapped.Add((state, CreateStasisSafeCondition(creature, condition, false, false)));
                }
            }

            if (!anyBroken)
                return false;

            branchList.Clear();
            foreach (var (state, condition) in wrapped)
                animState.AddBranch(trigger, state, condition);

            healedSet.Add(trigger);
            return true;
        }

        private static bool HealNextStateBranches(AnimState animState, Creature creature)
        {
            if (HealedNextStates.TryGetValue(animState, out _))
                return false;

            if (NextStatesField?.GetValue(animState) is not IList branchList || branchList.Count == 0)
                return false;

            var extracted = ExtractBranches(branchList);
            if (extracted.Count == 0)
                return false;

            var anyBroken = false;
            var firstBrokenAssigned = false;
            var wrapped = new List<(AnimState State, Func<bool>? Condition)>(extracted.Count);

            foreach (var (state, condition) in extracted)
            {
                if (condition == null)
                {
                    wrapped.Add((state, null));
                    continue;
                }

                var isBroken = ProbeThrowsNullRef(condition);
                if (isBroken)
                {
                    anyBroken = true;
                    var fallbackResult = !firstBrokenAssigned;
                    firstBrokenAssigned = true;
                    wrapped.Add((state, CreateStasisSafeCondition(creature, condition, fallbackResult, true)));
                }
                else
                {
                    wrapped.Add((state, CreateStasisSafeCondition(creature, condition, false, false)));
                }
            }

            if (!anyBroken)
                return false;

            branchList.Clear();
            foreach (var (state, condition) in wrapped)
                animState.AddNextState(state, condition);

            HealedNextStates.Add(animState, new object());
            return true;
        }

        private static List<(AnimState State, Func<bool>? Condition)> ExtractBranches(IList branchList)
        {
            var result = new List<(AnimState, Func<bool>?)>(branchList.Count);
            FieldInfo? stateField = null;
            FieldInfo? conditionField = null;

            foreach (var item in branchList)
            {
                if (item == null)
                    continue;

                if (stateField == null)
                {
                    var branchType = item.GetType();
                    stateField = branchType.GetField("state", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    conditionField = branchType.GetField("condition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }

                if (stateField?.GetValue(item) is not AnimState state)
                    continue;

                var condition = conditionField?.GetValue(item) as Func<bool>;
                result.Add((state, condition));
            }

            return result;
        }

        private static bool ProbeThrowsNullRef(Func<bool> condition)
        {
            try
            {
                _ = condition();
                return false;
            }
            catch (NullReferenceException)
            {
                return true;
            }
        }

        private static Func<bool> CreateStasisSafeCondition(
            Creature creature,
            Func<bool> original,
            bool fallbackResult,
            bool shortCircuitDuringStasis)
        {
            return () =>
            {
                if (shortCircuitDuringStasis && creature.HasPower<ArcaneStasisPower>())
                    return fallbackResult;

                try
                {
                    return original();
                }
                catch (NullReferenceException)
                {
                    return fallbackResult;
                }
            };
        }
    }
}
