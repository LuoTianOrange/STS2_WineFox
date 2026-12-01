using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     一次施放的现场数据。施放开始前创建，随施放推进逐步填充，
    ///     监听器只读取这里的内容，不再回读命令内部的临时变量。
    /// </summary>
    public class MagicWineFoxSpellCastFrame(
        MagicWineFoxSpellCastContext context,
        MagicWineFoxSpellSlotSnapshot snapshot,
        MagicWineFoxSpellModifierState state)
    {
        public MagicWineFoxSpellCastContext Context { get; } = context;

        public MagicWineFoxSpellSlotSnapshot Snapshot { get; } = snapshot;

        public MagicWineFoxSpellModifierState State { get; } = state;

        public int CastCount { get; init; }

        public int CastIndex { get; init; }

        public bool IsSecondary { get; init; }

        /// <summary>本张法术对每个敌人的命中次数，AfterCast 阶段之后才有值。</summary>
        public Dictionary<Creature, int> HitCounts { get; set; } = [];

        /// <summary>本张法术真的打到过的敌人，按声明判定得出。</summary>
        public IReadOnlyList<Creature> AttackedEnemies { get; set; } = [];

        /// <summary>施放前敌人的负面效果层数，供「负面效果翻倍」类修正补差。</summary>
        public Dictionary<Creature, Dictionary<PowerModel, int>>? DebuffsBefore { get; set; }

        /// <summary>施放前敌人的生命值，供「伤害转化」类修正算本次造成的伤害。</summary>
        public Dictionary<Creature, int>? HpBefore { get; set; }
    }
}
