using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Content.Patches;
using STS2_WineFox.Cards.MagicWineFoxCard;

namespace STS2_WineFox.Powers
{
    /// <summary>
    ///     引力场附身的力量削减：本回合内降低目标力量，回合结束自动归还。
    /// </summary>
    [RegisterPower]
    public class GravitationalStrengthDownPower : TemporaryStrengthPower, IModPowerAssetOverrides
    {
        public override AbstractModel OriginModel => ModelDb.Card<GravitationalFieldPossession>();

        protected override bool IsPositive => false;

        public PowerAssetProfile AssetProfile =>
            new(
                Const.Paths.SpellIconGravitationalFieldPossession,
                Const.Paths.SpellIconGravitationalFieldPossession);

        public string? CustomIconPath => AssetProfile.IconPath;
        public string? CustomBigIconPath => AssetProfile.BigIconPath;
    }
}
