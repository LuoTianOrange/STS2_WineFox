using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Character;
using STS2_WineFox.Combat.Magic;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.VFX;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    public class RechargeShield() : MagicWineFoxSpellCard(
        1, CardType.Skill, CardRarity.Common, TargetType.Self), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new BlockVar(8m, ValueProp.Move)
        ];

        public override bool GainsBlock => true;

        public override SpellTraits Traits => new() { AttackSpell = false, TargetSelf = true };

        public override decimal PreviewBlock => MagicBlock.Resolve(this, DynamicVars.Block.BaseValue);

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardRechargeShield);

        public override string SpellIconPath => Const.Paths.SpellIconRechargeShield;

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            await MagicWineFoxSpellCmd.Load(choiceContext, this, play);
        }

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner?.Creature is not { } owner)
                return;

            MagicSupportAndShieldSpellVfx.PlayRechargeShield(owner);

            await CreatureCmd.GainBlock(
                owner,
                context.BlockWithModifiers(DynamicVars.Block.BaseValue),
                ValueProp.Move,
                context.Play);

            if (!context.IsAffectedByModifiers)
                return;

            await Powers.RechargeSpellPowerBase.RegisterAsync<Powers.RechargeShieldPower>(
                context.ChoiceContext,
                owner,
                new MagicWineFoxSpellSlotSnapshot(
                    context.SourceCard.CreateClone(),
                    null,
                    false,
                    0,
                    context.SourceCard)
                {
                    SourcePlay = context.Play
                },
                context.CastSourceCard);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Block.UpgradeValueBy(3m);
        }
    }
}
