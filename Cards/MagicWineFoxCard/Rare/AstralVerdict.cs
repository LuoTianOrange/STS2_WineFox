using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class AstralVerdict() : WineFoxCardBase(
        2, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy)
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(9m, ValueProp.Move),
        ];

        public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [
            WineFoxKeywords.ReleaseKeyword,
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardAstralVerdict);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (Owner is not { Creature: { CombatState: { } combatState } caster } owner)
                return;

            var power = MagicWineFoxSpellCmd.GetPower(owner);
            var activated = 0;

            if (power is { LoadedCount: > 0 })
            {
                await MagicWineFoxSpellCmd.CastAll(choiceContext, owner, null, this);
                activated = Math.Max(0, power.LastReleaseActivatedCount);
            }

            if (CombatManager.Instance.ShouldSkipCombatEffect || caster.IsDead)
                return;

            var totalHits = 1 + activated;
            await using var attackContext = await SpellAttackContext.CreateAsync(
                combatState, choiceContext, this, play);

            await MagicWineFoxSpellCmd.TriggerSpellAttackAnimAsync(caster);

            var interval = Math.Clamp(0.11f - totalHits * 0.005f, 0.045f, 0.10f);
            var initialEnemies = combatState.HittableEnemies.Where(enemy => enemy.IsAlive).ToList();
            if (initialEnemies.Count > 0)
                AstralVerdictVfx.PlayCastAurora(caster, initialEnemies, totalHits, interval);

            for (var i = 0; i < totalHits; i++)
            {
                if (caster.IsDead || CombatManager.Instance.ShouldSkipCombatEffect)
                    break;

                var alive = combatState.HittableEnemies.Where(enemy => enemy.IsAlive).ToList();
                if (alive.Count == 0)
                    break;

                var target = combatState.RunState.Rng.CombatTargets.NextItem(alive);
                if (target == null)
                    break;

                AstralVerdictVfx.PlayStarLance(caster, target);
                await attackContext.DealDamageAsync([target], DynamicVars.Damage.BaseValue);

                if (i < totalHits - 1)
                    await Cmd.CustomScaledWait(interval * 0.6f, interval);
            }
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Damage.UpgradeValueBy(3m);
        }
    }
}
