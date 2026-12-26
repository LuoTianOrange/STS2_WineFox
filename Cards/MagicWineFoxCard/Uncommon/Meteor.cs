using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Powers;
using STS2_WineFox.VFX;
using STS2RitsuLib.Cards.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class Meteor() : MagicWineFoxSpellCard(
        2, CardType.Attack, CardRarity.Uncommon, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(10m, ValueProp.Move),
            new("Burn", 3m),
            ModCardVars.Computed("Times", 1m,
                card => 1m + Math.Max(0, (card as Meteor)?.ExtraBurnApplications ?? 0)),
        ];

        [SavedProperty] public int ExtraBurnApplications { get; set; }

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardMeteor);

        public override string SpellIconPath => Const.Paths.SpellIconMeteor;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [
            HoverTipFactory.FromPower<BurningPower>(),
        ];

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner is not { } owner || owner.Creature == null)
                return;

            var origin = context.OriginalCard as Meteor;
            var applications = 1 + Math.Max(0, origin?.ExtraBurnApplications ?? ExtraBurnApplications);

            MagicBeamAndStrikeSpellVfx.PlayMeteor(owner.Creature, ResolveSpellTargets(context));

            await DealSpellDamage(context, DynamicVars.Damage.BaseValue);

            var burn = DynamicVars["Burn"].BaseValue;

            for (var i = 0; i < applications; i++)
            {
                foreach (var target in ResolveSpellTargets(context).Where(target => target.IsAlive).ToList())
                {
                    await PowerCmd.Apply<BurningPower>(
                        context.ChoiceContext,
                        target,
                        burn,
                        owner.Creature,
                        context.SourceCard);
                }
            }

            if (origin != null)
                origin.ExtraBurnApplications = applications;

            ExtraBurnApplications = applications;
            RefreshCardText(origin);
        }

        private void RefreshCardText(Meteor? origin)
        {
            if (Engine.GetMainLoop() is not SceneTree tree)
                return;

            RefreshNode(tree.Root);

            void RefreshNode(Node node)
            {
                if (node is NCard view && view.Model is Meteor meteor && (ReferenceEquals(meteor, this) ||
                                                                        (origin != null &&
                                                                         ReferenceEquals(meteor, origin))))
                    view.UpdateVisuals(view.DisplayingPile, CardPreviewMode.Normal);

                foreach (var child in node.GetChildren())
                    RefreshNode(child);
            }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Burn"].UpgradeValueBy(2m);
        }
    }
}
