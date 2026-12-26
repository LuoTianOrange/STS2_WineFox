using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Characters;
using STS2_WineFox.Content.Descriptors;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;

namespace STS2_WineFox.Character
{
    [RegisterCharacter]
    // [RevealAscensionAfterEpoch(typeof(WineFoxVictoryEpoch))]
    public class MagicWineFox : ModCharacterTemplate<MagicWineFoxCardPool, MagicWineFoxRelicPool, MagicWineFoxPotionPool>
    {
        public static readonly Color Color = new("b66bff");

        public override Color NameColor => Color;
        public override Color MapDrawingColor => Color;
        public override int StartingHp => 88;
        public override int StartingGold => 99;
        public override CharacterGender Gender => CharacterGender.Neutral;
        public override CharacterAssetProfile AssetProfile => WineFoxCharacterAssets.MagicProfile;
        public override float AttackAnimDelay => 0.15f;
        public override float CastAnimDelay => 0.25f;
        public override bool RequiresEpochAndTimeline => false;

        protected override Type UnlocksAfterRunAsType => typeof(Ironclad);

        public override CreatureAnimator GenerateAnimator(MegaSprite controller, Creature creature)
        {
            var hasStandardLowHealth = controller.HasAnimation("low_health_loop");
            var idleName = !hasStandardLowHealth && controller.HasAnimation("idle")
                ? "idle"
                : ResolveAnimation(controller, AnimState.idleAnim, "idle", "Idle");
            var idle = new AnimState(idleName, isLooping: true);
            var lowHealth = hasStandardLowHealth
                ? new AnimState("low_health_loop", isLooping: true)
                : controller.HasAnimation(AnimState.idleAnim) && idleName != AnimState.idleAnim
                    ? new AnimState(AnimState.idleAnim, isLooping: true)
                    : idle;
            var relaxed = controller.HasAnimation(relaxedAnim)
                ? new AnimState(relaxedAnim, isLooping: true)
                : idle;
            var dead = controller.HasAnimation("die")
                ? new AnimState("die")
                : idle;

            var animator = new CreatureAnimator(IsLowHealth(creature) ? lowHealth : idle, controller);
            animator.AddAnyState("Idle", idle, () => !IsLowHealth(creature));
            animator.AddAnyState("Idle", lowHealth, () => IsLowHealth(creature));
            animator.AddAnyState("Relaxed", relaxed);
            animator.AddAnyState("Dead", dead);

            foreach (var (state, trigger) in AnimationStates)
            {
                if (!controller.HasAnimation(state.Id))
                {
                    animator.AddAnyState(trigger, idle, () => !IsLowHealth(creature));
                    animator.AddAnyState(trigger, lowHealth, () => IsLowHealth(creature));
                    continue;
                }

                state.AddNextState(idle, () => !IsLowHealth(creature));
                state.AddNextState(lowHealth, () => IsLowHealth(creature));
                animator.AddAnyState(trigger, state);
            }

            return animator;
        }

        private static string ResolveAnimation(MegaSprite controller, params string[] candidates)
        {
            foreach (var candidate in candidates)
            {
                if (controller.HasAnimation(candidate))
                    return candidate;
            }

            var names = controller.GetSkeleton()?.GetData()?.GetAnimationNames();
            if (names == null)
                return candidates[0];

            foreach (var name in names)
            {
                if (name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0)
                    return name;
            }

            return names.Count > 0 ? names[0] : candidates[0];
        }

        public override List<string> GetArchitectAttackVfx()
        {
            return
            [
                "vfx/vfx_attack_blunt",
                "vfx/vfx_heavy_blunt",
                "vfx/vfx_attack_slash",
            ];
        }
    }
}
