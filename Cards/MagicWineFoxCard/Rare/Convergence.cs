using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class Convergence() : MagicWineFoxSpellCard(
        3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy), IMagicWineFoxSpellCard
    {
        private List<MagicWineFoxSpellSlotSnapshot> _absorbedChain = [];

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(8m, ValueProp.Move),
            new("MaxAbsorb", 4m),
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardConvergence);

        public override string SpellIconPath => Const.Paths.SpellIconConvergence;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        public IReadOnlyList<MagicWineFoxSpellSlotSnapshot> AbsorbedChain => _absorbedChain;

        protected override bool IsPlayable
        {
            get
            {
                if (MagicWineFoxSpellCmd.GetPower(Owner) is not { } power)
                    return true;

                if (power.LoadedCount < power.SlotCapacity)
                    return true;

                return power.Slots.Any(slot => slot != null && slot.Card is not Convergence);
            }
        }

        protected override void DeepCloneFields()
        {
            base.DeepCloneFields();
            _absorbedChain = _absorbedChain
                .Select(snapshot => new MagicWineFoxSpellSlotSnapshot(
                    snapshot.Card.CreateClone(),
                    snapshot.Target,
                    snapshot.IsModifier,
                    snapshot.XValue,
                    snapshot.SourceCard)
                {
                    LingerRemaining = snapshot.LingerRemaining,
                    SourcePlay = snapshot.SourcePlay,
                    MirrorExtraApplies = snapshot.MirrorExtraApplies,
                })
                .ToList();
        }

        protected override void AddExtraArgsToDescription(LocString description)
        {
            base.AddExtraArgsToDescription(description);

            if (_absorbedChain.Count == 0)
            {
                description.Add("SealedClause", string.Empty);
                return;
            }

            var names = _absorbedChain.Select(slot =>
                new LocString("cards", $"{slot.Card.Id.Entry}.title").GetFormattedText());
            var clause = new LocString("cards", $"{Id.Entry}.sealedClause");
            clause.Add("Chain", string.Join(" → ", names));
            description.Add("SealedClause", clause.GetFormattedText());
        }

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner?.Creature is { } caster)
                AstralVerdictVfx.PlayConvergenceBurst(caster, ResolveSpellTargets(context), _absorbedChain.Count);

            await DealSpellDamage(context, DynamicVars.Damage.BaseValue);

            if (_absorbedChain.Count > 0 && context.Owner is { } owner)
            {
                await MagicWineFoxSpellCmd.ReleaseSubChainAsync(
                    context.ChoiceContext,
                    owner,
                    context.Target,
                    context.CastSourceCard ?? this,
                    _absorbedChain,
                    context.IsTurnEnd);
            }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            var power = await MagicWineFoxSpellCmd.EnsurePower(Owner, choiceContext);
            if (power != null)
            {
                var maxAbsorb = Math.Max(1, (int)DynamicVars["MaxAbsorb"].BaseValue);
                var absorbed = power.DrainNonConvergenceForAbsorb(maxAbsorb);
                if (absorbed.Count > 0)
                {
                    _absorbedChain = absorbed
                        .Select(snapshot => new MagicWineFoxSpellSlotSnapshot(
                            snapshot.Card.CreateClone(),
                            snapshot.Target,
                            snapshot.IsModifier,
                            snapshot.XValue,
                            snapshot.SourceCard)
                        {
                            LingerRemaining = snapshot.LingerRemaining,
                            SourcePlay = snapshot.SourcePlay,
                            MirrorExtraApplies = snapshot.MirrorExtraApplies,
                        })
                        .ToList();
                }
            }

            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Damage.UpgradeValueBy(4m);
            DynamicVars["MaxAbsorb"].UpgradeValueBy(2m);
        }
    }
}
