using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Powers;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class TerminalHorizon() : MagicWineFoxSpellCard(
        2, CardType.Attack, CardRarity.Rare, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(4m, ValueProp.Move),
            new("Hits", 3m),
        ];

        public override SpellTraits Traits => new()
        {
            AreaOfEffect = true,
            HitCount = (int)Math.Max(1m, DynamicVars["Hits"].BaseValue),
        };

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardTerminalHorizon);

        public override string SpellIconPath => Const.Paths.SpellIconTerminalHorizon;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner?.Creature is not { CombatState: { } combatState } caster)
                return;

            var totalHits = ResolveHitCount(context);
            if (totalHits <= 0)
                return;

            var targets = ResolveSpellTargets(context);
            if (targets.Count == 0)
                return;

            TerminalHorizonVfx.Play(caster, targets, totalHits);

            var interval = TerminalHorizonVfx.ComputeSlashInterval(totalHits);
            await Cmd.CustomScaledWait(0.14f, 0.28f);

            await using var attackContext = await SpellAttackContext.CreateAsync(
                combatState, context.ChoiceContext, context.SourceCard, context.Play);

            await MagicWineFoxSpellCmd.TriggerSpellAttackAnimAsync(caster);

            var baseDamage = DynamicVars.Damage.BaseValue;
            var ratio = context.OthersDamageRatio;

            for (var hit = 0; hit < totalHits; hit++)
            {
                if (caster.IsDead || caster.CombatState is null)
                    break;

                var aliveEnemies = combatState.HittableEnemies.Where(enemy => enemy.IsAlive).ToList();
                if (aliveEnemies.Count == 0)
                    break;

                if (ratio > 0m)
                {
                    var primary = ResolveSpellTarget(context);
                    var full = context.DamageWithModifiers(baseDamage);
                    foreach (var enemy in aliveEnemies)
                    {
                        var amount = ReferenceEquals(enemy, primary) ? full : full * ratio;
                        await attackContext.DealDamageAsync([enemy], amount);
                    }
                }
                else
                {
                    await attackContext.DealDamageAsync(aliveEnemies, context.DamageWithModifiers(baseDamage));
                }

                if (hit < totalHits - 1)
                    await Cmd.CustomScaledWait(interval * 0.55f, interval);
            }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            var loaded = await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
            if (!loaded)
                return;

            var power = MagicWineFoxSpellCmd.GetPower(Owner);
            if (power == null)
                return;

            var loadedIndex = -1;
            MagicWineFoxSpellSlotSnapshot? loadedSnapshot = null;
            for (var i = power.Slots.Count - 1; i >= 0; i--)
            {
                if (power.Slots[i] is { } slot && ReferenceEquals(slot.SourceCard, this))
                {
                    loadedIndex = i;
                    loadedSnapshot = slot;
                    break;
                }
            }

            if (loadedIndex < 0)
                return;

            var trailingSlots = Math.Max(0, power.SlotCapacity - (loadedIndex + 1));
            var removable = await power.ConsumeSlotsForCombatAsync(choiceContext, trailingSlots);
            if (removable <= 0)
                return;

            DynamicVars.Damage.BaseValue += removable;
            DynamicVars["Hits"].BaseValue += removable;

            if (loadedSnapshot?.Card is TerminalHorizon clone && !ReferenceEquals(clone, this))
            {
                clone.DynamicVars.Damage.BaseValue = DynamicVars.Damage.BaseValue;
                clone.DynamicVars["Hits"].BaseValue = DynamicVars["Hits"].BaseValue;
            }

            power.InvalidateSpellPreview();
            MagicWineFoxSpellCmd.RefreshWandCardValues(power);

            var experiment = Owner?.Creature?.Powers.OfType<SpellExperimentPower>().FirstOrDefault();
            if (experiment != null)
                await experiment.TryReleaseWhenStaffFull(choiceContext, Owner!, power);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Hits"].UpgradeValueBy(1m);
        }
    }
}
