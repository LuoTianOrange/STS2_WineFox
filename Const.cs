using STS2_WineFox.Cards.WineFoxCard;

namespace STS2_WineFox
{
    public static class Const
    {
        public const string ModId = "STS2_WineFox";
        public const string Name = "WineFox/酒狐";
        public const string Version = "1.3.5.5";
        public const string HostSettingsSyncTopic = "winefox_host_settings";
        public const string StandeeSyncTopic = "winefox_standee_variants";

        /// <summary>
        ///     When true, WineFox skips <c>RequireEpoch</c> gating for this mod’s models (full pool / character access without
        ///     timeline progress).
        /// </summary>
        public const bool IgnoreEpochRequirements = true;

        public const string EnergyColorName = "winefox";

        public const string MagicEnergyColorName = "winefox_magic";

        public const string EnergyIconTextSize = "16x16";

        public static class Paths
        {
            public const string Root = "res://STS2_WineFox";
            public const string ScenesRoot = Root + "/scenes";

            public const string EnergyIconCake = Root + "/winefox/winefox_energy_icon.png";

            //魔法酒狐专用能量图标
            public const string MagicEnergyIcon = Root + "/winefox/magic_winefox_energy_icon.png";
            public const string CharacterVisualsScene = ScenesRoot + "/combat/winefox_combat.tscn";
            public const string MagicCharacterVisualsScene = ScenesRoot + "/magic_winefox/combat/magic_winefox_combat.tscn";
            public const string StandeeNewSkeleton = ScenesRoot + "/combat/new_winefox_combat_atlas.tres";
            public const string StandeeOldSkeleton = ScenesRoot + "/combat/winefox_combat_atlas.tres";
            public const string StandeeDiePortrait = Root + "/winefox/winefox_die.png";
            public const string CharacterIconScene = ScenesRoot + "/winefox/wine_fox_icon.tscn";
            public const string MagicWineFoxIconScene = ScenesRoot + "/magic_winefox/magic_wine_fox_icon.tscn";
            public const string MagicWineFoxSelectBgScene = ScenesRoot + "/magic_winefox/select_bg_magic_winefox.tscn";
            public const string CharacterSelectBgScene = ScenesRoot + "/winefox/select_bg_winefox.tscn";
            public const string CharacterRestSiteAnimScene = ScenesRoot + "/rest_site/winefox_rest_site.tscn";
            public const string CharacterIcon = Root + "/winefox/character_icon_wine_fox.png";

            public const string MagicWineFoxIcon =
                Root + "/magic_winefox/character_select/character_icon_magic_wine_fox.png";

            public const string CharacterIconOutline = Root + "/winefox/character_icon_wine_fox_outline.png";

            //魔法酒狐专用角色头像描边
            public const string MagicWineFoxIconOutline =
                Root + "/magic_winefox/character_select/character_icon_magic_wine_fox_outline.png";

            public const string CharacterSelectIcon =
                Root + "/winefox/character_select/char_select_wine_fox.png";

            public const string CustomEnergyCounterPath = Root + "/ui/energy_counters/winefox_energy_counter.tscn";
            public const string MagicCustomEnergyCounterPath = Root + "/scenes/magic_winefox/magic_winefox_energy_counter.tscn";
            public const string CraftingCodexTopBarButtonIcon = Root + "/ui/crafting_codex_top_bar_button.png";

            public const string MaterialInventoryBox = Root + "/ui/Inventorybox.png";

            //魔法酒狐卡牌边框
            public const string CardFrameMagicAttack = Root + "/frames/card_frame_attack.png";
            public const string CardFrameMagicSkill = Root + "/frames/card_frame_skill.png";
            public const string CardFrameMagicPower = Root + "/frames/card_frame_power.png";
            public const string CardFrameMagicBanner = Root + "/frames/card_banner.png";
            public const string CardPlaqueMagicAttack = Root + "/frames/card_plaque_attack.png";
            public const string CardPlaqueMagicSkill = Root + "/frames/card_plaque_skill.png";
            public const string CardPlaqueMagicPower = Root + "/frames/card_plaque_power.png";

            //法杖槽位边框
            public const string SpellSlotOutline = Root + "/ui/spell_slot_outline.png";

            //法术槽位图标
            public const string SpellIconFoxfireBolt = Root + "/ui/spell_icons/spell_foxfire_bolt.png";
            public const string SpellIconMindBolt = Root + "/ui/spell_icons/spell_mind_bolt.png";
            public const string SpellIconArcaneBarrier = Root + "/ui/spell_icons/spell_arcane_barrier.png";
            public const string SpellOrderArrow = Root + "/ui/spell_order_arrow.png";
            public const string SpellIconBloodSacrifice = Root + "/ui/spell_icons/spell_blood_sacrifice.png";
            public const string SpellIconConvertManaToDamage = Root + "/ui/spell_icons/spell_convert_mana_to_damage.png";
            public const string SpellIconBurningTrail = Root + "/ui/spell_icons/spell_burning_trail.png";
            public const string SpellIconVenomTrail = Root + "/ui/spell_icons/spell_venom_trail.png";
            public const string SpellIconGravitationalFieldPossession =
                Root + "/ui/spell_icons/spell_gravitational_field_possession.png";
            public const string SpellIconHeavyScattering = Root + "/ui/spell_icons/spell_heavy_scattering.png";
            public const string SpellIconCatalyst = Root + "/ui/spell_icons/spell_catalyst.png";
            public const string SpellIconFlameCorrection = Root + "/ui/spell_icons/spell_flame_correction.png";
            public const string SpellIconFrozenBall = Root + "/ui/spell_icons/spell_frozen_ball.png";
            public const string SpellIconDoubleScatteringRelease =
                Root + "/ui/spell_icons/spell_double_scattering_release.png";
            public const string SpellIconRechargeableSpear = Root + "/ui/spell_icons/spell_rechargeable_spear.png";
            public const string SpellIconRechargeShield = Root + "/ui/spell_icons/spell_recharge_shield.png";
            public const string SpellIconNuclearWeapon = Root + "/ui/spell_icons/spell_nuclear_weapon.png";
            public const string SpellIconEmergencyProcedure = Root + "/ui/spell_icons/spell_emergency_procedure.png";
            public const string SpellIconAfterimage = Root + "/ui/spell_icons/spell_afterimage.png";
            public const string SpellIconSuppliesReplenishment = Root + "/ui/spell_icons/spell_supplies_replenishment.png";
            public const string SpellIconManaRegulation = Root + "/ui/spell_icons/spell_mana_regulation.png";
            public const string SpellIconHarmonizingPotion = Root + "/ui/spell_icons/spell_harmonizing_potion.png";
            public const string SpellIconHatTrick = Root + "/ui/spell_icons/spell_hat_trick.png";

            public const string SpellIconArcaneBomb = Root + "/ui/spell_icons/spell_arcane_bomb.png";
            public const string SpellIconEnergyRay = Root + "/ui/spell_icons/spell_energy_ray.png";
            public const string SpellIconCursedOrb = Root + "/ui/spell_icons/spell_cursed_orb.png";
            public const string SpellIconSearingJolt = Root + "/ui/spell_icons/spell_searing_jolt.png";
            public const string SpellIconPiercingBolt = Root + "/ui/spell_icons/spell_piercing_bolt.png";
            public const string SpellIconEyeOfProvidence = Root + "/ui/spell_icons/spell_eye_of_providence.png";
            public const string SpellIconCircularSaw = Root + "/ui/spell_icons/spell_circular_saw.png";

            public const string SpellIconQuadrupleScatteringRelease =
                Root + "/ui/spell_icons/spell_quadruple_scattering_release.png";

            public const string SpellIconVenomBubble = Root + "/ui/spell_icons/spell_venom_bubble.png";
            public const string SpellIconReCharge = Root + "/ui/spell_icons/spell_recharge.png";
            public const string SpellIconPureShield = Root + "/ui/spell_icons/spell_pure_shield.png";

            public const string SpellIconGravitationalSingularity =
                Root + "/ui/spell_icons/spell_gravitational_singularity.png";

            public const string SpellIconReverseTraversal = Root + "/ui/spell_icons/spell_reverse_traversal.png";
            public const string SpellIconChainLightning = Root + "/ui/spell_icons/spell_chain_lightning.png";
            public const string SpellIconGatheringLight = Root + "/ui/spell_icons/spell_gathering_light.png";
            public const string SpellIconSummonBoulder = Root + "/ui/spell_icons/spell_summon_boulder.png";
            public const string SpellIconManaReflux = Root + "/ui/spell_icons/spell_mana_reflux.png";
            public const string SpellIconHealingSpell = Root + "/ui/spell_icons/spell_healing_spell.png";

            public const string SpellIconCapabilityCountermeasure =
                Root + "/ui/spell_icons/spell_capability_countermeasure.png";

            public const string SpellIconRuneWard = Root + "/ui/spell_icons/spell_rune_ward.png";
            public const string SpellIconLightsaber = Root + "/ui/spell_icons/spell_lightsaber.png";
            public const string SpellIconRuneSiphon = Root + "/ui/spell_icons/spell_rune_siphon.png";
            public const string SpellIconCombinedArms = Root + "/ui/spell_icons/spell_combined_arms.png";
            public const string SpellIconManaSnatch = Root + "/ui/spell_icons/spell_mana_snatch.png";
            public const string SpellIconTargetPositioning = Root + "/ui/spell_icons/spell_target_positioning.png";
            public const string SpellIconEclipse = Root + "/ui/spell_icons/spell_eclipse.png";
            public const string SpellIconManaRegeneration = Root + "/ui/spell_icons/spell_mana_regeneration.png";
            public const string SpellIconSpellOverload = Root + "/ui/spell_icons/spell_spell_overload.png";
            public const string SpellIconAuraOfChaos = Root + "/ui/spell_icons/spell_aura_of_chaos.png";
            public const string SpellIconWeaknessCurse = Root + "/ui/spell_icons/spell_weakness_curse.png";
            public const string SpellIconMeteor = Root + "/ui/spell_icons/spell_meteor.png";
            public const string SpellIconChainsaw = Root + "/ui/spell_icons/spell_chainsaw.png";
            public const string SpellIconTerminalHorizon = Root + "/ui/spell_icons/spell_terminal_horizon.png";

            public const string SpellAttrTypeIcon = Root + "/ui/spell_attrs/attr_type.png";
            public const string SpellAttrCostIcon = Root + "/ui/spell_attrs/attr_cost.png";
            public const string SpellAttrDamageIcon = Root + "/ui/spell_attrs/attr_damage.png";
            public const string SpellAttrHitsIcon = Root + "/ui/spell_attrs/attr_hits.png";
            public const string SpellAttrTargetIcon = Root + "/ui/spell_attrs/attr_target.png";
            public const string SpellAttrBounceIcon = Root + "/ui/spell_attrs/attr_bounce.png";
            public const string SpellAttrUsesIcon = Root + "/ui/spell_attrs/attr_uses.png";
            public const string SpellAttrLingerIcon = Root + "/ui/spell_attrs/attr_linger.png";

            public const string EchoesSequencePowerIcon = Root + "/powers/echoes_sequence_power.png";
            public const string ReproductionPowerIcon = Root + "/powers/reproduction_power.png";
            public const string AutomaticLoadingPowerIcon = Root + "/powers/automatic_loading_power.png";
            public const string MultipleReinforcementPowerIcon = Root + "/powers/multiple_reinforcement_power.png";
            public const string RechargeSpellPowerIcon = Root + "/powers/recharge_spell_power.png";
            public const string SpellReturnPowerIcon = Root + "/powers/spell_return_power.png";
            public const string RechargeableSpearPowerIcon = Root + "/powers/rechargeable_spear_power.png";
            public const string RechargeShieldPowerIcon = Root + "/powers/recharge_shield_power.png";
            public const string GravitationalFieldPossessionPowerIcon =
                Root + "/powers/gravitational_field_possession_power.png";
            public const string LoanPowerIcon = Root + "/powers/loan_power.png";
            public const string CompressionCastingPowerIcon = Root + "/powers/compression_casting_power.png";
            public const string TemporarySlotLossPowerIcon = Root + "/powers/temporary_slot_loss_power.png";
            public const string PreservedEnergyPowerIcon = Root + "/powers/preserved_energy_power.png";
            public const string SourceOfChaosPowerIcon = Root + "/powers/source_of_chaos_power.png";
            public const string ArcaneCapacitorPowerIcon = Root + "/powers/arcane_capacitor_power.png";
            public const string ThunderboltStaffPowerIcon = Root + "/powers/thunderbolt_staff_power.png";
            public const string TargetPositioningPowerIcon = Root + "/powers/target_positioning_power.png";
            public const string TemporarySlotGainPowerIcon = Root + "/powers/temporary_slot_gain_power.png";
            public const string SpellAshesPowerIcon = Root + "/powers/spell_ashes_power.png";
            public const string InviteTheFlamePowerIcon = Root + "/powers/invite_the_flame_power.png";
            public const string SpellExperimentPowerIcon = Root + "/powers/spell_experiment_power.png";
            public const string EmergencyProcedurePowerIcon = Root + "/powers/emergency_procedure_power.png";
            public const string SpellIconDoubleReleaseSigil = Root + "/ui/spell_icons/spell_double_release_sigil.png";
            public const string SpellIconChainReaction = Root + "/ui/spell_icons/spell_chain_reaction.png";
            public const string SpellIconConvergence = Root + "/ui/spell_icons/spell_convergence.png";
            public const string CharacterMerchantAnimScene = ScenesRoot + "/shop/winefox_shop.tscn";
            public const string ArmPointingTexturePath = Root + "/winefox/arm/winefox_point.png";
            public const string ArmRockTexturePath = Root + "/winefox/arm/winefox_rock.png";
            public const string ArmPaperTexturePath = Root + "/winefox/arm/winefox_paper.png";
            public const string ArmScissorsTexturePath = Root + "/winefox/arm/winefox_scissors.png";
            public const string CharacterDeathPortrait = Root + "/winefox/winefox_die.png";
            public const string CharacterAlivePortrait = ScenesRoot + "/combat/winefox_combat.tscn";


            public const string CharacterSelectLockedIcon =
                Root + "/winefox/character_select/char_select_wine_fox_locked.png";

            public const string MagicWineFoxSelectIcon =
                Root + "/magic_winefox/character_select/char_select_magic_winefox.png";

            public const string MagicWineFoxSelectLockedIcon =
                Root + "/magic_winefox/character_select/char_select_magic_winefox_locked.png";

            public const string MapMarker = Root + "/map/icons/map_marker_wine_fox.png";

            public const string DefaultTransitionMaterial = "res://materials/transitions/silent_transition_mat.tres";

            public const string DefaultTrailScene = "res://scenes/vfx/card_trail_silent.tscn";

            public const string EventDesertPyramid = Root + "/events/desert_pyramid.png";
            public const string EventHiddenCherryBlossomGrove = Root + "/events/hidden_cherry_blossom_grove.png";
            public const string EventHiddenRetreat = Root + "/events/hidden_retreat.png";
            public const string EventCelestialMeteorite = Root + "/events/celestial_meteorite.png";

            //Relics
            public const string HandCrankRelicIcon = Root + "/relics/relic_hand_crank.png";
            public const string DeployerRelicIcon = Root + "/relics/relic_deployer.png";
            public const string MaidBackpackRelicIcon = Root + "/relics/relic_maid_backpack.png";
            public const string SophisticatedBackpack = Root + "/relics/relic_sophisticated_backpack.png";
            public const string SpellBackpackRelicIcon = Root + "/relics/relic_spell_backpack.png";
            public const string TotemofUndyingRelicIcon = Root + "/relics/relic_totem_of_undying.png";
            public const string CreativeMotorRelicIcon = Root + "/relics/relic_creative_motor.png";
            public const string OrangeTigerCakeRelicIcon = Root + "/relics/relic_orange_tiger_cake.png";
            public const string NimbleFabricRelicIcon = Root + "/relics/relic_nimble_fabric.png";
            public const string CatBombRelicIcon = Root + "/relics/relic_cat_bomb.png";
            public const string ElytraRelicIcon = Root + "/relics/relic_elytra.png";
            public const string BrokenElytraRelicIcon = Root + "/relics/relic_broken_elytra.png";
            public const string OilyBeanCurdRelicIcon = Root + "/relics/relic_oily_bean_curd.png";
            public const string WoundRimeBladeRelicIcon = Root + "/relics/relic_wound_rime_blade.png";
            public const string BleedingHeartRelicIcon = Root + "/relics/relic_bleeding_heart.png";
            public const string FlowCoreRelicIcon = Root + "/relics/relic_flow_core.png";
            public const string SilverCercisCrownRelicIcon = Root + "/relics/relic_silver_cercis_crown.png";
            public const string AnchorCoreRelicIcon = Root + "/relics/relic_anchor_core.png";
            public const string RingofBurningBloodRelicIcon = Root + "/relics/relic_ring_of_burning_blood.png";
            public const string BonusChestRelicIcon = Root + "/relics/relic_bonus_chest.png";
            public const string MaidBeaconRelicIcon = Root + "/relics/relic_maid_beacon.png";
            public const string ShrineRelicIcon = Root + "/relics/relic_shrine.png";
            public const string ApprenticeStaffIcon = Root + "/relics/relic_apprentice_staff.png";
            public const string MasterStaffIcon = Root + "/relics/relic_master_staff.png";
            public const string SpellModifierBookIcon = Root + "/ui/spell_book.png";

            //Power
            public const string WoodPowerIcon = Root + "/powers/wood_power.png";
            public const string WoodPowerBigIcon = Root + "/powers/wood_power.png";
            public const string PlantPowerIcon = Root + "/powers/plant_power.png";
            public const string StonePowerIcon = Root + "/powers/stone_power.png";
            public const string StonePowerBigIcon = Root + "/powers/stone_power.png";
            public const string StressPowerIcon = Root + "/powers/stress_power.png";
            public const string StressPowerBigIcon = Root + "/powers/stress_power.png";
            public const string DiggingPowerIcon = Root + "/powers/digging.png";
            public const string SteamPowerIcon = Root + "/powers/steam_power.png";
            public const string SteamPowerBigIcon = Root + "/powers/steam_power.png";
            public const string StoneSwordPowerIcon = Root + "/powers/stone_sword_power.png";
            public const string IronPowerIcon = Root + "/powers/iron_power.png";
            public const string WoodenSwordPowerIcon = Root + "/powers/wooden_sword_power.png";
            public const string IronPickaxePowerIcon = Root + "/powers/iron_pickaxe_power.png";
            public const string DiamondPowerIcon = Root + "/powers/diamond_power.png";
            public const string DiamondSwordPowerIcon = Root + "/powers/diamond_sword_power.png";
            public const string StoneArmorPowerIcon = Root + "/powers/stone_armor_power.png";
            public const string IronSwordPowerIcon = Root + "/powers/iron_sword_power.png";
            public const string RepairPowerIcon = Root + "/powers/repair_power.png";
            public const string RadiationLeakIcon = Root + "/powers/radiation_leak_power.png";
            public const string EasyPeasyPowerIcon = Root + "/powers/easy_peasy_power.png";
            public const string NetheritePickaxePowerIcon = Root + "/powers/netherite_pickaxe_power.png";
            public const string BrushStoneFormPowerIcon = Root + "/powers/brush_stone_form_power.png";
            public const string SlashBladeWoodPowerIcon = Root + "/powers/slash_blade_wood_power.png";
            public const string ProductionDocumentPowerIcon = Root + "/powers/production_document_power.png";
            public const string DiamondArmorPowerIcon = Root + "/powers/diamond_armor_power.png";
            public const string MassProductionPowerIcon = Root + "/powers/mass_production_power.png";
            public const string GoldenSwordPowerIcon = Root + "/powers/golden_sword_power.png";
            public const string SnowBallOverwhelmingPowerIcon = Root + "/powers/snow_ball_overwhelming_power.png";
            public const string DiamondPickaxePowerIcon = Root + "/powers/diamond_pickaxe_power.png";
            public const string GoldenPickaxePowerIcon = Root + "/powers/golden_pickaxe_power.png";
            public const string ShieldCooldownPowerIcon = Root + "/powers/shield_cooldown_power.png";
            public const string ShieldDexPowerIcon = Root + "/powers/shield_dex_power.png";
            public const string AnticipateAdvantageDexPowerIcon = Root + "/powers/anticipate_advantage_dex_power.png";
            public const string AutoCrafterPowerIcon = Root + "/powers/auto_crafter_power.png";
            public const string IronArmorPowerIcon = Root + "/powers/iron_armor_power.png";
            public const string NetheriteChestPlatePowerIcon = Root + "/powers/netherite_chest_plate_power.png";
            public const string HighlyFocusedPowerIcon = Root + "/powers/highly_focused_power.png";
            public const string GoldenArmorPowerIcon = Root + "/powers/golden_armor_power.png";
            public const string SpiritFoxFormPowerIcon = Root + "/powers/spirit_fox_form_power.png";
            public const string HoardingHabitPowerIcon = Root + "/powers/hoarding_habit_power.png";
            public const string TrackingPowerIcon = Root + "/powers/tracking_power.png";
            public const string MemoryPowerIcon = Root + "/powers/memory_power.png";
            public const string OtherworldCrossingPowerIcon = Root + "/powers/otherworld_crossing_power.png";
            public const string LaunchPlatformPowerIcon = Root + "/powers/launch_platform_power.png";
            public const string PlanningExpertPowerIcon = Root + "/powers/planning_expert_power.png";
            public const string LiberationPowerIcon = Root + "/powers/liberation_power.png";
            public const string ArmToTeethPowerIcon = Root + "/powers/arm_to_teeth_power.png";
            public const string EternalMelodyPowerIcon = Root + "/powers/eternal_melody_power.png";
            public const string NothingWastedPowerIcon = Root + "/powers/nothing_wasted_power.png";
            public const string PortableWorkbenchPowerIcon = Root + "/powers/portable_workbench_power.png";
            public const string FineProcessingPowerIcon = Root + "/powers/fine_processing_power.png";
            public const string ScrapRecyclingPowerIcon = Root + "/powers/scrap_recycling_power.png";
            public const string OozingPowerIcon = Root + "/powers/oozing_power.png";
            public const string InfestedPowerIcon = Root + "/powers/infested_power.png";
            public const string WindChargedPowerIcon = Root + "/powers/wind_charged_power.png";
            public const string WeavingPowerIcon = Root + "/powers/weaving_power.png";
            public const string ResistancePowerIcon = Root + "/powers/resistance_power.png";
            public const string CraftingStoragePowerIcon = Root + "/powers/crafting_storage_power.png";
            public const string CollaborativeMiningPowerIcon = Root + "/powers/collaborative_mining_power.png";
            public const string BurningIcon = Root + "/powers/burning_power.png";
            public const string ChargePowerIcon = Root + "/powers/charge_power.png";

            public const string GravitationalSingularityPowerIcon =
                Root + "/powers/gravitational_singularity_power.png";

            public const string QuantumLockPowerIcon = Root + "/powers/quantum_lock_power.png";
            public const string RuneRubbingPowerIcon = Root + "/powers/rune_rubbing_power.png";
            public const string BrainstormPowerIcon = Root + "/powers/brainstorm_power.png";
            public const string ArcaneStasisPowerIcon = Root + "/powers/arcane_stasis_power.png";
            public const string ArcaneFinalePowerIcon = Root + "/powers/arcane_finale_power.png";
            public const string MidasTouchPowerIcon = Root + "/powers/midas_touch_power.png";
            public const string ElementalCataclysmPowerIcon = Root + "/powers/elemental_cataclysm_power.png";
            public const string VoidCorePowerIcon = Root + "/powers/void_core_power.png";
            public const string MirrorArrayPowerIcon = Root + "/powers/mirror_array_power.png";
            public const string PainSealingPowerIcon = Root + "/powers/pain_sealing_power.png";

            //Card
            public const string CardStonePickaxe = Root + "/cards/card_stone_pickaxe.png";
            public const string CardWineFoxDefend = Root + "/cards/card_winefoxdefend.png";
            public const string CardWineFoxStrike = Root + "/cards/card_winefoxstrike.png";
            public const string CardMagicWineFoxStrike = Root + "/cards/magic_winefox/magic_common/card_magicwinefoxstrike.png";
            public const string CardMagicWineFoxDefend = Root + "/cards/magic_winefox/magic_common/card_magicwinefoxdefend.png";
            public const string CardBasicCraft = Root + "/cards/card_basiccraft.png";
            public const string CardBaseMine = Root + "/cards/card_basemine.png";
            public const string CardFullAttack = Root + "/cards/card_fullattack.png";
            public const string CardMiningGems = Root + "/cards/card_mininggems.png";
            public const string CardPlantTrees = Root + "/cards/card_planttrees.png";
            public const string CardSteamEngine = Root + "/cards/card_steamengine.png";
            public const string CardStoneSword = Root + "/cards/card_stonesword.png";
            public const string CardIronArmor = Root + "/cards/card_ironarmor.png";
            public const string CardMechanicalDrill = Root + "/cards/card_mechanicaldrill.png";
            public const string CardWoodenSword = Root + "/cards/card_woodensword.png";
            public const string CardIronPickaxe = Root + "/cards/card_ironpickaxe.png";
            public const string CardDiamondSword = Root + "/cards/card_diamondsword.png";
            public const string CardMechanicalSaw = Root + "/cards/card_mechanicalsaw.png";
            public const string CardIronSword = Root + "/cards/card_ironsword.png";
            public const string CardAlterPath = Root + "/cards/card_alterpath.png";
            public const string CardStoneArmor = Root + "/cards/card_stonearmor.png";
            public const string CardPowerUp = Root + "/cards/card_powerup.png";
            public const string CardIronZombie = Root + "/cards/card_ironzombie.png";
            public const string CardCrushingWheel = Root + "/cards/card_crushingwheel.png";
            public const string CardEnmergencyRepair = Root + "/cards/card_enmergency_repair.png";
            public const string CardLightAssault = Root + "/cards/card_light_assault.png";
            public const string CardEasyPeasy = Root + "/cards/card_easy_peasy.png";
            public const string CardAllItem = Root + "/cards/card_allitem.png";
            public const string CardRiclearPowerPlant = Root + "/cards/card_riclear_power_plant.png";
            public const string CardAlternator = Root + "/cards/card_alternator.png";
            public const string CardEmptyStrikes = Root + "/cards/card_empty_strikes.png";
            public const string CardEmptyParries = Root + "/cards/card_empty_parries.png";
            public const string CardWoodenPickaxe = Root + "/cards/card_woodenpickaxe.png";
            public const string CardWoodenArmor = Root + "/cards/card_woodenarmor.png";
            public const string CardNetheritePickaxe = Root + "/cards/card_netherite_pickaxe.png";
            public const string CardCobblestoneGenerator = Root + "/cards/card_cobblestone_generator.png";
            public const string CardShieldAttack = Root + "/cards/card_shield_attack.png";
            public const string CardSpinningHand = Root + "/cards/card_spinning_hand.png";
            public const string CardProductionDocument = Root + "/cards/card_production_document.png";
            public const string CardMilk = Root + "/cards/card_milk.png";

            public const string CardVacantDomain = Root + "/cards/card_vacantdomain.png";

            // public const string CardRecordPlayer = Root + "/cards/card_record_player.png";
            public const string CardPressWToThink = Root + "/cards/card_press_w_to_think.png";
            public const string CardBackupCrafting = Root + "/cards/card_backup_crafting.png";
            public const string CardTicTacToeGrid = Root + "/cards/card_tic_tac_toe_grid.png";
            public const string CardWorkWork = Root + "/cards/card_work_work.png";
            public const string CardLessHoliday = Root + "/cards/card_less_holiday.png";
            public const string CardTraditionalist = Root + "/cards/card_traditionalist.png";
            public const string CardSlashBladeWood = Root + "/cards/card_slash_blade_wood.png";
            public const string CardDripstoneTrap = Root + "/cards/card_dripstone_trap.png";
            public const string CardPreProcessing = Root + "/cards/card_pre_processing.png";
            public const string CardWorkbenchBackpack = Root + "/cards/card_workbench_backpack.png";
            public const string CardRegroup = Root + "/cards/card_regroup.png";
            public const string CardChangeEquipment = Root + "/cards/card_change_equipment.png";
            public const string CardDiamondArmor = Root + "/cards/card_diamond_armor.png";
            public const string CardFoxBite = Root + "/cards/card_fox_bite.png";
            public const string CardMaidSupport = Root + "/cards/card_maid_support.png";

            public const string CardForging = Root + "/cards/card_forgeing.png";

            // public const string CardEquivalentExchange = Root + "/cards/card_equivalent_exchange.png";
            public const string CardQuickShelter = Root + "/cards/card_quick_shelter.png";
            public const string CardBlueprintPrinting = Root + "/cards/card_blueprint_printing.png";
            public const string CardStressResponse = Root + "/cards/card_stress_response.png";
            public const string CardMassProduction = Root + "/cards/card_mass_production.png";
            public const string CardWirelessTerminal = Root + "/cards/card_wireless_terminal.png";


            public const string CardWirelessTerminalRainbowFrameMat =
                Root + "/materials/wireless_terminal_frame_rainbow_mat.tres";

            public const string CardEternalMelodyCosmicStarsFrameMat =
                Root + "/materials/eternal_melody_cosmic_stars_mat.tres";

            public const string CardGoldenSword = Root + "/cards/card_golden_sword.png";
            public const string CardHellGift = Root + "/cards/card_hell_gift.png";
            public const string CardSnowBallOverwhelming = Root + "/cards/card_snow_ball_overwhelming.png";
            public const string CardDiamondPickaxe = Root + "/cards/card_diamond_pickaxe.png";
            public const string CardGoldenPickaxe = Root + "/cards/card_golden_pickaxe.png";
            public const string CardBucket = Root + "/cards/card_bucket.png";
            public const string CardSteelChamber = Root + "/cards/card_steel_chamber.png";
            public const string CardNoMoreFalchion = Root + "/cards/card_no_more_falchion.png";
            public const string CardShield = Root + "/cards/card_shield.png";
            public const string CardAutoCrafter = Root + "/cards/card_auto_crafter.png";
            public const string CardPaybackTime = Root + "/cards/card_payback_time.png";
            public const string CardBatchCraft = Root + "/cards/card_batch_craft.png";
            public const string CardKaleidoscopePot = Root + "/cards/card_kaleidoscope_pot.png";
            public const string CardHammerStrike = Root + "/cards/card_hammer_strike.png";
            public const string CardQuickAttack = Root + "/cards/card_quick_attack.png";
            public const string CardNetheriteChestPlate = Root + "/cards/card_netherite_chest_plate.png";
            public const string CardNetheriteSword = Root + "/cards/card_netherite_sword.png";
            public const string CardHighlyFocused = Root + "/cards/card_highly_focused.png";
            public const string CardSweetDream = Root + "/cards/card_sweet_dream.png";
            public const string CardFullForceCollision = Root + "/cards/card_full_force_collision.png";
            public const string CardGoldenArmor = Root + "/cards/card_golden_armor.png";
            public const string CardRestockUpgrade = Root + "/cards/card_restock_upgrade.png";
            public const string CardFeedingUpgrade = Root + "/cards/card_feeding_upgrade.png";
            public const string CardSmeltingUpgrade = Root + "/cards/card_smelting_upgrade.png";
            public const string CardCraftUpgrade = Root + "/cards/card_craft_upgrade.png";
            public const string CardStonecutterUpgrade = Root + "/cards/card_stonecutter_upgrade.png";
            public const string CardSavingsUpgrade = Root + "/cards/card_savings_upgrade.png";
            public const string CardWindCrank = Root + "/cards/card_wind_crank.png";
            public const string CardImprovisedWeapon = Root + "/cards/card_improvised_weapon.png";
            public const string CardRedemptionStrike = Root + "/cards/card_redemption_strike.png";
            public const string CardAnticipateAdvantage = Root + "/cards/card_anticipate_advantage.png";
            public const string CardRecuperate = Root + "/cards/card_recuperate.png";
            public const string CardSpiritFoxForm = Root + "/cards/card_spirit_fox_form.png";
            public const string CardGettingWood = Root + "/cards/card_getting_wood.png";
            public const string CardScratch = Root + "/cards/card_scratch.png";
            public const string CardIntermittentChanting = Root + "/cards/card_intermittent_chanting.png";
            public const string CardMemory = Root + "/cards/card_memory.png";
            public const string CardOtherworldCrossing = Root + "/cards/card_otherworld_crossing.png";
            public const string CardLaunchPlatform = Root + "/cards/card_launch_platform.png";
            public const string CardPlanningExpert = Root + "/cards/card_planning_expert.png";
            public const string CardLiberation = Root + "/cards/card_liberation.png";
            public const string CardObtainStress = Root + "/cards/card_wind_crank.png";
            public const string CardObtainMaterials = Root + "/cards/card_obtain_materials.png";
            public const string CardBladeMaster = Root + "/cards/card_blade_master.png";
            public const string CardCyclicProcess = Root + "/cards/card_cyclic_process.png";
            public const string CardNothingWasted = Root + "/cards/card_nothing_wasted.png";
            public const string CardHoardingHabit = Root + "/cards/card_hoarding_habit.png";
            public const string CardLogistics = Root + "/cards/card_logistics.png";
            public const string CardArmToTeeth = Root + "/cards/card_arm_to_teeth.png";
            public const string CardEternalMelody = Root + "/cards/magic_winefox/magic_common/card_eternal_melody.png";
            public const string CardGravitationalSingularity = Root + "/cards/magic_winefox/magic_common/card_gravitational_singularity.png";
            public const string CardQuantumLock = Root + "/cards/magic_winefox/magic_common/card_quantum_lock.png";
            public const string CardPortableWorkbench = Root + "/cards/card_portable_workbench.png";
            public const string CardAccumulatingGrudges = Root + "/cards/card_accumulating_grudges.png";
            public const string CardObjectSorting = Root + "/cards/card_object_sorting.png";
            public const string CardEnderChest = Root + "/cards/card_ender_chest.png";
            public const string CardRecycling = Root + "/cards/card_recycling.png";
            public const string CardAdaptToCircumstances = Root + "/cards/card_adapt_to_circumstances.png";
            public const string CardUpgradeGear = Root + "/cards/card_upgrade_gear.png";
            public const string CardLittleCooking = Root + "/cards/card_little_cooking.png";
            public const string CardInequivalentExchange = Root + "/cards/card_inequivalent_exchange.png";
            public const string CardMultiMachinery = Root + "/cards/card_multi_machinery.png";
            public const string CardFineProcessing = Root + "/cards/card_fine_processing.png";
            public const string CardRawMaterialProcessing = Root + "/cards/card_raw_material_processing.png";
            public const string CardScrapRecycling = Root + "/cards/card_scrap_recycling.png";
            public const string CardReforge = Root + "/cards/card_reforge.png";
            public const string CardSeekingWindBell = Root + "/cards/card_seeking_wind_bell.png";
            public const string CardCraftingStorage = Root + "/cards/card_crafting_storage.png";
            public const string CardCollaborativeMining = Root + "/cards/card_collaborative_mining.png";
            public const string CardVenomBubble = Root + "/cards/magic_winefox/magic_common/card_venom_bubble.png";
            public const string CardCursedOrb = Root + "/cards/magic_winefox/magic_common/card_cursed_orb.png";

            //spell
            public const string CardDoubleReleaseSigil = Root + "/cards/magic_winefox/magic_common/card_double_cast.png";
            public const string CardFoxfireBolt = Root + "/cards/magic_winefox/magic_common/card_spark_bolt.png";
            public const string CardQuadrupleScatteringRelease = Root + "/cards/magic_winefox/magic_common/card_quadruple_scattering_release.png";
            public const string CardChainReaction = Root + "/cards/magic_winefox/magic_common/card_chain_reaction.png";
            public const string CardMushroomIllusion = Root + "/cards/magic_winefox/magic_common/card_mushroom_illusion.png";
            public const string CardHatTrick = Root + "/cards/magic_winefox/magic_common/card_hat_trick.png";
            public const string CardQuickReload = Root + "/cards/magic_winefox/magic_common/card_quick_reload.png";
            public const string CardArcaneBomb = Root + "/cards/magic_winefox/magic_common/card_arcane_bomb.png";
            public const string CardSearingJolt = Root + "/cards/magic_winefox/magic_common/card_searing_jolt.png";
            public const string CardEnergyRay = Root + "/cards/magic_winefox/magic_common/card_energy_ray.png";
            public const string CardDirectionalBlasting = Root + "/cards/magic_winefox/magic_common/card_directional_blasting.png";
            public const string CardShort = Root + "/cards/magic_winefox/magic_common/card_short.png";
            public const string CardMindBolt = Root + "/cards/magic_winefox/magic_common/card_mind_bolt.png";
            public const string CardCircularSaw = Root + "/cards/magic_winefox/magic_common/card_circular_saw.png";
            public const string CardArcaneBarrier = Root + "/cards/magic_winefox/magic_common/card_arcane_barrier.png";
            public const string CardEyeOfProvidence = Root + "/cards/magic_winefox/magic_common/card_eye_of_providence.png";
            public const string CardPureShield = Root + "/cards/magic_winefox/magic_common/card_pure_shield.png";
            public const string CardTest = Root + "/cards/magic_winefox/magic_common/card_test.png";
            public const string CardEchoesSequence = Root + "/cards/magic_winefox/magic_common/card_echoes_sequence.png";
            public const string CardReproduction = Root + "/cards/magic_winefox/magic_common/card_reproduction.png";
            public const string CardAutomaticLoading = Root + "/cards/magic_winefox/magic_common/card_automatic_loading.png";
            public const string CardRechargeableSpear = Root + "/cards/magic_winefox/magic_common/card_rechargeable_spear.png";
            public const string CardRechargeShield = Root + "/cards/magic_winefox/magic_common/card_recharge_shield.png";
            public const string CardLoan = Root + "/cards/magic_winefox/magic_common/card_loan.png";
            public const string CardSummonBoulder = Root + "/cards/magic_winefox/magic_common/card_summon_boulder.png";
            public const string CardEmberBurst = Root + "/cards/magic_winefox/magic_common/card_ember_burst.png";
            public const string CardCompressionCasting = Root + "/cards/magic_winefox/magic_common/card_compression_casting.png";
            public const string CardMultipleReinforcement = Root + "/cards/magic_winefox/magic_common/card_multiple_reinforcement.png";
            public const string CardSuppliesReplenishment = Root + "/cards/magic_winefox/magic_common/card_supplies_replenishment.png";
            public const string CardManaRegulation = Root + "/cards/magic_winefox/magic_common/card_mana_regulation.png";
            public const string CardHarmonizingPotion = Root + "/cards/magic_winefox/magic_common/card_harmonizing_potion.png";
            public const string CardAfterimage = Root + "/cards/magic_winefox/magic_common/card_afterimage.png";
            public const string CardManaAbsorption = Root + "/cards/magic_winefox/magic_common/card_mana_absorption.png";
            public const string CardEmergencyProcedure = Root + "/cards/magic_winefox/magic_common/card_emergency_procedure.png";
            public const string CardSpellPop = Root + "/cards/magic_winefox/magic_common/card_spell_pop.png";
            public const string CardSpellOrganization = Root + "/cards/magic_winefox/magic_common/card_spell_organization.png";
            public const string CardManaReflux = Root + "/cards/magic_winefox/magic_common/card_mana_reflux.png";
            public const string CardHealingSpell = Root + "/cards/magic_winefox/magic_common/card_healing_spell.png";
            public const string CardElementRecovery = Root + "/cards/magic_winefox/magic_common/card_element_recovery.png";
            public const string CardCapabilityCountermeasure = Root + "/cards/magic_winefox/magic_common/card_capability_countermeasure.png";
            public const string CardSourceOfChaos = Root + "/cards/magic_winefox/magic_common/card_source_of_chaos.png";
            public const string CardRuneRubbing = Root + "/cards/magic_winefox/magic_common/card_rune_rubbing.png";
            public const string CardDeconstructiveRecharge = Root + "/cards/magic_winefox/magic_common/card_deconstructive_recharge.png";
            public const string CardPreservedSalvation = Root + "/cards/magic_winefox/magic_common/card_preserved_salvation.png";
            public const string CardRuneWard = Root + "/cards/magic_winefox/magic_common/card_rune_ward.png";
            public const string CardLightsaber = Root + "/cards/magic_winefox/magic_common/card_lightsaber.png";
            public const string CardArcaneCapacitor = Root + "/cards/magic_winefox/magic_common/card_arcane_capacitor.png";
            public const string CardCombinedArms = Root + "/cards/magic_winefox/magic_common/card_combined_arms.png";
            public const string CardManaSnatch = Root + "/cards/magic_winefox/magic_common/card_mana_snatch.png";
            public const string CardTargetPositioning = Root + "/cards/magic_winefox/magic_common/card_target_positioning.png";
            public const string CardEclipse = Root + "/cards/magic_winefox/magic_common/card_eclipse.png";
            public const string CardUnleashingPotential = Root + "/cards/magic_winefox/magic_common/card_unleashing_potential.png";
            public const string CardRuneSiphon = Root + "/cards/magic_winefox/magic_common/card_rune_siphon.png";
            public const string CardSpellAshes = Root + "/cards/magic_winefox/magic_common/card_spell_ashes.png";
            public const string CardChainLightning = Root + "/cards/magic_winefox/magic_common/card_chain_lightning.png";
            public const string CardGatheringLight = Root + "/cards/magic_winefox/magic_common/card_gathering_light.png";
            public const string CardBloodSacrifice = Root + "/cards/magic_winefox/magic_common/card_blood_sacrifice.png";
            public const string CardConvertManaToDamage = Root + "/cards/magic_winefox/magic_common/card_convert_mana_to_damage.png";
            public const string CardBurningTrail = Root + "/cards/magic_winefox/magic_common/card_burning_trail.png";
            public const string CardVenomTrail = Root + "/cards/magic_winefox/magic_common/card_venom_trail.png";
            public const string CardGravitationalFieldPossession = Root + "/cards/magic_winefox/magic_common/card_gravitational_field_possession.png";
            public const string CardHeavyScattering = Root + "/cards/magic_winefox/magic_common/card_heavy_scattering.png";
            public const string CardCatalyst = Root + "/cards/magic_winefox/magic_common/card_catalyst.png";
            public const string CardFlameCorrection = Root + "/cards/magic_winefox/magic_common/card_flame_correction.png";
            public const string CardFrozenBall = Root + "/cards/magic_winefox/magic_common/card_frozen_ball.png";
            public const string CardBrainstorm = Root + "/cards/magic_winefox/magic_common/card_brainstorm.png";
            public const string CardManaAttunement = Root + "/cards/magic_winefox/magic_common/card_mana_attunement.png";
            public const string CardDoubleScatteringRelease = Root + "/cards/magic_winefox/magic_common/card_double_scattering_release.png";
            public const string CardNuclearWeapon = Root + "/cards/magic_winefox/magic_common/card_nuclear_weapon.png";
            public const string CardPiercingBolt = Root + "/cards/magic_winefox/magic_common/card_piercing_bolt.png";
            public const string CardReverseTraversal = Root + "/cards/magic_winefox/magic_common/card_reverse_traversal.png";
            public const string CardReCharge = Root + "/cards/magic_winefox/magic_common/card_recharge.png";
            public const string CardStaffCharging = Root + "/cards/magic_winefox/magic_common/card_staff_charging.png";
            public const string CardManaRegeneration = Root + "/cards/magic_winefox/magic_common/card_mana_regeneration.png";
            public const string CardOverloadCasting = Root + "/cards/magic_winefox/magic_common/card_overload_casting.png";
            public const string CardSpellOverload = Root + "/cards/magic_winefox/magic_common/card_spell_overload.png";
            public const string CardChannelLightning = Root + "/cards/magic_winefox/magic_common/card_channel_lightning.png";
            public const string CardThunderboltStaff = Root + "/cards/magic_winefox/magic_common/card_thunderbolt_staff.png";
            public const string CardSpellExperiment = Root + "/cards/magic_winefox/magic_common/card_spell_experiment.png";
            public const string CardAuraOfChaos = Root + "/cards/magic_winefox/magic_common/card_aura_of_chaos.png";
            public const string CardWeaknessCurse = Root + "/cards/magic_winefox/magic_common/card_weakness_curse.png";
            public const string CardInviteTheFlame = Root + "/cards/magic_winefox/magic_common/card_invite_the_flame.png";
            public const string CardBattery = Root + "/cards/magic_winefox/magic_common/card_battery.png";
            public const string CardMidasTouch = Root + "/cards/magic_winefox/magic_common/card_midas_touch.png";
            public const string CardMeteor = Root + "/cards/magic_winefox/magic_common/card_meteor.png";
            public const string CardChainsaw = Root + "/cards/magic_winefox/magic_common/card_chainsaw.png";
            public const string CardArcaneStasis = Root + "/cards/magic_winefox/magic_common/card_arcane_stasis.png";
            public const string CardArcaneFinale = Root + "/cards/magic_winefox/magic_common/card_arcane_finale.png";
            public const string CardManaIgnition = Root + "/cards/magic_winefox/magic_common/card_mana_ignition.png";
            public const string CardManaBurst = Root + "/cards/magic_winefox/magic_common/card_mana_burst.png";
            public const string CardTerminalHorizon = Root + "/cards/magic_winefox/magic_common/card_terminal_horizon.png";
            public const string CardElementalCataclysm = Root + "/cards/magic_winefox/magic_common/card_elemental_cataclysm.png";
            public const string CardConvergence = Root + "/cards/magic_winefox/magic_common/card_convergence.png";
            public const string CardVoidCore = Root + "/cards/magic_winefox/magic_common/card_void_core.png";
            public const string CardMirrorArray = Root + "/cards/magic_winefox/magic_common/card_mirror_array.png";
            public const string CardAstralVerdict = Root + "/cards/magic_winefox/magic_common/card_astral_verdict.png";
            public const string CardPainSealing = Root + "/cards/magic_winefox/magic_common/card_pain_sealing.png";

            //Enchantments
            public const string EnchantmentFireAspectIcon = Root + "/enchantments/fire_aspect_icon.png";
            public const string EnchantmentSweepingEdgeIcon = Root + "/enchantments/sweeping_edge_icon.png";

            //FMOD BANK
            public const string WineFoxBank = Root + "/sfx/characters/WineFox.bank";
            public const string WineFoxGuidsFile = Root + "/sfx/characters/WineFox.guids.txt";

            //Potions
            public const string HealingPotion = Root + "/potions/healing_potion.png";
            public const string InvisibilityPotion = Root + "/potions/invisibility_potion.png";
            public const string FireResistancePotion = Root + "/potions/fire_resistance_potion.png";
            public const string PoisonPotion = Root + "/potions/poison_potion.png";
            public const string HarmingPotion = Root + "/potions/harming_potion.png";
            public const string SlownessPotion = Root + "/potions/slowness_potion.png";
            public const string WindChargedPotion = Root + "/potions/wind_charged_potion.png";
            public const string OozingPotion = Root + "/potions/oozing_potion.png";
            public const string WeavingPotion = Root + "/potions/weaving_potion.png";
            public const string InfestedPotion = Root + "/potions/infested_potion.png";
            public const string TurtleMasterPotion = Root + "/potions/turtle_master_potion.png";
            public const string StressPotion = Root + "/potions/stress_potion.png";

            //Food
            public const string Apple = Root + "/potions/foods/apple.png";
            public const string GoldenApple = Root + "/potions/foods/golden_apple.png";
            public const string BakedPotato = Root + "/potions/foods/baked_potato.png";
            public const string Beet = Root + "/potions/foods/beet.png";
            public const string BeetSoup = Root + "/potions/foods/beet_soup.png";
            public const string Bread = Root + "/potions/foods/bread.png";
            public const string Carrot = Root + "/potions/foods/carrot.png";
            public const string ChorusFruit = Root + "/potions/foods/chorus_fruit.png";
            public const string Cookie = Root + "/potions/foods/cookie.png";
            public const string EnchantedGoldenApple = Root + "/potions/foods/enchanted_golden_apple.png";
            public const string GlowBerries = Root + "/potions/foods/glow_berries.png";
            public const string GoldenSweetBerries = Root + "/potions/foods/golden_sweet_berries.png";
            public const string Mushroom = Root + "/potions/foods/mushroom.png";
            public const string MushroomStew = Root + "/potions/foods/mushroom_stew.png";
            public const string Potato = Root + "/potions/foods/potato.png";
            public const string Pumpkin = Root + "/potions/foods/pumpkin.png";
            public const string PumpkinPie = Root + "/potions/foods/pumpkin_pie.png";
            public const string SmokedCarrot = Root + "/potions/foods/smoked_carrot.png";
            public const string SweetBerries = Root + "/potions/foods/sweet_berries.png";
            public const string Watermelon = Root + "/potions/foods/watermelon.png";
            public const string Wheat = Root + "/potions/foods/wheat.png";
            public const string Cake = Root + "/potions/foods/cake.png";
            public const string GlisteringMelon = Root + "/potions/foods/glistering_melon.png";
            public const string GoldenCarrot = Root + "/potions/foods/golden_carrot.png";

            //Epoch
            public const string WineFoxCharacterEpoche = Root + "/epoch/wine_fox_character_epoche.png";

            //VFX
            public const string DripstoneVfx = ScenesRoot + "/vfx/vfx_dripstones_fall.tscn";
            public const string BasicMineVfx = ScenesRoot + "/vfx/vfx_basic_mine.tscn";
            public const string DrinkMilkVfx = ScenesRoot + "/vfx/vfx_milk_drink.tscn";
            public const string HoldWToPonderVfx = ScenesRoot + "/vfx/vfx_hold_w_to_ponder.tscn";
            public const string PotionVfx = ScenesRoot + "/vfx/BedrockParticles/potion_1.tscn";
        }

        public static class Audio
        {
            public const string CharacterSelect = "event:/sfx/wine_fox_select";
            public const string CharacterTransition = "event:/sfx/ui/wipe_silent";
            public const string Attack = "event:/sfx/characters/silent/silent_attack";
            public const string Cast = "event:/sfx/characters/silent/silent_cast";
            public const string Death = "event:/sfx/characters/silent/silent_die";


            //CardSFX
            public const string Dripstone = "event:/sfx/cards/dripstone";
            public const string Drink = "event:/sfx/cards/drink_1";
            public const string PickUp = "event:/sfx/cards/pickup";
            public const string IdleSet1 = "event:/sfx/common/idle_rand_set_1";
        }
    }
}
