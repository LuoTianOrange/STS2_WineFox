namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     法术被释放时被动响应，不参与修正链的排序。
    /// </summary>
    public interface IMagicWineFoxSpellReleaseObserver
    {
        /// <summary>单次施放结束、命中结果已确定后调用。</summary>
        Task AfterSpellCastAsync(MagicWineFoxSpellCastFrame frame)
        {
            return Task.CompletedTask;
        }

        /// <summary>一次释放的全部施放结束后调用。</summary>
        Task AfterSpellReleaseAsync(MagicWineFoxSpellCastFrame frame)
        {
            return Task.CompletedTask;
        }
    }
}
