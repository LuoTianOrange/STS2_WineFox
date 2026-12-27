using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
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

        [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
        public int BonusSlots { get; set; }

        protected virtual int BaseSlotCapacity => MagicWineFoxSpellCmd.DefaultCapacity;

        public virtual int RelicBonusSlots => 0;

        public virtual int FirstLoadDiscountCount => 1;

        public int SlotCapacity => IsMutable && Owner != null
            ? MagicWineFoxSpellCmd.ResolveDefaultCapacity(Owner)
            : BaseSlotCapacity;

        public override bool ShowCounter => true;

        public override int DisplayAmount => SlotCapacity;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips
        {
            get
            {
                if (!IsMutable || Owner == null)
                    return [];

                var title = new LocString("relics", "STS2_WINE_FOX_RELIC_SPELL_SLOT_EXPANSION.title");
                var description = new LocString("relics", "STS2_WINE_FOX_RELIC_SPELL_SLOT_EXPANSION.description");
                description.Add("Bonus", MagicWineFoxSpellCmd.GetPermanentBonusSlots(Owner));
                return [new HoverTip(title, description)];
            }
        }

        public void ExpandSlot()
        {
            if (IsMutable && Owner != null)
                MagicWineFoxSpellCmd.ExpandPermanentSlots(Owner);
        }

        public override Task AfterRemoved()
        {
            if (IsMutable && Owner != null && BonusSlots > 0)
                MagicWineFoxSpellCmd.SyncLegacyBonusSlots(Owner, BonusSlots);
            return Task.CompletedTask;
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
    }
}
