using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Powers;
using STS2_WineFox.Cards.WineFoxCard;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class QuantumLock() : WineFoxCardBase(
        2, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
    {
        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardQuantumLock);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (play.Target is not { } target || Owner?.Creature is not { } caster)
                return;

            if (target.Block > 0m)
                await CreatureCmd.LoseBlock(choiceContext, target, target.Block, caster);

            await PowerCmd.Apply<QuantumLockPower>(
                choiceContext,
                target,
                1m,
                caster,
                this);
        }

        protected override void OnUpgrade()
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}
