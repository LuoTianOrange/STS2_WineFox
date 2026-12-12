using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Character;
using STS2_WineFox.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class ArcaneStasis() : WineFoxCardBase(
        1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
    {
        public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [
            CardKeyword.Exhaust,
        ];

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [
            HoverTipFactory.FromPower<ArcaneStasisPower>(),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardArcaneStasis);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (play.Target is not { IsAlive: true } target || Owner?.Creature is not { } caster)
                return;

            var removable = target.Powers
                .Where(power => ArcaneStasisPower.IsRemovableBuff(power, target))
                .ToList();

            if (removable.Count == 0)
                return;

            var suspended = new List<ArcaneStasisPower.SuspendedBuff>(removable.Count);

            foreach (var power in removable)
            {
                suspended.Add(new(power.Id, power.Amount, power.Applier));
                await PowerCmd.Remove(power);
            }

            if (!target.IsAlive)
                return;

            var existing = target.GetPower<ArcaneStasisPower>();
            if (existing != null)
            {
                existing.RecordSuspended(suspended);
                return;
            }

            var applied = await PowerCmd.Apply<ArcaneStasisPower>(
                choiceContext,
                target,
                1m,
                caster,
                this);

            applied?.RecordSuspended(suspended);
        }

        protected override void OnUpgrade()
        {
            AddKeyword(CardKeyword.Retain);
        }
    }
}
