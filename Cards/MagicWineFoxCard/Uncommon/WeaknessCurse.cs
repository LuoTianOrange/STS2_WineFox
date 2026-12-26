using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class WeaknessCurse() : MagicWineFoxSpellCard(
        1, CardType.Skill, CardRarity.Uncommon, TargetType.None), IMagicWineFoxSpellCard
    {
        public override SpellTraits Traits =>
            new()
            {
                AttackSpell = false,
                SupportSpell = true,
                AreaOfEffect = true,
                LingerCount = 3
            };

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("Debuff", 1m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardWeaknessCurse);

        public override IEnumerable<CardKeyword> CanonicalKeywords =>
            [.. base.CanonicalKeywords, WineFoxKeywords.LingerKeyword];

        public override string SpellIconPath => Const.Paths.SpellIconWeaknessCurse;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [
            HoverTipFactory.FromPower<WeakPower>(),
            HoverTipFactory.FromPower<VulnerablePower>(),
        ];

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner?.Creature is not { } caster ||
                caster.CombatState is not { } combatState)
                return;

            var amount = DynamicVars["Debuff"].BaseValue;
            var enemies = combatState.HittableEnemies.Where(enemy => enemy.IsAlive).ToList();
            if (enemies.Count > 0)
                MagicSupportAndShieldSpellVfx.PlayWeaknessCurse(caster, enemies);

            foreach (var enemy in enemies)
            {
                var hasWeak = (enemy.GetPower<WeakPower>()?.Amount ?? 0m) > 0m;

                if (hasWeak)
                {
                    await PowerCmd.Apply<VulnerablePower>(
                        context.ChoiceContext, enemy, amount, caster, context.SourceCard);
                }
                else
                {
                    await PowerCmd.Apply<WeakPower>(
                        context.ChoiceContext, enemy, amount, caster, context.SourceCard);
                }
            }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Debuff"].UpgradeValueBy(1m);
        }
    }
}
