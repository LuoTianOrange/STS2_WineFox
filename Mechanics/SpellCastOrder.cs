namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     监听器的固定执行顺序。同一时机内按 Order 升序执行，同序按注册先后。
    /// </summary>
    public static class SpellCastOrder
    {
        public const int DamageTrail = 100;
        public const int Guard = 200;
        public const int StrengthDown = 300;
        public const int DebuffAmplify = 400;
        public const int Summon = 500;
        public const int Cleanup = 900;
    }
}
