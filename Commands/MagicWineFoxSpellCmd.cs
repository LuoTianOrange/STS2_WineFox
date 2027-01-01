using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using STS2_WineFox.Combat.Magic;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Powers;
using STS2_WineFox.Relics;
using STS2_WineFox.Cards.MagicWineFoxCard;
using STS2_WineFox.Cards.WineFoxCard;
using STS2_WineFox.Character;
using STS2RitsuLib.RunData;

namespace STS2_WineFox.Commands
{
    /// <summary>
    ///     法杖/法术系统的唯一入口命令。
    ///     <para>
    ///         结算模型：
    ///         装填 = 支付卡面费用后把法术放进槽位；释放 = 回合结束按槽位顺序释放，
    ///         修正符累积、遇到法术后消费并清空。
    ///     </para>
    /// </summary>
    public static class MagicWineFoxSpellCmd
    {
        /// <summary>默认槽位容量。</summary>
        public const int DefaultCapacity = 4;

        /// <summary>默认释放轮数。</summary>
        public const int DefaultCastCount = 1;

        /// <summary>
        ///     其他角色的默认槽位数。
        /// </summary>
        public const int NonWandDefaultCapacity = 2;

        /// <summary>起始遗物：每回合第一次装填减免的费用。</summary>
        public const int FirstLoadDiscount = 1;

        private const ulong SpellAttackAnimCooldownMs = 480;

        private static int _activeReleaseDepth;
        private static ulong _lastSpellAttackAnimMsec;
        private static readonly AttackCommand SuppressedPreviewCommand = new(0m);

        internal static bool IsReleasingSpellChain => _activeReleaseDepth > 0;

        internal static AttackCommand PrepareSpellAttack(AttackCommand command)
        {
            var now = Time.GetTicksMsec();
            if (_lastSpellAttackAnimMsec != 0 && now - _lastSpellAttackAnimMsec < SpellAttackAnimCooldownMs)
                return command.WithNoAttackerAnim();

            _lastSpellAttackAnimMsec = now;
            return command.OnlyPlayAnimOnce();
        }

        internal static async Task TriggerSpellAttackAnimAsync(Creature caster)
        {
            var now = Time.GetTicksMsec();
            if (_lastSpellAttackAnimMsec != 0 && now - _lastSpellAttackAnimMsec < SpellAttackAnimCooldownMs)
                return;

            _lastSpellAttackAnimMsec = now;
            var delay = caster.Player?.Character?.AttackAnimDelay ?? 0f;
            await CreatureCmd.TriggerAnim(caster, "Attack", delay);
        }

        private static readonly PlayerRunSavedData<SpellSlotBonusSaveState> SpellSlotBonusState =
            RunSavedDataStore.For(Const.ModId).RegisterPerPlayer(
                "magic_winefox_bonus_spell_slots",
                () => new SpellSlotBonusSaveState(),
                new() { WritePolicy = RunSavedDataWritePolicy.WhenNonDefault });

        internal static void InitializeSavedData()
        {
            _ = SpellSlotBonusState;
        }

        public static bool HasWandRelic(Player? player)
        {
            return player?.Relics.OfType<MagicWineFoxWand>().Any() == true;
        }

        public static int GetPermanentBonusSlots(Player? player)
        {
            if (player == null)
                return 0;

            var stored = player.RunState != null ? SpellSlotBonusState.Get(player).BonusSlots : 0;
            var legacy = player.Relics.OfType<MagicWineFoxWand>().Select(w => w.BonusSlots).DefaultIfEmpty(0).Max();
            return Math.Max(0, Math.Max(stored, legacy));
        }

        public static int ResolveDefaultCapacity(Player? owner)
        {
            if (owner == null)
                return DefaultCapacity;

            var baseSlots = owner.Character is MagicWineFox || HasWandRelic(owner)
                ? DefaultCapacity
                : NonWandDefaultCapacity;
            var relicBonus = owner.Relics.OfType<MagicWineFoxWand>().Sum(w => w.RelicBonusSlots);
            var permanentBonus = GetPermanentBonusSlots(owner);
            return Math.Clamp(baseSlots + relicBonus + permanentBonus, 0, MagicWineFoxSpellSlotPower.HardSlotCap);
        }

        public static void SyncLegacyBonusSlots(Player? player, int legacyBonusSlots)
        {
            if (player?.RunState == null || legacyBonusSlots <= 0)
                return;

            var current = SpellSlotBonusState.Get(player).BonusSlots;
            if (legacyBonusSlots > current)
                SpellSlotBonusState.Modify(player, data => data.BonusSlots = legacyBonusSlots);
        }

        public static void ExpandPermanentSlots(Player? player, int amount = 1)
        {
            if (player == null || amount <= 0)
                return;

            var next = GetPermanentBonusSlots(player) + amount;
            if (player.RunState != null)
                SpellSlotBonusState.Modify(player, data => data.BonusSlots = next);

            foreach (var wand in player.Relics.OfType<MagicWineFoxWand>())
            {
                wand.InvokeDisplayAmountChanged();
                wand.Flash();
            }

            if (player.Creature?.Powers.OfType<MagicWineFoxSpellSlotPower>().FirstOrDefault() is { } power)
                power.EnsureCapacity(ResolveDefaultCapacity(player));
        }

        public sealed class SpellSlotBonusSaveState
        {
            public int BonusSlots { get; set; }
        }

        public static async Task<bool> GiveDoubleReleaseSigil(Player owner)
        {
            if (owner?.Creature?.CombatState is not { } combatState)
                return false;

            var sigil = combatState.CreateCard<DoubleReleaseSigil>(owner);
            var instance = await CardPileCmd.AddGeneratedCardToCombat(sigil, PileType.Hand, owner);
            CardCmd.PreviewCardPileAdd(instance);
            return true;
        }

        public static async Task<MagicWineFoxSpellSlotPower?> EnsurePower(Player owner,
            PlayerChoiceContext? choiceContext = null, int? capacity = null,
            int castCount = DefaultCastCount)
        {
            if (owner?.Creature == null) return null;

            var requested = Math.Clamp(
                capacity ?? ResolveDefaultCapacity(owner),
                0,
                MagicWineFoxSpellSlotPower.HardSlotCap);

            var existing = owner.Creature.Powers.OfType<MagicWineFoxSpellSlotPower>().FirstOrDefault();
            if (existing != null)
            {
                existing.EnsureCapacity(Math.Max(existing.BaseSlotCapacity, requested));

                return existing;
            }

            var applied = await PowerCmd.Apply<MagicWineFoxSpellSlotPower>(
                choiceContext ?? new ThrowingPlayerChoiceContext(),
                owner.Creature,
                requested,
                owner.Creature,
                null);

            if (applied == null) return null;

            applied.SetCastCount(castCount);
            return applied;
        }

        public static MagicWineFoxSpellSlotPower? GetPower(Player owner)
        {
            if (owner?.Creature is not { } creature)
                return null;

            foreach (var power in creature.Powers)
            {
                if (power is MagicWineFoxSpellSlotPower slotPower)
                    return slotPower;
            }

            return null;
        }

        /// <summary>
        ///     抽若干张法术牌入手牌。抽牌堆里没有可装填的法术时，若弃牌堆里还有就洗牌后继续，
        ///     两边都没有才停止。
        /// </summary>
        public static async Task DrawSpellsIntoHand(
            PlayerChoiceContext choiceContext,
            Player owner,
            int count,
            bool random = false)
        {
            for (var i = 0; i < count; i++)
            {
                var spell = DrawableSpellInDrawPile(owner);

                if (spell == null)
                {
                    var discardHasSpell = PileType.Discard.GetPile(owner).Cards
                        .Any(card => card is MagicWineFoxSpellCard { IsLoadable: true });

                    if (!discardHasSpell)
                        return;

                    await CardPileCmd.Shuffle(choiceContext, owner);
                    spell = DrawableSpellInDrawPile(owner);

                    if (spell == null)
                        return;
                }

                if (random)
                {
                    var candidates = PileType.Draw.GetPile(owner).Cards
                        .Where(card => card is MagicWineFoxSpellCard { IsLoadable: true })
                        .ToList();

                    spell = candidates[owner.RunState.Rng.CombatCardGeneration.NextInt(candidates.Count)];
                }

                CardCmd.PreviewCardPileAdd(
                    await CardPileCmd.Add(spell, PileType.Hand, CardPilePosition.Top));
            }
        }

        private static CardModel? DrawableSpellInDrawPile(Player owner)
        {
            return PileType.Draw.GetPile(owner).Cards
                .FirstOrDefault(card => card is MagicWineFoxSpellCard { IsLoadable: true });
        }

        /// <summary>本次法杖释放包含的法术总数（不含修正符）；非释放期间回落到槽内当前数量。</summary>
        public static int CountLoadedSpells(Player? owner)
        {
            if (owner == null)
                return 0;

            var power = GetPower(owner);
            if (power == null)
                return 0;

            if (power.ReleaseSpellCount > 0)
                return power.ReleaseSpellCount;

            return power.Slots.Count(slot =>
                slot?.Card is IMagicWineFoxSpellCard and not IMagicWineFoxSpellModifierCard);
        }

        /// <summary>本次释放装填的法术过载数量；非释放期间回落到槽内当前数量。</summary>
        public static int CountLoadedOverloads(Player? owner)
        {
            if (owner == null)
                return 0;

            var power = GetPower(owner);
            if (power == null)
                return 0;

            if (power.ReleaseOverloadCount > 0)
                return power.ReleaseOverloadCount;

            return power.Slots.Count(slot => slot?.Card is SpellOverload);
        }

        /// <summary>装填一张法术。返回是否成功（槽满时失败）。</summary>
        public static async Task<bool> Load(
            PlayerChoiceContext choiceContext,
            CardModel card,
            CardPlay play,
            bool isModifier = false,
            int xValue = 0)
        {
            var owner = card.Owner;
            var power = await EnsurePower(owner, choiceContext);
            if (power == null) return false;

            var mirrorExtraApplies = 0;
            if ((isModifier || card is IMagicWineFoxSpellModifierCard)
                && !play.IsAutoPlay
                && owner?.Creature?.Powers.OfType<MirrorArrayPower>().FirstOrDefault() is { } mirrorPower
                && mirrorPower.TryConsumeForTurn(out var extraApplies))
                mirrorExtraApplies = extraApplies;

            var snapshot = new MagicWineFoxSpellSlotSnapshot(
                card.CreateClone(), play.Target, isModifier, xValue, card)
            {
                SourcePlay = play,
                PenNibArmed = SpellPenNibContext.TryConsumeArmedPlay(owner, play),
                MirrorExtraApplies = mirrorExtraApplies,
            };

            // 序列回响：把这张法术记为「始终释放」的法术。
            var echo = owner?.Creature?.Powers.OfType<EchoesSequencePower>().FirstOrDefault();
            echo?.TryBind(card);

            // 槽满：按设计「装不下就是装不下」，不做自动过载（充能球式的槽满转化不适用于法杖）。
            if (!power.TryLoad(snapshot)) return false;


            // 复现：若它打出时法杖为空、正等待认领，则认领这张刚装填的法术。
            owner?.Creature?.Powers.OfType<ReproductionPower>().FirstOrDefault()?.TryBind(snapshot);

            if (power.CanDiscountFirstLoad && !play.IsAutoPlay)
                power.ConsumeFirstLoadDiscount();

            // 奥术电容：装填攻击型法术时累积蓄能。
            var capacitor = owner?.Creature?.Powers.OfType<ArcaneCapacitorPower>().FirstOrDefault();
            if (capacitor != null)
                await capacitor.OnSpellLoaded(choiceContext, card);

            // 装填后立刻刷新法杖内所有卡的显示数值（Power + 法术修正符）。
            RefreshWandCardValues(power);

            var experiment = owner?.Creature?.Powers.OfType<SpellExperimentPower>().FirstOrDefault();
            if (experiment != null)
                await experiment.TryReleaseWhenStaffFull(choiceContext, owner!, power);

            return true;
        }

        /// <summary>释放：按装填顺序释放全部已装填法术。</summary>
        public static async Task CastAll(
            PlayerChoiceContext choiceContext,
            Player owner,
            Creature? fallbackTarget,
            CardModel? sourceCard,
            bool isTurnEnd = false)
        {
            var power = GetPower(owner);
            if (power == null) return;

            if (CombatManager.Instance.ShouldSkipCombatEffect)
                return;

            _activeReleaseDepth++;
            try
            {
            var loaded = power.DrainLoadedSpells();

            power.ReleaseSpellCount = loaded.Count(snapshot =>
                snapshot.Card is IMagicWineFoxSpellCard and not IMagicWineFoxSpellModifierCard);

            SpellCastTrace.Step(
                $"release start loaded={loaded.Count} budget={power.ReleaseBudget} rounds={power.CastCount}");
            var carried = new List<MagicWineFoxSpellSlotSnapshot>();
            if (!isTurnEnd)
                carried.AddRange(loaded.Where(snapshot => snapshot.Card is SpellOverload));

            var overloadCount = loaded.Count(snapshot => snapshot.Card is SpellOverload);
            power.ReleaseOverloadCount = overloadCount;

            if (overloadCount > 0)
            {
                var overloadState = new MagicWineFoxSpellModifierState();

                foreach (var entry in loaded)
                {
                    if (entry.Card is not SpellOverload overload)
                        continue;

                    overload.OverloadCount = overloadCount;

                    await overload.CastAsSpell(new(
                        choiceContext, owner, null, entry.Card, sourceCard, overloadState)
                    {
                        IsTurnEnd = isTurnEnd
                    });
                }
            }

            var spells = loaded;

            var castCount = power.ResolveCastCountForRelease();
            power.LastReleaseActivatedCount = 0;

            var activatedCounter = new int[1];
            var preserved = spells.Count > 0
                ? await ResolveSpellChain(
                    choiceContext, owner, fallbackTarget, sourceCard, spells,
                    power.SlotCapacity * castCount, castCount, isTurnEnd, activatedCounter)
                : [];
            power.LastReleaseActivatedCount = activatedCounter[0];

            if (owner.Creature is { } refluxSource &&
                refluxSource.Powers.OfType<ManaRefluxPower>().FirstOrDefault() is { } reflux)
                reflux.Arm(power.SpellsCastThisTurn);

            foreach (var snapshot in carried.Concat(preserved))
                if (!power.TryLoad(snapshot))
                    break;

            EnsureEchoLoaded(owner);
            RefreshWandCardValues(power);

            SpellCastTrace.Step(
                $"release end reloaded={carried.Count + preserved.Count} reloaded_ok={power.LoadedCount}");
            power.ReleaseSpellCount = 0;
            power.ReleaseOverloadCount = 0;
            }
            finally
            {
                _activeReleaseDepth = Math.Max(0, _activeReleaseDepth - 1);
            }
        }

        /// <summary>把【序列回响】绑定的法术自动装回法杖。</summary>
        private static void EnsureEchoLoaded(Player owner)
        {
            if (owner is null)
                return;

            var echo = owner.Creature?.Powers.OfType<EchoesSequencePower>().FirstOrDefault();
            if (echo?.EchoSpell is not { } template)
                return;

            var power = GetPower(owner);
            if (power == null)
                return;

            // 每次装回都用新的克隆，避免复用已被结算过的实例。
            power.TryLoad(new(template.CreateClone(), null, false, 0, template));
        }

        /// <summary>释放序列中最旧的一张法术，其余保留。</summary>
        public static async Task CastOldest(
            PlayerChoiceContext choiceContext,
            Player owner,
            Creature? fallbackTarget,
            CardModel? sourceCard)
        {
            var power = GetPower(owner);
            if (power == null) return;

            var chain = new List<MagicWineFoxSpellSlotSnapshot>();

            MagicWineFoxSpellSlotSnapshot? oldest = null;
            while (oldest == null)
            {
                if (power.DrainOldest() is not { } next)
                    break;

                chain.Add(next);

                if (next.Card is not IMagicWineFoxSpellModifierCard)
                    oldest = next;
            }

            if (oldest == null)
            {
                foreach (var orphan in chain)
                    power.TryLoad(orphan);

                RefreshWandCardValues(power);
                return;
            }

            power.ReleaseSpellCount = 1 + power.Slots.Count(slot =>
                slot?.Card is IMagicWineFoxSpellCard and not IMagicWineFoxSpellModifierCard);

            _activeReleaseDepth++;
            try
            {
                var preserved = await ResolveSpellChain(
                    choiceContext,
                    owner,
                    fallbackTarget,
                    sourceCard,
                    chain,
                    1,
                    1);

                foreach (var snapshot in preserved)
                    if (!power.TryLoad(snapshot))
                        break;

                EnsureEchoLoaded(owner);
                RefreshWandCardValues(power);

                power.ReleaseSpellCount = 0;
            }
            finally
            {
                _activeReleaseDepth = Math.Max(0, _activeReleaseDepth - 1);
            }
        }

        public static void ClearLoaded(Player owner)
        {
            GetPower(owner)?.ClearSlots();
        }

        /// <summary>
        ///     把修正符登记的伤害修正抬高本张法术的伤害值，并同步写到实体卡上，使加成随卡留在本场战斗。
        /// </summary>
        private static void ApplyDamageCorrection(
            MagicWineFoxSpellSlotSnapshot snapshot,
            MagicWineFoxSpellModifierState modifiers)
        {
            var amount = modifiers.ConsumeDamageCorrection();

            if (amount <= 0m)
                return;

            RaiseDamage(snapshot.Card, amount);

            if (snapshot.SourceCard is { } source && !ReferenceEquals(source, snapshot.Card))
                RaiseDamage(source, amount);
        }

        private static void RaiseDamage(CardModel card, decimal amount)
        {
            if (!card.DynamicVars.TryGetValue("Damage", out var damage))
                return;

            damage.BaseValue += amount;
        }

        /// <summary>
        ///     顺序释放：累积修正 → 遇法术按次数施放 → 清空累积器。
        /// </summary>
        public static async Task DrawForSpellRelease(
            PlayerChoiceContext choiceContext,
            Player? owner,
            decimal count,
            bool isTurnEnd,
            CardModel? sourceCard = null)
        {
            if (owner is null || count <= 0m)
                return;

            var deferToNextTurn = isTurnEnd || owner.PlayerCombatState?.Phase == PlayerTurnPhase.End;
            if (!deferToNextTurn)
            {
                await CardPileCmd.Draw(choiceContext, count, owner);
                return;
            }

            if (owner.Creature is not { } creature || CombatManager.Instance.ShouldSkipCombatEffect || !creature.IsAlive)
                return;

            await PowerCmd.Apply<DrawCardsNextTurnPower>(
                choiceContext,
                creature,
                count,
                creature,
                sourceCard);
        }

        internal static async Task ReleaseSubChainAsync(
            PlayerChoiceContext choiceContext,
            Player owner,
            Creature? fallbackTarget,
            CardModel? sourceCard,
            IReadOnlyList<MagicWineFoxSpellSlotSnapshot> sealedChain,
            bool isTurnEnd = false)
        {
            if (sealedChain.Count == 0 || CombatManager.Instance.ShouldSkipCombatEffect)
                return;

            var clones = sealedChain
                .Where(snapshot => snapshot.Card is not Convergence)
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

            if (clones.Count == 0)
                return;

            _activeReleaseDepth++;
            try
            {
                await ResolveSpellChain(
                    choiceContext,
                    owner,
                    fallbackTarget,
                    sourceCard,
                    clones,
                    Math.Max(clones.Count, 1),
                    1,
                    isTurnEnd);
            }
            finally
            {
                _activeReleaseDepth = Math.Max(0, _activeReleaseDepth - 1);
            }
        }

        private static async Task<IReadOnlyList<MagicWineFoxSpellSlotSnapshot>> ResolveSpellChain(
            PlayerChoiceContext choiceContext,
            Player owner,
            Creature? fallbackTarget,
            CardModel? sourceCard,
            IReadOnlyList<MagicWineFoxSpellSlotSnapshot> spells,
            int releaseBudget,
            int rounds,
            bool isTurnEnd = false,
            int[]? activatedCounter = null)
        {
            var modifiers = new MagicWineFoxSpellModifierState();
            var used = 0;
            var lookBehind = CollectLookBehindModifiers(spells);
            var history = new List<MagicWineFoxSpellSlotSnapshot>();
            var cast = new HashSet<MagicWineFoxSpellSlotSnapshot>(ReferenceEqualityComparer.Instance);

            modifiers.SetWandModifierCount(
                spells.Count(snapshot => snapshot.Card is IMagicWineFoxSpellModifierCard));
            modifiers.SetWandSpellCount(
                spells.Count(snapshot => snapshot.Card is IMagicWineFoxSpellCard
                    and not IMagicWineFoxSpellModifierCard));

            foreach (var snapshot in spells)
            {
                if (snapshot.Card is IMagicWineFoxSpellWandModifierCard wandModifier)
                {
                    var applyTimes = 1 + Math.Max(0, snapshot.MirrorExtraApplies);
                    for (var m = 0; m < applyTimes; m++)
                    {
                        modifiers.SetCurrentX(snapshot.XValue);
                        modifiers.SetCurrentTarget(snapshot.Target);
                        wandModifier.ApplyModifier(modifiers);
                        modifiers.MarkWandModifierApplied();
                        if (activatedCounter != null)
                            activatedCounter[0]++;
                    }
                }
            }

            var wrapModifiers = CollectWrapModifiers(spells);

            SpellCastTrace.Step(
                $"chain spells={spells.Count} rounds={Math.Max(1, rounds)} extra_rounds={modifiers.ExtraRounds} " +
                $"budget={releaseBudget} wrap={wrapModifiers.Count} look_behind={lookBehind.Count}");
            for (var round = 0; round < Math.Max(1, rounds) + Math.Max(0, modifiers.ExtraRounds); round++)
            {
                SpellCastTrace.Step($"round {round} begin");
                var wrapPending = wrapModifiers.Count > 0;

                for (var index = 0; index < spells.Count; index++)
                {
                    var snapshot = spells[index];

                    if (used >= releaseBudget)
                        break;

                    if (snapshot.Card is IMagicWineFoxSpellReverseModifierCard)
                    {
                        var replayState = modifiers.Copy();

                        for (var rewind = history.Count - 1; rewind >= 0; rewind--)
                        {
                            await CastSpellEntry(
                                choiceContext,
                                owner,
                                sourceCard,
                                fallbackTarget,
                                history[rewind],
                                replayState,
                                isTurnEnd);

                            replayState = CreateReplayState(modifiers);
                        }

                        return [.. BuildLingeringPreserved(spells, cast), .. spells.Skip(index + 1)];
                    }

                    if (snapshot.Card is SpellOverload)
                        continue;

                    if (snapshot.Card is IMagicWineFoxSpellModifierCard modifierEntry)
                    {
                        if (wrapModifiers.Contains(snapshot))
                            continue;

                        if (snapshot.Card is not IMagicWineFoxSpellLookBehindModifierCard and
                            not IMagicWineFoxSpellWandModifierCard)
                        {
                            var applyTimes = 1 + Math.Max(0, snapshot.MirrorExtraApplies);
                            for (var m = 0; m < applyTimes; m++)
                            {
                                modifiers.SetCurrentX(snapshot.XValue);
                                modifierEntry.ApplyModifier(modifiers);
                                modifiers.MarkModifierApplied();
                                if (activatedCounter != null)
                                    activatedCounter[0]++;
                            }
                        }

                        SpellCastTrace.Step($"apply modifier {SpellCastTrace.Name(snapshot)}");
                        if (modifiers.DrawForModifierEntries && modifiers.DrawCount > 0m)
                            await DrawForSpellRelease(choiceContext, owner, modifiers.DrawCount, isTurnEnd, snapshot.Card);

                        continue;
                    }

                    if (snapshot.Card is not IMagicWineFoxSpellCard)
                    {
                        modifiers.Reset();
                        continue;
                    }

                    if (wrapPending)
                    {
                        wrapPending = false;

                        foreach (var wrapSnapshot in spells)
                        {
                            if (!wrapModifiers.Contains(wrapSnapshot))
                                continue;

                            var applyTimes = 1 + Math.Max(0, wrapSnapshot.MirrorExtraApplies);
                            for (var m = 0; m < applyTimes; m++)
                            {
                                modifiers.SetCurrentX(wrapSnapshot.XValue);
                                (wrapSnapshot.Card as IMagicWineFoxSpellModifierCard)?.ApplyModifier(modifiers);
                                modifiers.MarkModifierApplied();
                                if (activatedCounter != null)
                                    activatedCounter[0]++;
                            }
                        }
                    }

                    if (lookBehind.TryGetValue(index, out var attached))
                        foreach (var extra in attached)
                        {
                            var applyTimes = 1 + Math.Max(0, extra.MirrorExtraApplies);
                            for (var m = 0; m < applyTimes; m++)
                            {
                                modifiers.SetCurrentX(extra.XValue);
                                (extra.Card as IMagicWineFoxSpellModifierCard)?.ApplyModifier(modifiers);
                                modifiers.MarkModifierApplied();
                                if (activatedCounter != null)
                                    activatedCounter[0]++;
                            }
                        }

                    modifiers.SetCurrentX(snapshot.XValue);

                    ApplyDamageCorrection(snapshot, modifiers);

                    history.Add(snapshot);

                    // 本次释放途中敌人已被清空时，剩下的法术不再结算。
                    if (CombatManager.Instance.ShouldSkipCombatEffect)
                        break;

                    await CastSpellEntry(choiceContext, owner, sourceCard, fallbackTarget, snapshot, modifiers, isTurnEnd);
                    if (activatedCounter != null)
                        activatedCounter[0]++;
                    cast.Add(snapshot);

                    used += modifiers.BudgetCost;
                    modifiers.Reset();
                }

                if (used >= releaseBudget)
                    break;
            }

            return BuildLingeringPreserved(spells, cast);
        }

        private static HashSet<MagicWineFoxSpellSlotSnapshot> CollectWrapModifiers(
            IReadOnlyList<MagicWineFoxSpellSlotSnapshot> spells)
        {
            var wrap = new HashSet<MagicWineFoxSpellSlotSnapshot>();
            var lastSpell = -1;

            for (var i = 0; i < spells.Count; i++)
                if (spells[i].Card is IMagicWineFoxSpellCard and not IMagicWineFoxSpellModifierCard)
                    lastSpell = i;

            if (lastSpell < 0)
                return wrap;

            for (var i = lastSpell + 1; i < spells.Count; i++)
            {
                if (spells[i].Card is not IMagicWineFoxSpellModifierCard)
                    continue;

                if (spells[i].Card is IMagicWineFoxSpellLookBehindModifierCard or IMagicWineFoxSpellWandModifierCard)
                    continue;

                wrap.Add(spells[i]);
            }

            return wrap;
        }

        /// <summary>
        ///     结算滞留：本次真正释放过的法术各扣一次，没扣完的随释放结束后装回槽位。
        ///     释放轮数产生的重复释放不额外扣。
        /// </summary>
        private static List<MagicWineFoxSpellSlotSnapshot> BuildLingeringPreserved(
            IReadOnlyList<MagicWineFoxSpellSlotSnapshot> spells,
            HashSet<MagicWineFoxSpellSlotSnapshot> cast)
        {
            var preserved = new List<MagicWineFoxSpellSlotSnapshot>();

            foreach (var snapshot in spells)
            {
                if (!cast.Contains(snapshot))
                    continue;

                if (snapshot.Card is not MagicWineFoxSpellCard card || card.LingerCount <= 1)
                    continue;

                var remaining = (snapshot.LingerRemaining ?? card.LingerCount) - 1;
                snapshot.LingerRemaining = Math.Max(0, remaining);

                if (remaining > 0)
                    preserved.Add(snapshot);
            }

            return preserved;
        }

        /// <summary>
        ///     预览本次释放：与 <see cref="ResolveSpellChain" /> 使用同一套规则推演，
        ///     返回执行顺序与预估总伤害，供 UI（如遗物悬停提示）显示。
        /// </summary>
        public static MagicWineFoxSpellReleasePreview PreviewRelease(MagicWineFoxSpellSlotPower? power)
        {
            var empty = new MagicWineFoxSpellReleasePreview([], 0m);
            if (power == null)
                return empty;

            var spells = power.Slots.Where(snapshot => snapshot != null).Select(snapshot => snapshot!).ToList();
            if (spells.Count == 0)
                return empty;

            var modifiers = new MagicWineFoxSpellModifierState();
            var used = 0;
            var lookBehind = CollectLookBehindModifiers(spells);
            var segments = new List<MagicWineFoxSpellPreviewSegment>();
            var totalBlock = 0m;
            var pending = new List<CardModel>();
            var cast = new List<MagicWineFoxSpellSlotSnapshot>();
            var total = 0m;

            var enemyCount = Math.Max(1, power.Owner?.CombatState?.HittableEnemies.Count ?? 1);
            var buffBudget = PreviewAttackBuffBudget.FromOwner(power.Owner, power);

            var previewSpellCount = spells.Count(snapshot => snapshot.Card is IMagicWineFoxSpellCard
                and not IMagicWineFoxSpellModifierCard);

            modifiers.SetWandModifierCount(
                spells.Count(snapshot => snapshot.Card is IMagicWineFoxSpellModifierCard));
            modifiers.SetWandSpellCount(
                spells.Count(snapshot => snapshot.Card is IMagicWineFoxSpellCard
                    and not IMagicWineFoxSpellModifierCard));

            foreach (var snapshot in spells)
            {
                if (snapshot.Card is IMagicWineFoxSpellWandModifierCard wandModifier)
                {
                    var applyTimes = 1 + Math.Max(0, snapshot.MirrorExtraApplies);
                    for (var m = 0; m < applyTimes; m++)
                    {
                        modifiers.SetCurrentX(snapshot.XValue);
                        modifiers.SetCurrentTarget(snapshot.Target);
                        wandModifier.ApplyModifier(modifiers);
                    }
                }
            }

            var simulatedCasts = new Dictionary<CardModel, int>();
            var previewWrapModifiers = CollectWrapModifiers(spells);

            var previewCastCount = power.PreviewCastCount;
            var previewBudget = power.SlotCapacity * Math.Max(1, previewCastCount);

            for (var round = 0;
                 round < Math.Max(1, previewCastCount) + Math.Max(0, modifiers.ExtraRounds)
                 && used < previewBudget;
                 round++)
            {
                if (previewSpellCount == 0 && round > 0)
                    break;

                var roundSteps = new List<MagicWineFoxSpellPreviewStep>();
                var wrapPending = previewWrapModifiers.Count > 0;
                pending.Clear();

                for (var index = 0; index < spells.Count; index++)
                {
                    var snapshot = spells[index];

                    if (used >= previewBudget)
                        break;

                    if (snapshot.Card is IMagicWineFoxSpellReverseModifierCard)
                    {
                        roundSteps.Add(new(
                            snapshot.Card, MagicWineFoxSpellPreviewKind.Reverse, 0m, 0));
                        segments.Add(new(
                            MagicWineFoxSpellPreviewSegmentKind.Forward, roundSteps));

                        var replay = new List<MagicWineFoxSpellPreviewStep>();

                        for (var back = pending.Count - 1; back >= 0; back--)
                        {
                            replay.Add(new(
                                pending[back], MagicWineFoxSpellPreviewKind.Modifier, 0m, 0));
                        }

                        var replayState = modifiers.Copy();

                        for (var rewind = cast.Count - 1; rewind >= 0; rewind--)
                        {
                            var replayOrigin = cast[rewind].SourceCard;
                            var (replayDamage, replayHits, replayTotal) = EstimateDamage(
                                cast[rewind].Card, replayState, enemyCount, buffBudget, previewSpellCount,
                                replayOrigin,
                                replayOrigin != null && simulatedCasts.TryGetValue(replayOrigin, out var replayUsed)
                                    ? replayUsed
                                    : 0,
                                cast[rewind].Target,
                                cast[rewind]);
                            var (replayBlockPerCast, replayTotalBlock) = EstimateBlock(
                                cast[rewind].Card, replayState, buffBudget, previewSpellCount);
                            total += replayTotal;
                            totalBlock += replayTotalBlock;

                            replay.Add(new(
                                cast[rewind].Card, MagicWineFoxSpellPreviewKind.Replay, replayDamage, replayHits, replayTotal, replayBlockPerCast));

                            replayState = CreateReplayState(modifiers);
                        }

                        if (replay.Count > 0)
                            segments.Add(new(
                                MagicWineFoxSpellPreviewSegmentKind.Replay, replay));

                        var kept = new List<MagicWineFoxSpellPreviewStep>();

                        for (var rest = index + 1; rest < spells.Count; rest++)
                        {
                            kept.Add(new(
                                spells[rest].Card, MagicWineFoxSpellPreviewKind.Kept, 0m, 0));
                        }

                        if (kept.Count > 0)
                            segments.Add(new(
                                MagicWineFoxSpellPreviewSegmentKind.Kept, kept));

                        return new(segments, total, totalBlock);
                    }

                    if (snapshot.Card is SpellOverload)
                        continue;

                    if (snapshot.Card is IMagicWineFoxSpellModifierCard modifierEntry)
                    {
                        if (previewWrapModifiers.Contains(snapshot))
                            continue;

                        if (snapshot.Card is not IMagicWineFoxSpellLookBehindModifierCard and
                            not IMagicWineFoxSpellWandModifierCard)
                        {
                            var applyTimes = 1 + Math.Max(0, snapshot.MirrorExtraApplies);
                            for (var m = 0; m < applyTimes; m++)
                            {
                                modifiers.SetCurrentX(snapshot.XValue);
                                modifierEntry.ApplyModifier(modifiers);
                                modifiers.MarkModifierApplied();
                            }
                            pending.Add(snapshot.Card);
                        }

                        roundSteps.Add(new(
                            snapshot.Card, MagicWineFoxSpellPreviewKind.Modifier, 0m, 0));

                        continue;
                    }

                    if (snapshot.Card is not IMagicWineFoxSpellCard)
                    {
                        modifiers.Reset();
                        continue;
                    }

                    if (wrapPending)
                    {
                        wrapPending = false;

                        foreach (var wrapSnapshot in spells)
                        {
                            if (!previewWrapModifiers.Contains(wrapSnapshot))
                                continue;

                            var applyTimes = 1 + Math.Max(0, wrapSnapshot.MirrorExtraApplies);
                            for (var m = 0; m < applyTimes; m++)
                            {
                                modifiers.SetCurrentX(wrapSnapshot.XValue);
                                (wrapSnapshot.Card as IMagicWineFoxSpellModifierCard)?.ApplyModifier(modifiers);
                            }

                            roundSteps.Add(new(
                                wrapSnapshot.Card, MagicWineFoxSpellPreviewKind.Modifier, 0m, 0));
                        }
                    }

                    if (lookBehind.TryGetValue(index, out var attached))
                        foreach (var extra in attached)
                        {
                            var applyTimes = 1 + Math.Max(0, extra.MirrorExtraApplies);
                            for (var m = 0; m < applyTimes; m++)
                            {
                                modifiers.SetCurrentX(extra.XValue);
                                (extra.Card as IMagicWineFoxSpellModifierCard)?.ApplyModifier(modifiers);
                            }
                        }

                    modifiers.SetCurrentX(snapshot.XValue);

                    var correction = modifiers.ConsumeDamageCorrection();

                    if (correction > 0m)
                        modifiers.AddDamageBonus(correction);

                    var origin = snapshot.SourceCard;
                    var extraCasts = origin != null && simulatedCasts.TryGetValue(origin, out var alreadyUsed)
                        ? alreadyUsed
                        : 0;

                    var (damage, hits, stepTotal) = EstimateDamage(
                        snapshot.Card, modifiers, enemyCount, buffBudget, previewSpellCount, origin, extraCasts, snapshot.Target, snapshot);
                    var (blockPerCast, stepTotalBlock) = EstimateBlock(
                        snapshot.Card, modifiers, buffBudget, previewSpellCount);
                    total += stepTotal;
                    totalBlock += stepTotalBlock;

                    roundSteps.Add(new(
                        snapshot.Card, MagicWineFoxSpellPreviewKind.Cast, damage, hits, stepTotal, blockPerCast));

                    if (origin != null)
                        simulatedCasts[origin] = extraCasts + 1;

                    pending.Clear();
                    cast.Add(snapshot);
                    used += modifiers.BudgetCost;
                    modifiers.Reset();
                }

                if (roundSteps.Count > 0)
                    segments.Add(new(
                        MagicWineFoxSpellPreviewSegmentKind.Forward, roundSteps));
            }

            return new(segments, total, totalBlock);
        }

        /// <summary>
        ///     把法杖内每张卡的显示数值刷成计入法术修正符后的结果。
        ///     <para>
        ///         结果按 <see cref="MagicWineFoxSpellSlotPower.SpellPreviewVersion" /> 缓存：
        ///         本法术链推演代价不低，而它会被槽位悬停（<c>NSpellSlotBar.AttachHoverTip</c>）
        ///         高频触发，鼠标快速划过槽位时会连续重算导致卡顿。槽位内容不变时直接复用缓存。
        ///     </para>
        /// </summary>
        public static void RefreshWandCardValues(MagicWineFoxSpellSlotPower? power)
        {
            if (power == null)
                return;

            var version = power.SpellPreviewVersion;
            var signature = ComputeCombatPreviewSignature(power);
            var preview = power.CachedSpellPreviewSignature == signature ? power.CachedSpellPreview : null;

            if (preview == null)
            {
                preview = PreviewRelease(power);
                power.CacheSpellPreview(version, signature, preview);
            }

            var adjusted = new HashSet<CardModel>();
            var adjustedBlock = new HashSet<CardModel>();

            foreach (var segment in preview.Segments)
            {
                foreach (var step in segment.Steps)
                {
                    if (step.Card is not MagicWineFoxSpellCard spell)
                        continue;

                    if (step.Hits > 0 && adjusted.Add(step.Card))
                        spell.ApplyPreviewDamage(step.DamagePerHit);

                    if (step.BlockPerCast > 0m && spell.HasBlockVar && adjustedBlock.Add(step.Card))
                        spell.ApplyPreviewBlock(step.BlockPerCast);
                }
            }

            foreach (var slot in power.Slots)
            {
                if (slot?.Card is MagicWineFoxSpellCard spell && !adjusted.Contains(slot.Card))
                    spell.ClearPreviewDamage();
            }

            foreach (var slot in power.Slots)
            {
                if (slot?.Card is not MagicWineFoxSpellCard spell || !spell.HasBlockVar)
                    continue;

                if (adjustedBlock.Contains(slot.Card))
                    continue;

                if (spell.PreviewBlock > 0m)
                    spell.ApplyPreviewBlock(spell.PreviewBlock);
                else
                    spell.ClearPreviewBlock();
            }
        }

        private static (decimal FirstPerCast, decimal TotalBlock) EstimateBlock(
            CardModel card,
            MagicWineFoxSpellModifierState state,
            PreviewAttackBuffBudget budget,
            int spellCount)
        {
            if (card is not MagicWineFoxSpellCard spell)
                return (0m, 0m);

            if (!spell.DynamicVars.TryGetValue("Block", out _))
                return (0m, 0m);

            var baseBlock = spell.PreviewBlockFor(spellCount, state.WandModifierCount);
            if (baseBlock <= 0m)
                return (0m, 0m);

            var rawPerCast = Math.Max(
                0m,
                Math.Round(
                    (baseBlock + state.DamageBonus + state.BlockBonus) * state.DamageMultiplier,
                    0,
                    MidpointRounding.AwayFromZero));

            if (rawPerCast <= 0m)
                return (0m, 0m);

            var casts = Math.Max(0, state.CastCount);
            if (casts <= 0)
                return (0m, 0m);

            var combatState = card._owner?.Creature?.CombatState;
            var magicResolved = combatState != null
                ? MagicBlock.Resolve(card, rawPerCast)
                : rawPerCast;
            var isBlockCard = spell.GainsBlock || (spell.Enchantment?.GainsBlock ?? false);

            decimal firstPerCast = 0m;
            decimal totalBlock = 0m;

            for (var castIndex = 0; castIndex < casts; castIndex++)
            {
                var useStretch = isBlockCard && budget.StretchRemaining > 0;
                var useVambrace = isBlockCard && budget.VambraceRemaining > 0;

                var castBlock = combatState != null
                    ? ApplyCardBlockPreviewHooks(card, magicResolved, useStretch, useVambrace)
                    : magicResolved;

                if (castBlock > 0m)
                {
                    if (useStretch)
                        budget.StretchRemaining--;

                    if (useVambrace)
                        budget.VambraceRemaining--;
                }

                if (castIndex == 0)
                    firstPerCast = castBlock;

                totalBlock += castBlock;
            }

            return (firstPerCast, totalBlock);
        }

        internal static decimal ApplyCardBlockPreviewHooks(
            CardModel card,
            decimal block,
            bool allowStretch = true,
            bool allowVambrace = true)
        {
            if (block <= 0m)
                return 0m;

            var props = card.DynamicVars.TryGetValue("Block", out var blockVar) && blockVar is BlockVar bv
                ? bv.Props
                : ValueProp.Move;

            var owner = card._owner;
            var defender = owner?.Creature;
            var combatState = defender?.CombatState;

            if (owner == null || defender == null || combatState == null)
                return Math.Max(0m, block);

            var stretchOverride = allowStretch ? SpellBlockOverride.ForceAllow : SpellBlockOverride.ForceSuppress;
            var vambraceOverride = allowVambrace ? SpellBlockOverride.ForceAllow : SpellBlockOverride.ForceSuppress;

            using var blockScope = SpellBlockContext.Push(
                defender, card, true, stretchOverride, vambraceOverride);

            var modified = Hook.ModifyBlock(
                combatState,
                defender,
                block,
                props,
                card,
                null,
                out _);

            return Math.Max(0m, modified);
        }

        private static int ComputeCombatPreviewSignature(MagicWineFoxSpellSlotPower power)
        {
            var hash = new HashCode();
            hash.Add(power.SpellPreviewVersion);
            hash.Add(power.LethalityConsumedThisTurn);
            hash.Add(RuntimeHelpers.GetHashCode(power.ConsumedLethalityPlay));

            foreach (var slot in power.Slots)
            {
                hash.Add(slot?.PenNibArmed ?? false);
                hash.Add(slot?.MirrorExtraApplies ?? 0);
            }

            if (power.Owner is { } owner)
            {
                foreach (var p in owner.Powers)
                {
                    hash.Add(p.Id);
                    hash.Add(p.Amount);
                }

                if (owner.Player is { } player)
                {
                    foreach (var relic in player.Relics)
                    {
                        if (relic is PenNib penNib)
                            hash.Add(penNib.AttacksPlayed);
                        else if (relic is Vambrace vambrace)
                            hash.Add(vambrace.BlockGainedThisCombat);
                    }
                }

                if (owner.CombatState is { } combatState)
                {
                    var firstAttackPlay = SpellLethalityContext.GetFirstAttackPlayThisTurn(
                        combatState, owner.Player, out var attackPlayCount);
                    hash.Add(attackPlayCount);
                    hash.Add(RuntimeHelpers.GetHashCode(firstAttackPlay));

                    hash.Add(combatState.HittableEnemies.Count);
                    foreach (var enemy in combatState.HittableEnemies)
                    {
                        hash.Add(enemy.IsAlive);
                        foreach (var p in enemy.Powers)
                        {
                            hash.Add(p.Id);
                            hash.Add(p.Amount);
                        }
                    }
                }
            }

            return hash.ToHashCode();
        }

        private sealed class PreviewAttackBuffBudget
        {
            public int GigantificationRemaining { get; set; }
            public int VigorRemaining { get; set; }
            public int StretchRemaining { get; set; }
            public int VambraceRemaining { get; set; }
            public CardPlay? LethalityFirstAttackPlay { get; set; }
            public bool LethalityFreeAttackAvailable { get; set; }
            public HashSet<MagicWineFoxSpellSlotSnapshot> ConsumedPenNibSnapshots { get; } =
                new(ReferenceEqualityComparer.Instance);

            public static PreviewAttackBuffBudget FromOwner(Creature? owner, MagicWineFoxSpellSlotPower? slotPower)
            {
                if (owner == null)
                    return new PreviewAttackBuffBudget();

                CardPlay? lethalityFirstAttackPlay = null;
                var lethalityFreeAttackAvailable = false;

                if (owner.GetPowerAmount<LethalityPower>() > 0
                    && owner.CombatState is { } combatState
                    && owner.Player is { } player)
                {
                    var firstAttackPlay = SpellLethalityContext.GetFirstAttackPlayThisTurn(
                        combatState, player, out var attackCount);
                    if (attackCount > 0)
                    {
                        if (firstAttackPlay != null && slotPower?.HasConsumedLethalityPlay(firstAttackPlay) != true)
                            lethalityFirstAttackPlay = firstAttackPlay;
                    }
                    else if (slotPower?.LethalityConsumedThisTurn != true)
                    {
                        lethalityFreeAttackAvailable = true;
                    }
                }

                var vambraceAvailable = owner.Player?.Relics.OfType<Vambrace>()
                    .Any(relic => !relic.BlockGainedThisCombat) == true;

                return new PreviewAttackBuffBudget
                {
                    GigantificationRemaining = Math.Max(0, owner.GetPowerAmount<GigantificationPower>()),
                    VigorRemaining = owner.GetPowerAmount<VigorPower>() > 0 ? 1 : 0,
                    StretchRemaining = owner.GetPowerAmount<StretchPower>() > 0 ? 1 : 0,
                    VambraceRemaining = vambraceAvailable ? 1 : 0,
                    LethalityFirstAttackPlay = lethalityFirstAttackPlay,
                    LethalityFreeAttackAvailable = lethalityFreeAttackAvailable,
                };
            }
        }

        internal static decimal ApplyCardDamagePreviewHooks(
            CardModel card,
            decimal damage,
            Creature? target,
            bool allowGigantification = true,
            bool allowVigor = true,
            SpellLethalityOverride lethalityOverride = SpellLethalityOverride.None,
            SpellPenNibOverride penNibOverride = SpellPenNibOverride.None)
        {
            if (damage <= 0m)
                return 0m;

            var props = card.DynamicVars.TryGetValue("Damage", out var damageVar) && damageVar is DamageVar dv
                ? dv.Props
                : ValueProp.Move;

            var owner = card._owner;
            var dealer = owner?.Creature;
            var combatState = dealer?.CombatState;

            if (owner == null || dealer == null || combatState == null)
                return ApplyEnchantmentDamagePreview(card, damage, props);

            var effectiveTarget = props.HasFlag(ValueProp.IsAoe)
                || (card is MagicWineFoxSpellCard spell && spell.Traits.AreaOfEffect)
                ? null
                : target;

            GigantificationPower.Data? suppressedGigantification = null;
            AttackCommand? prevGigantificationCmd = null;
            VigorPower.Data? suppressedVigor = null;
            AttackCommand? prevVigorCmd = null;

            if (!allowGigantification && dealer.Powers.OfType<GigantificationPower>().FirstOrDefault() is { } gigantification)
            {
                suppressedGigantification = gigantification.GetInternalData<GigantificationPower.Data>();
                prevGigantificationCmd = suppressedGigantification.commandToModify;
                suppressedGigantification.commandToModify = SuppressedPreviewCommand;
            }

            if (!allowVigor && dealer.Powers.OfType<VigorPower>().FirstOrDefault() is { } vigor)
            {
                suppressedVigor = vigor.GetInternalData<VigorPower.Data>();
                prevVigorCmd = suppressedVigor.commandToModify;
                suppressedVigor.commandToModify = SuppressedPreviewCommand;
            }

            using var lethalityScope = lethalityOverride != SpellLethalityOverride.None
                ? SpellLethalityContext.Push(dealer, card, lethalityOverride)
                : default;

            using var penNibScope = penNibOverride != SpellPenNibOverride.None
                ? SpellPenNibContext.Push(dealer, card, penNibOverride)
                : default;

            try
            {
                var modified = Hook.ModifyDamage(
                    owner.RunState,
                    combatState,
                    effectiveTarget,
                    dealer,
                    damage,
                    props,
                    card,
                    null,
                    ModifyDamageHookType.All,
                    CardPreviewMode.Normal,
                    out _);

                if (effectiveTarget != null)
                {
                    var results = CreatureCmd.GetDamageResultsPreview(
                        owner.RunState,
                        combatState,
                        effectiveTarget,
                        modified,
                        props,
                        dealer,
                        card,
                        DamagePreviewTiming.Immediate);
                    modified = results.Sum(result => result.TotalDamage + result.OverkillDamage);
                }

                return Math.Max(0m, modified);
            }
            finally
            {
                if (suppressedGigantification != null)
                    suppressedGigantification.commandToModify = prevGigantificationCmd;

                if (suppressedVigor != null)
                    suppressedVigor.commandToModify = prevVigorCmd;
            }
        }

        internal static decimal ApplyEnchantmentDamagePreview(CardModel card, decimal damage, ValueProp props)
        {
            var enchantment = card.Enchantment;
            if (enchantment == null)
                return Math.Max(0m, damage);

            var modified = damage + enchantment.EnchantDamageAdditive(damage, props);
            modified *= enchantment.EnchantDamageMultiplicative(modified, props);
            return Math.Max(0m, modified);
        }

        private static (decimal FirstPerHit, int TotalHits, decimal TotalDamage) EstimateDamage(
            CardModel card,
            MagicWineFoxSpellModifierState state,
            int enemyCount,
            PreviewAttackBuffBudget budget,
            int spellCount = 0,
            CardModel? sourceCard = null,
            int extraCasts = 0,
            Creature? target = null,
            MagicWineFoxSpellSlotSnapshot? snapshot = null)
        {
            var sourcePlay = snapshot?.SourcePlay;
            if (card is SummonBoulder)
            {
                var rockCasts = Math.Max(0, state.CastCount);
                if (rockCasts > 0)
                {
                    budget.GigantificationRemaining = Math.Max(0, budget.GigantificationRemaining - rockCasts);
                    budget.VigorRemaining = 0;
                    budget.LethalityFreeAttackAvailable = false;
                }

                return (0m, 0, 0m);
            }

            if (card is NuclearWeapon && state.CurrentX <= 0)
                return (0m, 0, 0m);

            var baseDamage = card is MagicWineFoxSpellCard spell
                ? spell.PreviewDamageFor(sourceCard, extraCasts) + spell.PreviewExtraDamage(spellCount)
                : 0m;
            if (baseDamage <= 0m)
                return (0m, 0, 0m);

            var rawPerHit = Math.Max(
                0m,
                Math.Round(
                    (baseDamage + state.DamageBonus) * state.DamageMultiplier,
                    0,
                    MidpointRounding.AwayFromZero));

            var traits = card is MagicWineFoxSpellCard spellTraits ? spellTraits.Traits : SpellTraits.Default;
            var strikeMultiplier = traits.AcceptsExtraStrikes
                ? 1 + Math.Max(0, state.ExtraDamageStrikes)
                : 1;

            var hitsPerCast = Math.Max(0, traits.HitCount) * strikeMultiplier;
            var isAoe = state.TargetsAllEnemies || traits.AreaOfEffect;
            var effectiveHitsPerCast = isAoe ? hitsPerCast * enemyCount : hitsPerCast;
            var casts = Math.Max(0, state.CastCount);

            if (effectiveHitsPerCast <= 0 || casts <= 0)
                return (0m, 0, 0m);

            var combatState = card._owner?.Creature?.CombatState;
            var previewTarget = combatState != null
                ? target is { IsAlive: true } ? target : combatState.HittableEnemies.FirstOrDefault()
                : null;
            var magicResolved = combatState != null
                ? MagicDamage.Resolve(card, rawPerHit, previewTarget)
                : rawPerHit;
            var hookTarget = isAoe ? null : previewTarget;
            var isAttackCard = card.Type == CardType.Attack;
            var spreadRatio = state.TargetsAllEnemies && state.OthersDamageRatio > 0m && enemyCount > 1
                ? (1m + (enemyCount - 1) * state.OthersDamageRatio) / enemyCount
                : 1m;

            decimal firstPerHit = 0m;
            decimal totalDamage = 0m;

            for (var castIndex = 0; castIndex < casts; castIndex++)
            {
                var useGigantification = isAttackCard && budget.GigantificationRemaining > 0;
                var useVigor = budget.VigorRemaining > 0;
                var useLethality = isAttackCard
                    && ((budget.LethalityFirstAttackPlay != null
                         && ReferenceEquals(sourcePlay, budget.LethalityFirstAttackPlay))
                        || budget.LethalityFreeAttackAvailable);
                var lethalityOverride = isAttackCard
                    ? useLethality ? SpellLethalityOverride.ForceAllow : SpellLethalityOverride.ForceSuppress
                    : SpellLethalityOverride.None;
                var usePenNib = isAttackCard
                    && snapshot is { PenNibArmed: true }
                    && !budget.ConsumedPenNibSnapshots.Contains(snapshot);
                var penNibOverride = isAttackCard
                    ? usePenNib ? SpellPenNibOverride.ForceAllow : SpellPenNibOverride.ForceSuppress
                    : SpellPenNibOverride.None;

                decimal castPerHit;
                if (combatState != null)
                {
                    castPerHit = ApplyCardDamagePreviewHooks(
                        card, magicResolved, hookTarget, useGigantification, useVigor, lethalityOverride, penNibOverride);
                }
                else if (card.Enchantment != null)
                {
                    var props = card.DynamicVars.TryGetValue("Damage", out var damageVar) && damageVar is DamageVar dv
                        ? dv.Props
                        : ValueProp.Move;
                    castPerHit = ApplyEnchantmentDamagePreview(card, magicResolved, props);
                }
                else
                {
                    castPerHit = magicResolved;
                }

                if (spreadRatio != 1m)
                    castPerHit = Math.Round(castPerHit * spreadRatio, 0, MidpointRounding.AwayFromZero);

                if (useGigantification)
                    budget.GigantificationRemaining--;

                if (useVigor)
                    budget.VigorRemaining--;

                if (useLethality)
                {
                    budget.LethalityFirstAttackPlay = null;
                    budget.LethalityFreeAttackAvailable = false;
                }

                if (usePenNib && snapshot != null)
                    budget.ConsumedPenNibSnapshots.Add(snapshot);

                if (castIndex == 0)
                    firstPerHit = castPerHit;

                totalDamage += castPerHit * effectiveHitsPerCast;
            }

            return (firstPerHit, effectiveHitsPerCast * casts, totalDamage);
        }

        private static async Task CastSpellEntry(
            PlayerChoiceContext choiceContext,
            Player owner,
            CardModel? sourceCard,
            Creature? fallbackTarget,
            MagicWineFoxSpellSlotSnapshot snapshot,
            MagicWineFoxSpellModifierState state,
            bool isTurnEnd = false)
        {
            if (snapshot.Card is not IMagicWineFoxSpellCard spellCard)
                return;

            if (owner is not { } casterPlayer)
                return;

            var forced = state.ForcedTarget is { IsAlive: true } forcedAlive ? forcedAlive : null;
            var target = forced ?? ResolveTarget(snapshot.Target, fallbackTarget);

            if (owner?.Creature is { } caster && target == caster)
                target = null;

            if (target == null)
            {
                var traits = (snapshot.Card as MagicWineFoxSpellCard)?.Traits ?? SpellTraits.Default;

                if (!traits.TargetSelf)
                    target = owner?.Creature?.CombatState?.HittableEnemies.FirstOrDefault();
            }

            if (owner?.Creature is not { } casterCreature)
                return;

            var chaosTraits = (snapshot.Card as MagicWineFoxSpellCard)?.Traits ?? SpellTraits.Default;

            if (casterCreature.Powers.OfType<SourceOfChaosPower>().Any() &&
                chaosTraits.AttackSpell &&
                !chaosTraits.TargetSelf &&
                !chaosTraits.SupportSpell &&
                !chaosTraits.AreaOfEffect)
                state.MarkRandomTargets();

            var context = new MagicWineFoxSpellCastContext(
                choiceContext,
                owner,
                target,
                snapshot.Card,
                sourceCard,
                state,
                snapshot.SourcePlay,
                snapshot.SourceCard)
            {
                IsTurnEnd = isTurnEnd
            };

            SpellCastTrace.Step(
                $"cast {SpellCastTrace.Name(snapshot)} casts={state.CastCount} " +
                $"has_target={(target != null)} affected={state.AffectedByModifier}");
            var casts = state.CastCount;

            var listeners = state.CastListeners
                .OrderBy(listener => listener.Order)
                .ToList();

            SpellPlayParticipants.Begin();
            try
            {
                for (var i = 0; i < casts; i++)
                {
                    var castContext = context;

                    var frame = new MagicWineFoxSpellCastFrame(castContext, snapshot, state)
                    {
                        CastCount = casts,
                        CastIndex = i,
                    };

                    await InvokeCastListenersAsync(listeners, SpellCastStage.BeforeCast, frame);


                    SpellHitCounter.Begin(snapshot.Card, sourceCard ?? snapshot.SourceCard, owner?.Creature);

                    var slotPower = GetPower(casterPlayer);
                    var isAttackSpellCard = snapshot.Card.Type == CardType.Attack;
                    var isBlockSpellCard = snapshot.Card.GainsBlock || (snapshot.Card.Enchantment?.GainsBlock ?? false);
                    var primaryLethalityMode = SpellLethalityOverride.None;
                    var primaryPenNibMode = isAttackSpellCard
                        ? snapshot.PenNibArmed ? SpellPenNibOverride.ForceAllow : SpellPenNibOverride.ForceSuppress
                        : SpellPenNibOverride.None;
                    var primaryBlockMode = isBlockSpellCard
                        ? SpellBlockOverride.ForceAllow
                        : SpellBlockOverride.None;
                    CardPlay? firstAttackPlay = null;

                    if (isAttackSpellCard)
                    {
                        firstAttackPlay = SpellLethalityContext.GetFirstAttackPlayThisTurn(
                            casterCreature.CombatState, casterPlayer, out var attackCount);
                        if (attackCount > 0)
                        {
                            primaryLethalityMode = snapshot.SourcePlay != null
                                && ReferenceEquals(snapshot.SourcePlay, firstAttackPlay)
                                && slotPower?.HasConsumedLethalityPlay(firstAttackPlay) != true
                                    ? SpellLethalityOverride.ForceAllow
                                    : SpellLethalityOverride.ForceSuppress;
                        }
                        else
                        {
                            primaryLethalityMode = slotPower?.LethalityConsumedThisTurn != true
                                ? SpellLethalityOverride.ForceAllow
                                : SpellLethalityOverride.ForceSuppress;
                        }
                    }

                    SpellBlockScopeState? primaryBlockState;
                    using (SpellLethalityContext.Push(casterCreature, snapshot.Card, primaryLethalityMode))
                    using (SpellPenNibContext.Push(casterCreature, snapshot.Card, primaryPenNibMode))
                    using (var blockScope = SpellBlockContext.Push(
                        casterCreature, snapshot.Card, false, primaryBlockMode, primaryBlockMode))
                    {
                        primaryBlockState = blockScope.State;
                        await spellCard.CastAsSpell(castContext);
                    }

                    if (primaryLethalityMode == SpellLethalityOverride.ForceAllow
                        && (snapshot.Card is not NuclearWeapon || state.CurrentX > 0))
                        slotPower?.MarkLethalityConsumed(firstAttackPlay ?? snapshot.SourcePlay);

                    if (primaryPenNibMode == SpellPenNibOverride.ForceAllow
                        && (snapshot.Card is not NuclearWeapon || state.CurrentX > 0))
                    {
                        snapshot.PenNibArmed = false;
                        casterPlayer.Relics.OfType<PenNib>().FirstOrDefault()?.Flash();
                    }

                    if (primaryBlockState?.TriggeredVambrace is { } triggeredVambrace)
                    {
                        triggeredVambrace.BlockGainedThisCombat = true;
                        triggeredVambrace.Status = RelicStatus.Normal;
                    }

                    if (primaryBlockState?.AppliedStretchPower is { } appliedStretch
                        && primaryBlockState.AppliedStretchAmount > 0)
                    {
                        appliedStretch.Flash();
                        var stretchData = appliedStretch.GetInternalData<StretchPower.Data>();
                        if (stretchData.cardPlay != null)
                            stretchData.amountWhenCardStarted = Math.Max(
                                0,
                                stretchData.amountWhenCardStarted - primaryBlockState.AppliedStretchAmount);

                        await PowerCmd.ModifyAmount(
                            choiceContext,
                            appliedStretch,
                            -primaryBlockState.AppliedStretchAmount,
                            null,
                            null);
                    }

                    if (state.SecondaryCastRatio > 0m && owner is { } secondaryOwner &&
                        owner.Creature?.CombatState is { } secondaryState)
                    {
                        var secondary = PickRandomEnemy(secondaryState, castContext.Target);

                        if (secondary != null)
                        {
                            var secondaryContext = new MagicWineFoxSpellCastContext(
                                choiceContext,
                                secondaryOwner,
                                secondary,
                                snapshot.Card,
                                sourceCard,
                                state,
                                snapshot.SourcePlay,
                                snapshot.SourceCard)
                            {
                                DamageScale = state.SecondaryCastRatio,
                                IsTurnEnd = isTurnEnd
                            };

                            var secondaryLethalityMode = isAttackSpellCard
                                ? SpellLethalityOverride.ForceSuppress
                                : SpellLethalityOverride.None;
                            var secondaryPenNibMode = isAttackSpellCard
                                ? SpellPenNibOverride.ForceSuppress
                                : SpellPenNibOverride.None;
                            var secondaryBlockMode = isBlockSpellCard
                                ? SpellBlockOverride.ForceSuppress
                                : SpellBlockOverride.None;

                            using (SpellLethalityContext.Push(casterCreature, snapshot.Card, secondaryLethalityMode))
                            using (SpellPenNibContext.Push(casterCreature, snapshot.Card, secondaryPenNibMode))
                            using (SpellBlockContext.Push(
                                casterCreature, snapshot.Card, false, secondaryBlockMode, secondaryBlockMode))
                                await spellCard.CastAsSpell(secondaryContext);
                        }
                    }

                    var hitCounts = SpellHitCounter.End();

                    var attacked = snapshot.Card is MagicWineFoxSpellCard { Traits.AttackSpell: true }
                        ? ResolveAttackedEnemies(castContext, hitCounts).ToList()
                        : [];

                    frame.HitCounts = hitCounts;
                    frame.AttackedEnemies = attacked;
                    await InvokeCastListenersAsync(listeners, SpellCastStage.AfterCast, frame);

                    if (snapshot.Card is not MagicWineFoxSpellCard { Traits.CountsAsCast: false })
                        GetPower(casterPlayer)?.IncrementSpellsCast();

                    await NotifyReleaseObserversAsync(casterPlayer, frame, false);

                    if (state.DrawCount > 0m)
                        await DrawForSpellRelease(choiceContext, casterPlayer, state.DrawCount, isTurnEnd, snapshot.Card);
                }
            }
            finally
            {
                await SpellPlayParticipants.FinishAsync(choiceContext, snapshot.SourcePlay);
            }

            SpellCastTrace.Step($"cast done {SpellCastTrace.Name(snapshot)}");

            var endFrame = new MagicWineFoxSpellCastFrame(context, snapshot, state)
            {
                CastCount = casts,
                CastIndex = casts - 1,
            };

            await InvokeCastListenersAsync(listeners, SpellCastStage.AfterAllCasts, endFrame);
            await InvokeCastListenersAsync(listeners, SpellCastStage.AfterRelease, endFrame);
            await NotifyReleaseObserversAsync(owner, endFrame, true);
        }

        /// <summary>
        ///     通知场上常驻的旁听者。它们不参与修正链排序，出错只记录日志。
        /// </summary>
        private static async Task NotifyReleaseObserversAsync(
            Player? player,
            MagicWineFoxSpellCastFrame frame,
            bool afterRelease)
        {
            if (player?.Creature is not { } creature)
                return;

            foreach (var observer in creature.Powers.OfType<IMagicWineFoxSpellReleaseObserver>().ToList())
                try
                {
                    if (afterRelease)
                        await observer.AfterSpellReleaseAsync(frame);
                    else
                        await observer.AfterSpellCastAsync(frame);
                }
                catch (Exception exception)
                {
                    Main.Logger.Error(
                        $"[SpellCast] {observer.GetType().Name} 旁听阶段出错：{exception}");
                }
        }

        /// <summary>
        ///     按 Order 顺序把一次施放推进到指定时机。单个监听器出错只记录日志，不打断整次释放。
        /// </summary>
        private static async Task InvokeCastListenersAsync(
            IReadOnlyList<IMagicWineFoxSpellCastListener> listeners,
            SpellCastStage stage,
            MagicWineFoxSpellCastFrame frame)
        {
            foreach (var listener in listeners)
            {
                try
                {
                    await listener.OnSpellCastAsync(stage, frame);
                }
                catch (Exception exception)
                {
                    Main.Logger.Error($"[SpellCast] {listener.GetType().Name} 在 {stage} 阶段出错：{exception}");
                }
            }
        }

        /// <summary>
        ///     记录敌人当前身上的负面效果层数，供「负面效果翻倍」类修正符在法术结算后补差。
        /// </summary>
        internal static Dictionary<Creature, Dictionary<PowerModel, int>> SnapshotDebuffs(
            ICombatState combatState)
        {
            var result = new Dictionary<Creature, Dictionary<PowerModel, int>>();

            foreach (var enemy in combatState.HittableEnemies)
                result[enemy] = enemy.Powers
                    .Where(power => power.Type == PowerType.Debuff)
                    .ToDictionary(power => power, power => power.Amount);

            return result;
        }

        /// <summary>
        ///     把法术新施加的负面效果层数按倍率补足差额。
        /// </summary>
        internal static async Task AmplifyNewDebuffs(
            PlayerChoiceContext choiceContext,
            Creature applier,
            Dictionary<Creature, Dictionary<PowerModel, int>> before,
            decimal extraLayers,
            CardModel? sourceCard)
        {
            if (extraLayers <= 0m)
                return;

            foreach (var (enemy, snapshot) in before)
            {
                if (!enemy.IsAlive)
                    continue;

                foreach (var power in enemy.Powers.Where(entry => entry.Type == PowerType.Debuff).ToList())
                {
                    var previous = snapshot.TryGetValue(power, out var amount) ? amount : 0m;
                    var delta = power.Amount - previous;

                    if (delta <= 0m)
                        continue;

                    await PowerCmd.Apply(
                        choiceContext,
                        power,
                        enemy,
                        extraLayers,
                        applier,
                        sourceCard);
                }
            }
        }

        /// <summary>
        ///     把本次法术造成的伤害按比例转为灼烧/中毒层数。
        /// </summary>
        internal static async Task ApplyDamageTrailDebuffs(
            PlayerChoiceContext choiceContext,
            Creature caster,
            Dictionary<Creature, int> tracked,
            MagicWineFoxSpellModifierState state,
            CardModel? sourceCard)
        {
            if (state.DamageToBurnRatio <= 0m && state.DamageToPoisonRatio <= 0m)
                return;

            foreach (var (enemy, hpBefore) in tracked)
            {
                if (!enemy.IsAlive)
                    continue;

                var dealt = Math.Max(0, hpBefore - enemy.CurrentHp);

                if (dealt <= 0)
                    continue;

                if (state.DamageToBurnRatio > 0m)
                {
                    var burn = Math.Floor(dealt * state.DamageToBurnRatio);

                    if (burn > 0m)
                        await PowerCmd.Apply<BurningPower>(
                            choiceContext,
                            enemy,
                            burn,
                            caster,
                            sourceCard);
                }

                if (state.DamageToPoisonRatio > 0m)
                {
                    var poison = Math.Floor(dealt * state.DamageToPoisonRatio);

                    if (poison > 0m)
                        await PowerCmd.Apply<PoisonPower>(
                            choiceContext,
                            enemy,
                            poison,
                            caster,
                            sourceCard);
                }
            }
        }

        /// <summary>
        ///     倒序重放用的累积器：只继承整轮保留的字段，一次性修正一律不带。
        ///     <para>
        ///         修正符是打完一张法术就消费掉的，所以重放时若复用当次快照，
        ///         等于让已被消费的修正再生效一次（双重释放会多放一遍、四重散射会多打一套）。
        ///     </para>
        /// </summary>
        private static MagicWineFoxSpellModifierState CreateReplayState(MagicWineFoxSpellModifierState source)
        {
            var state = new MagicWineFoxSpellModifierState();
            state.SetWandModifierCount(source.WandModifierCount);
            state.SetWandSpellCount(source.WandSpellCount);

            if (source.WandModifierApplied)
                state.MarkWandModifierApplied();

            if (source.ForcedTarget != null)
                state.MarkForcedTarget(source.ForcedTarget);

            if (source.ExtraRounds > 0)
                state.AddExtraRounds(source.ExtraRounds);

            if (source.DrawCount > 0m)
                state.MarkDrawPerSpell(source.DrawCount, source.DrawForModifierEntries);

            return state;
        }

        private static Dictionary<int, List<MagicWineFoxSpellSlotSnapshot>> CollectLookBehindModifiers(
            IReadOnlyList<MagicWineFoxSpellSlotSnapshot> spells)
        {
            var result = new Dictionary<int, List<MagicWineFoxSpellSlotSnapshot>>();

            for (var i = 0; i < spells.Count; i++)
            {
                if (spells[i].Card is not IMagicWineFoxSpellLookBehindModifierCard)
                    continue;

                for (var j = i - 1; j >= 0; j--)
                {
                    if (spells[j].Card is not IMagicWineFoxSpellCard)
                        continue;

                    if (!result.TryGetValue(j, out var list))
                        result[j] = list = [];

                    list.Add(spells[i]);
                    break;
                }
            }

            return result;
        }

        private static Creature? PickRandomEnemy(ICombatState combatState, Creature? exclude = null)
        {
            var enemies = exclude == null
                ? combatState.HittableEnemies
                : combatState.HittableEnemies.Where(enemy => enemy != exclude).ToList();

            if (enemies.Count == 0)
                return null;

            return combatState.RunState.Rng.CombatTargets.NextItem(enemies);
        }

        private static IEnumerable<Creature> ResolveAttackedEnemies(
            MagicWineFoxSpellCastContext context,
            Dictionary<Creature, int> hitCounts)
        {
            if (hitCounts.Count > 0)
            {
                var hitEnemies = hitCounts.Keys.Where(enemy => enemy.IsEnemy).ToList();
                if (hitEnemies.Count > 0)
                    return hitEnemies;
            }

            if (context.TargetsAllEnemies)
                return context.Owner?.Creature?.CombatState?.HittableEnemies ?? [];

            return context.Target is { IsAlive: true } target ? [target] : [];
        }

        private static Creature? ResolveTarget(Creature? stored, Creature? fallback)
        {
            if (stored?.IsAlive == true) return stored;
            if (fallback?.IsAlive == true) return fallback;
            return null;
        }
    }
}
