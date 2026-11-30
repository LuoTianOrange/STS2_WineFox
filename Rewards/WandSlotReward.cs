using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using STS2_WineFox.Relics;

namespace STS2_WineFox.Rewards
{
    public class WandSlotReward(Player player) : Reward(player)
    {
        private const string DescriptionKey = "STS2_WINE_FOX_RELIC_SPELL_SLOT_EXPANSION";

        protected override RewardType RewardType => RewardType.Relic;

        public override int RewardsSetIndex => 3;

        public override LocString Description => new("relics", DescriptionKey + ".reward");

        public override bool IsPopulated => true;

        protected override string? IconPath => Const.Paths.SpellSlotOutline;

        public override void Populate()
        {
        }

        protected override Task<bool> OnSelect()
        {
            var wand = Player.Relics.OfType<MagicWineFoxWand>().FirstOrDefault();
            if (wand == null) return Task.FromResult(false);

            wand.ExpandSlot();
            return Task.FromResult(true);
        }

        public override void MarkContentAsSeen()
        {
        }
    }
}
