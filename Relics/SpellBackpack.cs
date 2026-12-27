using MegaCrit.Sts2.Core.Entities.Relics;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Relics
{
    [RegisterRelic(typeof(MagicWineFoxRelicPool))]
    public class SpellBackpack : WineFoxRelic
    {
        public override RelicAssetProfile AssetProfile => Icons(Const.Paths.SpellBackpackRelicIcon);

        public override RelicRarity Rarity => RelicRarity.Common;

        public override Task AfterObtained()
        {
            MagicWineFoxSpellCmd.ExpandPermanentSlots(Owner);
            return Task.CompletedTask;
        }
    }
}
