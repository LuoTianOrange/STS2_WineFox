using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Powers;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Rewards;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Relics
{
    [RegisterRelic(typeof(MagicWineFoxRelicPool))]
    [RegisterCharacterStarterRelic(typeof(MagicWineFox))]
    [RegisterTouchOfOrobasRefinement(typeof(MagicWineFoxMasterWand))]
    public class MagicWineFoxWand : WineFoxRelic
    {
        public override RelicRarity Rarity => RelicRarity.Starter;
        public override RelicAssetProfile AssetProfile => Icons(Const.Paths.ApprenticeStaffIcon);

        private static readonly Dictionary<ulong, int> PendingBonusSlots = [];

        [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
        public int BonusSlots { get; set; }

        protected virtual int BaseSlotCapacity => MagicWineFoxSpellCmd.DefaultCapacity;

        public int SlotCapacity => BaseSlotCapacity + BonusSlots;

        public override bool ShowCounter => true;

        public override int DisplayAmount => SlotCapacity;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips
        {
            get
            {
                var title = new LocString("relics", "STS2_WINE_FOX_RELIC_SPELL_SLOT_EXPANSION.title");
                var description = new LocString("relics", "STS2_WINE_FOX_RELIC_SPELL_SLOT_EXPANSION.description");
                description.Add("Bonus", BonusSlots);
                return [new HoverTip(title, description)];
            }
        }

        public void ExpandSlot()
        {
            BonusSlots += 1;
            InvokeDisplayAmountChanged();
            Flash();

            // 战斗中拿到加槽时，在场的槽位能力要立刻同步，否则只有下一回合开始才生效。
            if (Owner?.Creature is { } creature &&
                creature.Powers.OfType<MagicWineFoxSpellSlotPower>().FirstOrDefault() is { } power)
                power.EnsureCapacity(SlotCapacity);
        }

        public override Task AfterObtained()
        {
            if (Owner != null && PendingBonusSlots.Remove(Owner.NetId, out var carried) && carried > 0)
            {
                BonusSlots = carried;
                InvokeDisplayAmountChanged();
            }
            return base.AfterObtained();
        }

        public override Task AfterRemoved()
        {
            if (Owner != null && BonusSlots > 0)
                PendingBonusSlots[Owner.NetId] = BonusSlots;

            return base.AfterRemoved();
        }

        public override Task AfterActEntered()
        {
            PendingBonusSlots.Clear();
            return base.AfterActEntered();
        }

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("SlotCapacity", MagicWineFoxSpellCmd.DefaultCapacity),
            new("CastCount", MagicWineFoxSpellCmd.DefaultCastCount),
            new("PreloadSigils", 1m),
            new("LoadDiscount", MagicWineFoxSpellCmd.FirstLoadDiscount),
        ];

        public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
        {
            if (player != Owner) return;

            var slots = SlotCapacity;
            var casts = (int)DynamicVars["CastCount"].BaseValue;

            var power = await MagicWineFoxSpellCmd.EnsurePower(Owner, choiceContext, slots, casts);
            if (power == null) return;

            MagicWineFoxSpellCmd.RefreshWandCardValues(power);


            if (player.PlayerCombatState?.TurnNumber != 1) return;

            Flash();

            var stale = power.LoadedCount;
            if (stale > 0)
                power.ClearSlots();

            var sigils = (int)DynamicVars["PreloadSigils"].BaseValue;
            for (var i = 0; i < sigils; i++)
                await MagicWineFoxSpellCmd.GiveDoubleReleaseSigil(Owner);
        }

        // 回合结束的释放触发已移到 MagicWineFoxSpellSlotPower.AfterSideTurnEnd：
        // 触发条件从「持有本遗物」改为「拥有法术槽能力」，跨角色装填法术时才会一并释放。

        public override Task BeforeCombatRewardOffered(RewardsSet rewards, CombatRoom room)
        {
            if (room.RoomType != RoomType.Boss) return Task.CompletedTask;
            if (rewards.Player != Owner) return Task.CompletedTask;

            if (rewards.Rewards.Any(reward => reward is WandSlotReward))
                return Task.CompletedTask;

            rewards.Rewards.Add(new WandSlotReward(Owner));
            return Task.CompletedTask;
        }
    }
}
