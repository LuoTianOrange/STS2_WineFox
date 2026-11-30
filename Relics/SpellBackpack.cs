using MegaCrit.Sts2.Core.Entities.Relics;
using STS2_WineFox.Character;
using STS2_WineFox.Mechanics;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Relics
{
    [RegisterRelic(typeof(MagicWineFoxRelicPool))]
    public class SpellBackpack : WineFoxRelic, ISpellSlotOffsetProvider
    {
        public override RelicAssetProfile AssetProfile => Icons(Const.Paths.SpellBackpackRelicIcon);

        public override RelicRarity Rarity => RelicRarity.Common;

        public int SlotCapacityOffset => 1;
    }
}
