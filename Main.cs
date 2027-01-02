using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Modding;
using STS2_WineFox.Character;
using STS2_WineFox.Combat;
using STS2_WineFox.Commands;
using STS2_WineFox.Mechanics;
using STS2_WineFox.Network;
using STS2_WineFox.Patches;
using STS2_WineFox.Rewards;
using STS2_WineFox.Settings;
using STS2_WineFox.Telemetry;
using STS2_WineFox.Utils;
using STS2RitsuLib;
using STS2RitsuLib.Audio;
using STS2RitsuLib.Content;
using STS2RitsuLib.Interop;
using STS2RitsuLib.Patching.Core;
using STS2RitsuLib.Unlocks;
using Logger = MegaCrit.Sts2.Core.Logging.Logger;

namespace STS2_WineFox
{
    [ModInitializer(nameof(Initialize))]
    public static class Main
    {
        public static readonly Logger Logger = RitsuLibFramework.CreateLogger(Const.ModId);

        private static ModPatcher? _runtimePatcher;
        private static ModPatcher? _deferredRuntimePatcher;
        private static bool _deferredRuntimePatchesApplied;

        public static bool IsModActive { get; private set; }

        public static void Initialize()
        {
            if (IsModActive)
            {
                Logger.Debug("Mod already initialized, skipping duplicate initialization.");
                return;
            }

            Logger.Info($"Mod ID: {Const.ModId}");
            Logger.Info($"Version: {Const.Version}");
            Logger.Info("Initializing mod...");

            try
            {
                if (Const.IgnoreEpochRequirements)
                    ModUnlockRegistry.SetEpochRequirementsIgnoredForMod(Const.ModId);

                var assembly = Assembly.GetExecutingAssembly();
                RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);
                WineFoxFoodPotionRewardPatch.InitializeSavedData();
                MagicWineFoxSpellCmd.InitializeSavedData();
                PotionCardReward.InitializeRegistration();
                SpellSlotCombatSetup.Initialize();
                RitsuLibFramework.RegisterModelCapability<SpellAttributeTipCapability>(Const.ModId);
                if (!EnsureRequiredRuntimePatches())
                    return;

                WineFoxModSettingsStore.Initialize();
                WineFoxRuntimeSettings.Initialize();
                WineFoxStandeeSync.Initialize();
                WineFoxModSettingsPage.Register();
                WineFoxCardArtSettingsPage.Register();

                FmodStudioDeferredBankRegistration.RegisterBank(Const.Paths.WineFoxBank);
                FmodStudioDeferredBankRegistration.RegisterStudioGuidMappings(Const.Paths.WineFoxGuidsFile);

                var magicWineFoxPublicEntry =
                    ModContentRegistry.GetFixedPublicEntry(Const.ModId, typeof(MagicWineFox));
                RitsuLibFramework.GetContentRegistry(Const.ModId)
                    .RegisterCardLibraryCompendiumSharedPoolFilter<MagicWineFoxSpellModifierCardPool>(
                        "magic_winefox_spell_modifier",
                        Const.Paths.SpellModifierBookIcon,
                        [
                            new()
                            {
                                ModCharacterModelIdEntry = magicWineFoxPublicEntry,
                                Relation = CardLibraryCompendiumFilterInsertRelation.After,
                            },
                        ]);

                var wineFoxPublicEntry = ModContentRegistry.GetFixedPublicEntry(Const.ModId, typeof(WineFox));
                RitsuLibFramework.GetContentRegistry(Const.ModId)
                    .RegisterCardLibraryCompendiumSharedPoolFilter<WineFoxCraftingCardPool>(
                        "winefox_crafting",
                        Const.Paths.CraftingCodexTopBarButtonIcon,
                        [
                            new()
                            {
                                ModCharacterModelIdEntry = wineFoxPublicEntry,
                                Relation = CardLibraryCompendiumFilterInsertRelation.After,
                            },
                        ]);
                ModTypeDiscoveryHub.RegisterModAssembly(Const.ModId, assembly);
                MaterialPowerRegistry.RegisterWineFoxDefaults();
                WineFoxTelemetryBootstrap.Initialize();
                VFXCache.LoadScenes();
                IsModActive = true;
                Logger.Info("Mod initialization complete - Mod is now ACTIVE");
            }
            catch (Exception ex)
            {
                Logger.Error($"Mod initialization failed with exception: {ex.Message}");
                Logger.Error($"Stack trace: {ex.StackTrace}");
                IsModActive = false;
            }
        }

        private static bool EnsureRequiredRuntimePatches()
        {
            _runtimePatcher ??= CreateRuntimePatcher();
            return RitsuLibFramework.ApplyRequiredPatcher(
                _runtimePatcher,
                DisableModOnRequiredPatcherFailure,
                "WineFox required runtime patches failed; mod initialization aborted.");
        }

        private static ModPatcher CreateRuntimePatcher()
        {
            var patcher = RitsuLibFramework.CreatePatcher(Const.ModId, "runtime-effects", "runtime effects");
            if (!IsAndroid())
                patcher.RegisterPatch<WineFoxCreatureLoseHpFlashPatch>();
            else
                Logger.Warn(
                    "[WineFoxVfx] Skipping LoseHpInternal flash patch on Android; hit-trigger flash remains available.");
            patcher.RegisterPatch<WineFoxCreatureHitTriggerFlashPatch>();
            patcher.RegisterPatch<WineFoxStandeeDeathPortraitPatch>();
            patcher.RegisterPatch<WineFoxStandeeRevivePortraitPatch>();
            patcher.RegisterPatch<WineFoxCreatureDeathSmokePlaceholderPatch>();
            patcher.RegisterPatch<WineFoxLocManagerInitializedPatch>();
            WineFoxMultiplayerSettingsSyncPatches.AddTo(patcher);
            patcher.RegisterPatch<WineFoxStandeeTailReadPatch>();
            patcher.RegisterPatch<WineFoxPublicRelicRewardPoolPatch>();
            patcher.RegisterPatch<WineFoxFoodPotionRewardPatch>();
            patcher.RegisterPatch<MagicWineFoxBossSlotRewardPatch>();
            patcher.RegisterPatch<WineFoxPredeterminedPotionRewardSavePatch>();
            patcher.RegisterPatch<NCombatUiActivateMaterialInventoryHudPatch>();
            patcher.RegisterPatch<NCombatUiAnimOutMaterialInventoryHudPatch>();
            patcher.RegisterPatch<NCombatUiDeactivateMaterialInventoryHudPatch>();
            patcher.RegisterPatch<EchoesSequenceSmartDescriptionPatch>();
            patcher.RegisterPatch<SpellCardDescriptionPreviewPatch>();
            patcher.RegisterPatch<RelicHoverSpellOrderPatch>();
            patcher.RegisterPatch<StressPotionGenerationPatch>();
            patcher.RegisterPatch<CardFrameVisibilityPatch>();
            patcher.RegisterPatch<SpellPlayParticipantsPatch>();
            patcher.RegisterPatch<SpellHitCounterPatch>();
            patcher.RegisterPatch<SpellLethalityPatch>();
            patcher.RegisterPatch<SpellPenNibBeforePlayPatch>();
            patcher.RegisterPatch<SpellPenNibAfterPlayPatch>();
            patcher.RegisterPatch<SpellPenNibDamagePatch>();
            patcher.RegisterPatch<SpellStretchBlockPatch>();
            patcher.RegisterPatch<SpellVambraceBlockPatch>();
            patcher.RegisterPatch<SpellVambraceAfterBlockPatch>();
            patcher.RegisterPatch<ArcaneStasisAnimationGuardPatch>();
            patcher.RegisterPatch<EnergyIconTextSizePatch>();
            patcher.RegisterPatch<WineFoxStandeeRunStartPublishPatch>();
            WineFoxStandeeWire.ApplyDynamicPatches(patcher);
            return patcher;
        }

        internal static void ApplyDeferredRuntimePatches()
        {
            if (_deferredRuntimePatchesApplied)
                return;

            _deferredRuntimePatcher ??= CreateDeferredRuntimePatcher();
            _deferredRuntimePatchesApplied = RitsuLibFramework.ApplyRequiredPatcher(
                _deferredRuntimePatcher,
                DisableModOnRequiredPatcherFailure,
                "WineFox deferred runtime patches failed; disabling mod functionality.");
        }

        private static ModPatcher CreateDeferredRuntimePatcher()
        {
            var patcher = RitsuLibFramework.CreatePatcher(Const.ModId, "runtime-effects-deferred",
                "deferred runtime effects");
            patcher.RegisterPatch<WineFoxMerchantSellablePotionTargetingPatch>();
            return patcher;
        }

        private static bool IsAndroid()
        {
            return OS.GetName().Equals("Android", StringComparison.OrdinalIgnoreCase);
        }

        private static void DisableModOnRequiredPatcherFailure()
        {
            IsModActive = false;
        }
    }
}
