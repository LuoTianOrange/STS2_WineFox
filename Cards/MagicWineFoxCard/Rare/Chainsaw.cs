using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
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
    public class Chainsaw() : MagicWineFoxSpellCard(
        1, CardType.Attack, CardRarity.Rare, TargetType.None), IMagicWineFoxSpellCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new DamageVar(1m, ValueProp.Move),
            new("Slices", 5m),
        ];

        public override SpellTraits Traits => new()
        {
            HitCount = (int)Math.Max(1m, DynamicVars["Slices"].BaseValue)
        };

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardChainsaw);

        public override string SpellIconPath => Const.Paths.SpellIconChainsaw;

        public override decimal PreviewDamage => DynamicVars.Damage.BaseValue;

        public async Task CastAsSpell(MagicWineFoxSpellCastContext context)
        {
            if (context.Owner?.Creature is { } vfxCaster)
                MagicBeamAndStrikeSpellVfx.PlayChainsaw(vfxCaster, ResolveSpellTargets(context), ResolveHitCount(context));

            await DealSpellDamage(context, DynamicVars.Damage.BaseValue);
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            var loaded = await MagicWineFoxSpellCmd.Load(choiceContext, this, play);

            if (!loaded)
                return;

            MagicWineFoxSpellCmd.GetPower(Owner)?.AddPendingCastBonus(1);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Slices"].UpgradeValueBy(1m);
        }
    }
}
