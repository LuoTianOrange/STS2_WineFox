using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Character;
using STS2_WineFox.Powers;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class MirrorArray() : WineFoxCardBase(
        2, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardMirrorArray);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            RarePowerSpellVfx.PlayMirrorArrayCast(Owner.Creature);
            await PowerCmd.Apply<MirrorArrayPower>(
                choiceContext,
                Owner.Creature,
                1m,
                Owner.Creature,
                this);
        }

        protected override void OnUpgrade()
        {
            AddKeyword(CardKeyword.Innate);
        }
    }
}
