using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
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

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardArcaneStasis);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (play.Target is not { IsAlive: true } target || Owner?.Creature is not { } caster)
                return;

            var existing = target.GetPower<ArcaneStasisPower>();
            var removable = target.Powers
                .Where(power => ArcaneStasisPower.IsRemovableBuff(power, target))
                .ToList();

            if (removable.Count == 0 && existing == null)
                return;

            var suspended = new List<ArcaneStasisPower.SuspendedBuff>(removable.Count);

            foreach (var power in removable)
            {
                suspended.Add(ArcaneStasisPower.SuspendedBuff.Capture(power));
                await PowerCmd.Remove(power);
            }

            if (!target.IsAlive)
                return;

            var applied = await PowerCmd.Apply<ArcaneStasisPower>(
                choiceContext,
                target,
                1m,
                caster,
                this);

            if (!target.IsAlive)
                return;

            if (suspended.Count > 0 && (applied ?? target.GetPower<ArcaneStasisPower>()) is { } activeStasis && target.Powers.Contains(activeStasis))
                activeStasis.RecordSuspended(suspended);
        }

        protected override void OnUpgrade()
        {
            AddKeyword(CardKeyword.Retain);
        }
    }
}
