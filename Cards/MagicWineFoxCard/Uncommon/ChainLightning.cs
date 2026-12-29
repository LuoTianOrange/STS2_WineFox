using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class ChainLightning() : MagicWineFoxSpellCard(
        2, CardType.Attack, CardRarity.Uncommon, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(12m, ValueProp.Move),
            new("Decay", 4m),
            new PowerVar<VulnerablePower>(1m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardChainLightning);

        public override string SpellIconPath => Const.Paths.SpellIconChainLightning;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
            [HoverTipFactory.FromPower<VulnerablePower>()];

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner?.Creature is not { } ownerCreature ||
                ownerCreature.CombatState is not { } combatState)
                return;

            var targets = new List<Creature>();

            if (ResolveSpellTarget(context) is { IsAlive: true } primary)
                targets.Add(primary);

            foreach (var enemy in combatState.HittableEnemies.Where(enemy => enemy.IsAlive).ToList())
            {
                if (!targets.Contains(enemy))
                    targets.Add(enemy);
            }

            var damage = DynamicVars.Damage.BaseValue;
            var decay = DynamicVars["Decay"].BaseValue;
            var vulnerable = DynamicVars.Vulnerable.BaseValue;

            var hitChain = targets
                .TakeWhile((_, index) => damage - decay * index > 0m)
                .ToList();
            if (hitChain.Count > 0)
            {
                MagicBeamAndStrikeSpellVfx.PlayChainLightning(ownerCreature, hitChain);

                await using var attackContext = await SpellAttackContext.CreateAsync(
                    combatState, context.ChoiceContext, context.SourceCard, context.Play);

                await MagicWineFoxSpellCmd.TriggerSpellAttackAnimAsync(ownerCreature);

                for (var index = 0; index < targets.Count; index++)
                {
                    var amount = damage - decay * index;

                    if (amount <= 0m)
                        break;

                    var target = targets[index];

                    await attackContext.DealDamageAsync(
                        [target],
                        context.DamageWithModifiers(amount));

                    if (!target.IsAlive)
                        continue;

                    await PowerCmd.Apply<VulnerablePower>(
                        new ThrowingPlayerChoiceContext(),
                        target,
                        vulnerable,
                        ownerCreature,
                        context.SourceCard);
                }
            }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Damage.UpgradeValueBy(3m);
            DynamicVars.Vulnerable.UpgradeValueBy(1m);
        }
    }
}
