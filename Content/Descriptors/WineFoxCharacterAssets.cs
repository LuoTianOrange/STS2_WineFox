using Godot;
using STS2RitsuLib.Scaffolding.Characters;
using STS2RitsuLib.Scaffolding.Content;

namespace STS2_WineFox.Content.Descriptors
{
    internal static class WineFoxCharacterAssets
    {
        private static readonly CharacterAssetProfile BaseProfile = CharacterAssetProfiles.Ironclad();

        /// <summary>普通酒狐（WineFox）档案。</summary>
        internal static CharacterAssetProfile Profile { get; } = CreateProfile(
            Const.Paths.CharacterSelectBgScene,
            Const.Paths.CharacterSelectIcon,
            Const.Paths.CharacterSelectLockedIcon,
            Const.Paths.CharacterIcon,
            Const.Paths.CharacterIconOutline,
            Const.Paths.CharacterIconScene);

        /// <summary>魔法酒狐（MagicWineFox）档案。</summary>
        internal static CharacterAssetProfile MagicProfile { get; } = CreateProfile(
            Const.Paths.MagicWineFoxSelectBgScene,
            Const.Paths.MagicWineFoxSelectIcon,
            Const.Paths.MagicWineFoxSelectLockedIcon,
            Const.Paths.MagicWineFoxIcon,
            Const.Paths.MagicWineFoxIconOutline,
            Const.Paths.MagicWineFoxIconScene,
            Const.Paths.MagicCustomEnergyCounterPath,
            Const.Paths.MagicCharacterVisualsScene);

        /// <summary>
        ///     创建角色档案。
        /// </summary>
        /// <param name="characterSelectBgPath">角色选择界面背景场景。</param>
        /// <param name="characterSelectIconPath">角色选择界面立绘/图标。</param>
        /// <param name="characterSelectLockedIconPath">未解锁时的选择界面图标。</param>
        /// <param name="characterIconPath">角色头像（地图/队伍等处使用）。</param>
        /// <param name="characterIconOutlinePath">角色头像描边。</param>
        /// <param name="characterIconScenePath">角色头像场景（图标 + 描边的组合场景）。</param>
        private static CharacterAssetProfile CreateProfile(
            string characterSelectBgPath,
            string characterSelectIconPath,
            string characterSelectLockedIconPath,
            string characterIconPath,
            string characterIconOutlinePath,
            string characterIconScenePath,
            string? energyCounterPath = null,
            string? visualsPath = null)
        {
            return BaseProfile
                .WithScenes(BaseProfile.Scenes! with
                {
                    VisualsPath = visualsPath ?? Const.Paths.CharacterVisualsScene,
                    EnergyCounterPath = energyCounterPath ?? Const.Paths.CustomEnergyCounterPath,
                    RestSiteAnimPath = Const.Paths.CharacterRestSiteAnimScene,
                    MerchantAnimPath = Const.Paths.CharacterMerchantAnimScene,
                })
                .WithUi(new(
                    characterIconPath,
                    characterIconOutlinePath,
                    characterIconScenePath,
                    characterSelectBgPath,
                    characterSelectIconPath,
                    characterSelectLockedIconPath,
                    Const.Paths.DefaultTransitionMaterial,
                    Const.Paths.MapMarker))
                .WithMultiplayer(new(
                    Const.Paths.ArmPointingTexturePath,
                    Const.Paths.ArmRockTexturePath,
                    Const.Paths.ArmPaperTexturePath,
                    Const.Paths.ArmScissorsTexturePath
                ))
                .WithVfx(new(
                    Const.Paths.DefaultTrailScene,
                    new(
                        new Color(0.9529412f, 0.5294118f, 0.7607843f, 0.55f),
                        82f,
                        new Color(1f, 0.8666667f, 0.9372549f, 0.8f),
                        42f,
                        new Color(1f, 0.7529412f, 0.8901961f, 0.85f),
                        new Color(1f, 0.9333333f, 0.9686275f, 0.95f),
                        new Color(1f, 0.7411765f, 0.8901961f, 0.55f),
                        new Vector2(1.05f, 1.0f),
                        new Color(1f, 0.9568627f, 0.9843137f, 0.9f),
                        new Vector2(0.82f, 0.82f))))
                .WithAudio(new(
                    Const.Audio.CharacterSelect,
                    Const.Audio.CharacterTransition,
                    Const.Audio.Attack,
                    Const.Audio.Cast,
                    Const.Audio.Death))
                .WithVanillaRelicVisualOverrides(
                [
                    new("YUMMY_COOKIE", new RelicAssetProfile(Const.Paths.Cookie, null, Const.Paths.Cookie)),
                ]);
        }
    }
}
