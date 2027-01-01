using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Relics;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Powers
{
    /// <summary>
    ///     法杖槽位容器。
    ///     <para>
    ///         这是法术体系唯一的承载 Power：它内部维护一个按装填顺序排列的槽位列表，
    ///         并持有释放轮数与本回合首次装填是否已用掉两个标量。
    ///         结算顺序来自这个列表，与 Power 的获得顺序无关。
    ///     </para>
    ///     <para>
    ///         <c>Amount</c> = 槽位容量；<c>DisplayAmount</c> = 当前已装填数量，
    ///         因此 Power 图标上会显示已装填的进度感。
    ///     </para>
    /// </summary>
    [RegisterPower]
    public class MagicWineFoxSpellSlotPower : WineFoxPower
    {
        public const int HardSlotCap = 30;

        private List<PendingSpellModifierRequest> _pendingModifiers = [];

        private List<MagicWineFoxSpellSlotSnapshot?> _slots = [];

        private int _combatSlotLoss;
        private bool _lethalityConsumedThisTurn;
        private CardPlay? _consumedLethalityPlay;

        protected override void DeepCloneFields()
        {
            base.DeepCloneFields();
            _pendingModifiers = [.. _pendingModifiers];
            _slots = [.. _slots];
        }

        public override Task AfterRemoved(Creature oldOwner)
        {
            _pendingModifiers.Clear();
            _slots.Clear();
            _combatSlotLoss = 0;
            _lethalityConsumedThisTurn = false;
            _consumedLethalityPlay = null;
            return base.AfterRemoved(oldOwner);
        }

        public override PowerType Type => PowerType.Buff;
        public override PowerStackType StackType => PowerStackType.Counter;
        public override PowerAssetProfile AssetProfile => Icons(Const.Paths.EnergyIconCake);

        /// <summary>HUD 上显示已装填数量（槽位容量由 <see cref="PowerModel.Amount" /> 表示）。</summary>
        public override int DisplayAmount => LoadedCount;

        protected override bool IsVisibleInternal => false;

        protected override IEnumerable<DynamicVar> CanonicalVars =>
        [
            new("CastCount", 1m),
            new("FirstLoadDiscountUsed", 0m),
        ];

        public int BaseCastCount => Math.Max(1, (int)DynamicVars["CastCount"].BaseValue);

        private int CastCountBonus =>
            Owner == null
                ? 0
                : Owner.Powers.OfType<ArcaneFinalePower>().Sum(power => power.CastCountBonus);

        /// <summary>释放轮数：每回合结束时触发几轮释放。默认 1。</summary>
        public int CastCount
        {
            get => Math.Max(1, BaseCastCount + CastCountBonus);
            private set => DynamicVars["CastCount"].BaseValue = Math.Max(1, value);
        }

        public int FirstLoadDiscountsUsed
        {
            get => Math.Max(0, (int)DynamicVars["FirstLoadDiscountUsed"].BaseValue);
            private set
            {
                DynamicVars["FirstLoadDiscountUsed"].BaseValue = Math.Max(0, value);
                InvokeDisplayAmountChanged();
            }
        }

        public int FirstLoadDiscountLimit =>
            Owner?.Player?.Relics.OfType<MagicWineFoxWand>().Sum(wand => wand.FirstLoadDiscountCount) ?? 0;

        public bool FirstLoadDiscountUsed => FirstLoadDiscountsUsed >= FirstLoadDiscountLimit;

        /// <summary>是否已执行过唯一升级。</summary>
        public bool Upgraded { get; private set; }

        /// <summary>永久槽位容量，不受临时偏移影响。</summary>
        public int BaseSlotCapacity => Math.Max(0, Amount);

        /// <summary>在场能力与遗物提供的临时偏移合计。</summary>
        private int SlotCapacityOffset =>
            Owner == null
                ? 0
                : Owner.Powers.OfType<ISpellSlotOffsetProvider>().Sum(provider => provider.SlotCapacityOffset)
                  + (Owner.Player?.Relics.OfType<ISpellSlotOffsetProvider>()
                      .Sum(provider => provider.SlotCapacityOffset) ?? 0);

        private int PersistentSlotCapacityOffset =>
            Owner == null
                ? 0
                : Owner.Powers.OfType<ISpellSlotOffsetProvider>()
                      .Where(provider => provider is not TemporarySlotGainPower
                          and not TemporarySlotLossPower
                          and not CompressionCastingPower)
                      .Sum(provider => provider.SlotCapacityOffset)
                  + (Owner.Player?.Relics.OfType<ISpellSlotOffsetProvider>()
                      .Sum(provider => provider.SlotCapacityOffset) ?? 0);

        public int SlotCapacity =>
            Math.Max(0, Math.Min(BaseSlotCapacity + SlotCapacityOffset - _combatSlotLoss, HardSlotCap));

        public int LoadedCount
        {
            get
            {
                SyncSlotCount();
                return _slots.Count(slot => slot != null);
            }
        }

        /// <summary>槽位里真正装着的法术数量，不含法术修正符。</summary>
        public int LoadedSpellCount
        {
            get
            {
                SyncSlotCount();
                return _slots.Count(slot => slot is { IsModifier: false });
            }
        }

        /// <summary>本次释放最多能释放几张：槽位容量 × 释放轮数。</summary>
        public int ReleaseBudget => SlotCapacity * CastCount;

        /// <summary>
        ///     法术链预览的缓存版本号。槽位/修正符/施放次数变化时递增。
        /// </summary>
        public int SpellPreviewVersion { get; private set; }

        public int CachedSpellPreviewSignature { get; private set; }

        public MagicWineFoxSpellReleasePreview? CachedSpellPreview { get; private set; }

        public IReadOnlyList<MagicWineFoxSpellSlotSnapshot?> Slots
        {
            get
            {
                SyncSlotCount();
                return _slots;
            }
        }

        /// <summary>
        ///     本回合首次装填费用减 1是否可用。非消耗式查询——是否消费由
        ///     <see cref="ConsumeFirstLoadDiscount" /> 决定。
        /// </summary>
        public bool CanDiscountFirstLoad => FirstLoadDiscountsUsed < FirstLoadDiscountLimit;

        public bool HasPendingSpellModifiers => _pendingModifiers.Count > 0;

        public int SpellsCastThisTurn { get; private set; }

        /// <summary>本次法杖释放包含的法术总数，供条件类卡牌在释放期间读取。</summary>
        public int ReleaseSpellCount { get; set; }

        /// <summary>本次法杖释放包含的法术过载数量，供释放中的法术读取。</summary>
        public int ReleaseOverloadCount { get; set; }

        public int LastReleaseActivatedCount { get; set; }



        /// <summary>永久增减槽位容量</summary>
        public void ChangeBaseCapacity(int delta)
        {
            EnsureCapacity(BaseSlotCapacity + delta);
        }

        public async Task<int> ConsumeSlotsForCombatAsync(PlayerChoiceContext choiceContext, int amount)
        {
            var removable = Math.Min(Math.Max(0, amount), Math.Max(0, SlotCapacity - 1));
            if (removable <= 0)
                return 0;

            var remaining = removable;
            if (Owner?.Powers.OfType<TemporarySlotGainPower>().FirstOrDefault() is { Amount: > 0 } tempGain)
            {
                var tempConsumed = Math.Min(remaining, tempGain.Amount);
                if (tempConsumed > 0)
                {
                    remaining -= tempConsumed;
                    await PowerCmd.ModifyAmount(choiceContext, tempGain, -tempConsumed, null, null);
                }
            }

            if (remaining > 0)
            {
                var persistentCapacity = BaseSlotCapacity + PersistentSlotCapacityOffset - _combatSlotLoss;
                var maxCombatLoss = Math.Max(0, persistentCapacity - 1);
                _combatSlotLoss += Math.Min(remaining, maxCombatLoss);
            }

            RefreshSlotCapacity();
            return removable;
        }

        public void RefreshSlotCapacity()
        {
            SyncSlotCount();
            SyncLoadedVar();
            InvalidateSpellPreview();
        }

        /// <summary>标记法术链预览缓存失效。</summary>
        public void InvalidateSpellPreview()
        {
            SpellPreviewVersion++;
            CachedSpellPreview = null;
        }

        public void CacheSpellPreview(int version, int signature, MagicWineFoxSpellReleasePreview preview)
        {
            if (version != SpellPreviewVersion)
                return;

            CachedSpellPreviewSignature = signature;
            CachedSpellPreview = preview;
        }

        /// <summary>装填一张法术；槽满返回 false。</summary>
        public bool TryLoad(MagicWineFoxSpellSlotSnapshot snapshot)
        {
            SyncSlotCount();

            for (var i = 0; i < _slots.Count; i++)
            {
                if (_slots[i] != null) continue;

                snapshot.LingerRemaining ??= (snapshot.Card as MagicWineFoxSpellCard)?.LingerCount ?? 1;

                _slots[i] = snapshot;
                SyncLoadedVar();
                InvalidateSpellPreview();
                return true;
            }

            return false;
        }

        /// <summary>取走最旧的一张已装填法术。</summary>
        public MagicWineFoxSpellSlotSnapshot? DrainOldest()
        {
            SyncSlotCount();

            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot == null) continue;

                _slots[i] = null;
                SyncLoadedVar();
                InvalidateSpellPreview();
                return slot;
            }

            return null;
        }

        /// <summary>清空全部装填。</summary>
        public List<MagicWineFoxSpellSlotSnapshot> DrainLoadedSpells()
        {
            SyncSlotCount();

            var spells = _slots
                .Where(slot => slot != null)
                .Cast<MagicWineFoxSpellSlotSnapshot>()
                .ToList();

            ClearSlots();
            return spells;
        }

        public List<MagicWineFoxSpellSlotSnapshot> DrainNonConvergenceForAbsorb(int maxCount)
        {
            SyncSlotCount();

            var absorbed = new List<MagicWineFoxSpellSlotSnapshot>();
            if (maxCount <= 0)
                return absorbed;

            var remaining = new List<MagicWineFoxSpellSlotSnapshot?>(_slots.Count);
            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot != null && absorbed.Count < maxCount && slot.Card is not Convergence)
                {
                    absorbed.Add(slot);
                    continue;
                }

                if (slot != null)
                    remaining.Add(slot);
            }

            if (absorbed.Count == 0)
                return absorbed;

            for (var i = 0; i < _slots.Count; i++)
                _slots[i] = i < remaining.Count ? remaining[i] : null;

            SyncLoadedVar();
            InvalidateSpellPreview();
            return absorbed;
        }

        public void BoostLoadedSpellDamage(decimal delta)
        {
            if (delta <= 0m)
                return;

            SyncSlotCount();
            var changed = false;
            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot == null || slot.IsModifier)
                    continue;

                if (slot.Card.DynamicVars.TryGetValue("Damage", out var damageVar))
                {
                    damageVar.BaseValue += delta;
                    changed = true;
                }
            }

            if (changed)
            {
                InvalidateSpellPreview();
                MagicWineFoxSpellCmd.RefreshWandCardValues(this);
            }
        }

        /// <summary>移除槽内全部过载，返回移除的数量。</summary>
        public int RemoveAllOverloads()
        {
            SyncSlotCount();

            var removed = 0;
            for (var i = 0; i < _slots.Count; i++)
            {
                if (_slots[i]?.Card is not SpellOverload) continue;

                _slots[i] = null;
                removed++;
            }

            if (removed == 0) return 0;

            SyncLoadedVar();
            InvalidateSpellPreview();
            return removed;
        }

        public void ClearSlots()
        {
            SyncSlotCount();

            for (var i = 0; i < _slots.Count; i++)
                _slots[i] = null;

            SyncLoadedVar();
            InvalidateSpellPreview();
        }

        public void EnsureCapacity(int capacity)
        {
            capacity = Math.Clamp(capacity, 0, HardSlotCap);
            if (Amount != capacity)
                SetAmount(capacity);

            SyncSlotCount();
            SyncLoadedVar();
            InvalidateSpellPreview();
        }

        public void SetCastCount(int castCount)
        {
            CastCount = Math.Max(1, castCount);
            RefreshCastCount();
        }

        public void RefreshCastCount()
        {
            InvokeDisplayAmountChanged();
            InvalidateSpellPreview();
        }

        public void ConsumeFirstLoadDiscount()
        {
            if (!CanDiscountFirstLoad) return;
            FirstLoadDiscountsUsed++;
        }

        public override bool TryModifyEnergyCostInCombat(
            CardModel card,
            decimal originalCost,
            out decimal modifiedCost)
        {
            modifiedCost = originalCost;

            if (!CanDiscountFirstLoad)
                return false;

            if (card is not MagicWineFoxSpellCard { IsLoadable: true })
                return false;

            if (card.Owner?.Creature != Owner)
                return false;

            var pile = card.Pile?.Type;
            if (pile != PileType.Hand && pile != PileType.Play)
                return false;

            var discounted = originalCost - MagicWineFoxSpellCmd.FirstLoadDiscount;
            if (discounted >= originalCost)
                return false;

            modifiedCost = Math.Max(0m, discounted);
            return true;
        }

        public bool TryUpgrade(bool expandSlots)
        {
            if (Upgraded) return false;

            Upgraded = true;
            if (expandSlots)
                ChangeBaseCapacity(1);
            else
                SetCastCount(BaseCastCount + 1);

            return true;
        }

        public bool LethalityConsumedThisTurn => _lethalityConsumedThisTurn;

        public CardPlay? ConsumedLethalityPlay => _consumedLethalityPlay;

        public bool HasConsumedLethalityPlay(CardPlay? play)
        {
            return _lethalityConsumedThisTurn
                || (play != null && ReferenceEquals(_consumedLethalityPlay, play));
        }

        public void MarkLethalityConsumed(CardPlay? play)
        {
            _lethalityConsumedThisTurn = true;
            if (play != null)
                _consumedLethalityPlay = play;
            InvalidateSpellPreview();
        }

        public override Task AfterApplied(Creature? applier, CardModel? cardSource)
        {
            _slots = [];
            _pendingModifiers.Clear();
            _combatSlotLoss = 0;
            _lethalityConsumedThisTurn = false;
            _consumedLethalityPlay = null;
            return Task.CompletedTask;
        }

        /// <summary>回合开始时重置首次装填费用减 1，并结算上回合登记的法术修正选择。</summary>
        protected override async Task OnAfterPlayerTurnStart(
            PlayerChoiceContext choiceContext,
            Player player)
        {
            if (player.Creature == Owner)
            {
                FirstLoadDiscountsUsed = 0;
                SpellsCastThisTurn = 0;
                ModifiersPlayedThisTurn = 0;
                _lethalityConsumedThisTurn = false;
                _consumedLethalityPlay = null;
                ClearPendingCastBonus();
                MagicWineFoxSpellCmd.RefreshWandCardValues(this);
            }

            if (_pendingModifiers.Count > 0 && player.Creature == Owner && Owner.Player is { } owner)
            {
                if (CombatManager.Instance is { IsInProgress: false })
                {
                    _pendingModifiers.Clear();
                    return;
                }

                var pending = _pendingModifiers.ToList();
                _pendingModifiers.Clear();

                foreach (var request in pending)
                    await request.Resolve(choiceContext, owner);
            }

            await Task.CompletedTask;
        }

        /// <summary>登记一个延迟到下回合开始的法术修正选择。</summary>
        public void QueueSpellModifier(PendingSpellModifierRequest request)
        {
            _pendingModifiers.Add(request);
        }

        public void IncrementSpellsCast()
        {
            SpellsCastThisTurn++;
        }

        /// <summary>本回合已打出的法术修正张数。</summary>
        public int ModifiersPlayedThisTurn { get; private set; }

        public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            if (Owner?.Player is not { } player)
                return Task.CompletedTask;

            if (cardPlay.Card?.Owner != player)
                return Task.CompletedTask;

            if (cardPlay.Card is IMagicWineFoxSpellModifierCard)
                ModifiersPlayedThisTurn++;

            return Task.CompletedTask;
        }

        private int _pendingCastBonus;

        /// <summary>登记本回合下一次释放的额外轮数。回合开始时清空，不跨回合累积。</summary>
        public void AddPendingCastBonus(int amount)
        {
            if (amount <= 0)
                return;

            _pendingCastBonus += amount;
            InvalidateSpellPreview();
        }

        /// <summary>取走并清空本回合的一次性释放轮数加成。</summary>
        public int ConsumePendingCastBonus()
        {
            var bonus = _pendingCastBonus;
            _pendingCastBonus = 0;
            if (bonus != 0)
                InvalidateSpellPreview();
            return bonus;
        }

        public void ClearPendingCastBonus()
        {
            if (_pendingCastBonus == 0)
                return;

            _pendingCastBonus = 0;
            InvalidateSpellPreview();
        }

        /// <summary>计入一次性加成后，本次释放的轮数。</summary>
        public int PreviewCastCount => Math.Max(1, CastCount + _pendingCastBonus);

        /// <summary>计入一次性加成后，本次释放的轮数。</summary>
        public int ResolveCastCountForRelease()
        {
            return Math.Max(1, CastCount + ConsumePendingCastBonus());
        }

        public override async Task BeforeSideTurnEnd(
            PlayerChoiceContext choiceContext,
            CombatSide side,
            IEnumerable<Creature> participants)
        {
            if (side != Owner.Side)
                return;

            if (CombatManager.Instance.ShouldSkipCombatEffect)
                return;

            if (Owner.Player is not { } player)
                return;

            await MagicWineFoxSpellCmd.CastAll(choiceContext, player, null, null, true);
        }

        private void SyncSlotCount()
        {
            var capacity = SlotCapacity;
            while (_slots.Count < capacity)
                _slots.Add(null);

            if (_slots.Count > capacity)
                _slots.RemoveRange(capacity, _slots.Count - capacity);
        }

        private void SyncLoadedVar()
        {
            InvokeDisplayAmountChanged();
        }
    }
}
