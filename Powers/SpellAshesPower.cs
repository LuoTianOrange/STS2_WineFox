using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2_WineFox.Mechanics;

namespace STS2_WineFox.Powers
{
    /// <summary>
    ///     法术余烬：法杖中的攻击型法术被释放时，给所有敌人叠加灼烧。
    /// </summary>
    [RegisterPower]
    public class SpellAshesPower : WineFoxPower, IMagicWineFoxSpellReleaseObserver
    {
        public override PowerType Type => PowerType.Buff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.SpellAshesPowerIcon);
        public decimal BurnPerCast => Amount;

        public async Task AfterSpellCastAsync(MagicWineFoxSpellCastFrame frame)
        {
            if (frame.Snapshot.Card is not MagicWineFoxSpellCard { Traits.AttackSpell: true })
                return;

            if (BurnPerCast <= 0m)
                return;

            if (Owner is not { } owner || owner.CombatState is not { } combatState)
                return;

            foreach (var enemy in combatState.HittableEnemies.ToList())
            {
                if (!enemy.IsAlive)
                    continue;

                await PowerCmd.Apply<BurningPower>(
                    frame.Context.ChoiceContext,
                    enemy,
                    BurnPerCast,
                    owner,
                    frame.Snapshot.Card);
            }
        }
    }
}
