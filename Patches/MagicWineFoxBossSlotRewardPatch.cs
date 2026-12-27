using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Rewards;
using STS2RitsuLib.Patching.Models;

namespace STS2_WineFox.Patches
{
    public sealed class MagicWineFoxBossSlotRewardPatch : IPatchMethod
    {
        public static string PatchId => "magic_winefox_boss_slot_reward";
        public static bool IsCritical => true;
        public static string Description => "Grants MagicWineFox spell slot expansion reward after Boss combat";

        public static ModPatchTarget[] GetTargets()
        {
            return [new(typeof(RewardsSet), nameof(RewardsSet.WithRewardsFromRoom))];
        }

        public static void Postfix(RewardsSet __instance, AbstractRoom room)
        {
            if (room is not CombatRoom { RoomType: RoomType.Boss })
                return;

            var player = __instance.Player;
            if (player?.RunState == null)
                return;

            if (player.RunState.CurrentActIndex >= player.RunState.Acts.Count - 1)
                return;

            if (player.Character is not MagicWineFox && !MagicWineFoxSpellCmd.HasWandRelic(player))
                return;

            if (__instance.Rewards.Any(reward => reward is WandSlotReward))
                return;

            __instance.Rewards.Add(new WandSlotReward(player));
        }
    }
}
