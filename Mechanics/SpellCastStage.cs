namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     一次法术施放中可以被修正符接管的时机。由远及近：BeforeCast 与 AfterCast 每次施放各触发一次，
    ///     AfterAllCasts 在一张法术的全部次数打完后触发，AfterRelease 在一次释放彻底结束时触发。
    /// </summary>
    public enum SpellCastStage
    {
        BeforeCast,
        AfterCast,
        AfterAllCasts,
        AfterRelease,
    }
}
