using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2_WineFox.Character;
using STS2_WineFox.Combat.Magic;
using STS2_WineFox.Commands;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Relics
{
    [RegisterRelic(typeof(MagicWineFoxRelicPool))]
    public class MagicWineFoxMasterWand : MagicWineFoxWand, IMagicDamageModifier
    {
        public override RelicAssetProfile AssetProfile => Icons(Const.Paths.MasterStaffIcon);

        protected override int BaseSlotCapacity => MagicWineFoxSpellCmd.DefaultCapacity + 2;

        public override int RelicBonusSlots => 2;

        public decimal SpellDamageBonus =>
            DynamicVars.TryGetValue("SpellDamageBonus", out var bonus) ? bonus.BaseValue : 2m;

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("SlotCapacity", MagicWineFoxSpellCmd.DefaultCapacity + 2),
            new("CastCount", MagicWineFoxSpellCmd.DefaultCastCount),
            new("PreloadSigils", 2m),
            new("LoadDiscount", MagicWineFoxSpellCmd.FirstLoadDiscount),
            new("SpellDamageBonus", 2m),
        ];

        public decimal ModifyMagicDamageAdditive(
            Creature? target,
            decimal baseAmount,
            Creature dealer,
            CardModel cardSource)
        {
            if (!IsMutable || Owner == null || dealer != Owner.Creature || cardSource is not MagicWineFoxSpellCard)
                return 0m;

            return SpellDamageBonus;
        }
    }
}
