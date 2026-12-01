using STS2_WineFox.Settings;

namespace STS2_WineFox.Mechanics
{
    /// <summary>
    ///     法术施放轨迹日志。默认关闭，在设置页打开，或用环境变量 STS2_WINEFOX_CAST_TRACE 临时开启。
    /// </summary>
    internal static class SpellCastTrace
    {
        private static readonly bool EnabledByEnvironment =
            !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("STS2_WINEFOX_CAST_TRACE"));

        internal static bool Enabled
        {
            get
            {
                if (EnabledByEnvironment)
                    return true;

                try
                {
                    return WineFoxModSettingsStore.CastTraceEnabled;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        internal static void Step(string message)
        {
            if (!Enabled)
                return;

            try
            {
                Main.Logger.Info($"[CastTrace] {message}");
            }
            catch (Exception)
            {
                // 日志失败不影响结算
            }
        }

        internal static string Name(MagicWineFoxSpellSlotSnapshot? snapshot)
        {
            return snapshot?.Card?.Id.Entry ?? "none";
        }
    }
}
