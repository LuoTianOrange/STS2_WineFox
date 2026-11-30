using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Content.Patches;
using STS2_WineFox.Cards.MagicWineFoxCard;

namespace STS2_WineFox.Powers
{
    /// <summary>
    ///     攻防一体的临时荆棘：持续到本回合结束，可挡住敌人接下来的一轮攻击。
    /// </summary>
    [RegisterPower]
    public class CombinedArmsThornsPower : TemporaryThornsPower, IModPowerAssetOverrides
    {
        public override AbstractModel OriginModel => ModelDb.Card<CombinedArms>();

        public PowerAssetProfile AssetProfile =>
            new(Const.Paths.SpellIconCombinedArms, Const.Paths.SpellIconCombinedArms);

        public string? CustomIconPath => AssetProfile.IconPath;
        public string? CustomBigIconPath => AssetProfile.BigIconPath;
    }
}
