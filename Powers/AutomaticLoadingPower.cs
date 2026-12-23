using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    [RegisterPower]
    public class AutomaticLoadingPower : WineFoxPower
    {
        public override PowerType Type => PowerType.Buff;

        public override PowerStackType StackType => PowerStackType.Counter;

        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.AutomaticLoadingPowerIcon);

        private List<CardModel> _pendingSpells = [];

        protected override void DeepCloneFields()
        {
            base.DeepCloneFields();
            _pendingSpells = [.. _pendingSpells];
        }

        public override Task AfterRemoved(Creature oldOwner)
        {
            _pendingSpells.Clear();
            return base.AfterRemoved(oldOwner);
        }

        public override Task BeforeSideTurnEndEarly(
            PlayerChoiceContext choiceContext,
            CombatSide side,
            IEnumerable<Creature> participants)
        {
            if (side != Owner.Side)
                return Task.CompletedTask;

            if (Owner.Player is not { } player)
                return Task.CompletedTask;

            _pendingSpells.Clear();

            var count = (int)Amount;
            if (count > 0)
                _pendingSpells.AddRange(PileType.Hand.GetPile(player).Cards
                    .Where(card => card is MagicWineFoxSpellCard { IsLoadable: true } and not IMagicWineFoxSpellModifierCard)
                    .TakeLast(count));

            return Task.CompletedTask;
        }

        public override async Task AfterSideTurnEnd(
            PlayerChoiceContext choiceContext,
            CombatSide side,
            IEnumerable<Creature> participants)
        {
            if (side != Owner.Side)
                return;

            if (Owner.Player is not { } player)
                return;

            if (_pendingSpells.Count == 0)
                return;

            var spells = _pendingSpells.ToList();
            _pendingSpells.Clear();

            var slots = await MagicWineFoxSpellCmd.EnsurePower(player, choiceContext);
            if (slots == null)
                return;

            var loaded = false;

            foreach (var spell in spells)
            {
                var snapshot = new MagicWineFoxSpellSlotSnapshot(
                    spell.CreateClone(),
                    null,
                    false,
                    0,
                    spell);

                if (!slots.TryLoad(snapshot))
                    break;

                loaded = true;

                if (!PileType.Discard.GetPile(player).Cards.Contains(spell))
                    await CardPileCmd.Add(spell, PileType.Discard);
            }

            if (loaded)
                Flash();
        }
    }
}
