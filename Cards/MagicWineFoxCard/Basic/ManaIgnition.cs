using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Character;
using STS2_WineFox.Commands;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Cards.MagicWineFoxCard
{
    [RegisterCard(typeof(MagicWineFoxCardPool))]
    [RegisterCharacterStarterCard(typeof(MagicWineFox))]
    [RegisterArchaicToothTranscendence(typeof(ManaBurst))]
    public class ManaIgnition() : WineFoxCardBase(
        0, CardType.Skill, CardRarity.Basic, TargetType.Self)
    {
        public override bool GainsBlock => true;

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new BlockVar(2m, ValueProp.Move),
        ];

        public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [
            CardKeyword.Retain,
            WineFoxKeywords.ReleaseKeyword,
        ];

        public override CardAssetProfile AssetProfile => Art(Const.Paths.CardManaIgnition);

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
        {
            if (Owner is not { } owner || owner.Creature is not { } creature)
                return;

            var releasedSpells = MagicWineFoxSpellCmd.CountLoadedSpells(owner);

            await MagicWineFoxSpellCmd.CastAll(choiceContext, owner, null, this);

            if (releasedSpells <= 0 || CombatManager.Instance.ShouldSkipCombatEffect || !creature.IsAlive)
                return;

            await CreatureCmd.GainBlock(
                creature,
                DynamicVars.Block.BaseValue * releasedSpells,
                ValueProp.Move,
                play);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Block.UpgradeValueBy(1m);
        }
    }
}
