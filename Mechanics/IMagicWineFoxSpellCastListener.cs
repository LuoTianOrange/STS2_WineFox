namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     修正符在施放过程中执行自己那部分效果的入口。监听器由卡牌的 ApplyModifier 注册，
    ///     生命周期与这次施放一致：施放结束（状态 Reset）即失效。
    /// </summary>
    public interface IMagicWineFoxSpellCastListener
    {
        /// <summary>数值越小越先执行，取值见 <see cref="SpellCastOrder" />。</summary>
        int Order { get; }

        bool AllowMultiple => false;

        Task OnSpellCastAsync(SpellCastStage stage, MagicWineFoxSpellCastFrame frame);
    }
}
