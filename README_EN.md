<div align="center">
<img style="width: 256px; height: auto; border-radius: 12px;" src="STS2_WineFox/mod_image.png" alt="WineFox Mod"/>
<h1>STS2 WineFox Mod</h1>
<div style="display: flex;flex-direction: row;justify-content: center;gap: 4px;flex-wrap: wrap;">
<img src="https://img.shields.io/badge/-C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#"/>
<img src="https://img.shields.io/badge/-.NET-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET"/>
<img src="https://img.shields.io/badge/-Godot-478CBF?style=for-the-badge&logo=godotengine&logoColor=white" alt="Godot"/>
<img src="https://img.shields.io/badge/-Slay%20the%20Spire%202-8B0000?style=for-the-badge&logoColor=white" alt="Slay the Spire 2"/>
<a href="https://github.com/BAKAOLC/STS2-RitsuLib"><img src="https://img.shields.io/badge/-STS2--RitsuLib-5538DD?style=for-the-badge&logo=github&logoColor=white" alt="STS2-RitsuLib"/></a>
<img src="https://img.shields.io/badge/version-1.3.5.5-ffaf50?style=for-the-badge" alt="Version"/>
</div>
  <div style="margin-top: 8px;">
    <a href="README.md">简体中文</a> | <b>English</b>
  </div>
</div>

WineFox originates from the Minecraft mod *[Touhou Little Maid](https://modrinth.com/mod/touhou-little-maid)* and arrives in *Slay the Spire 2* as a custom character mod. It features two playable characters with distinct mechanics — **WineFox** and **Magic WineFox** — along with custom events, relics, potions, cookable food, and full localization in 4 languages (Simplified Chinese / English / Japanese / Korean).

---

## Characters & Core Playstyle

### 1. WineFox

<div align="center">
  <img src="https://images.steamusercontent.com/ugc/12487653452236818601/90911EE916170326B430E3DFBB39BD71D419A9BB/?imw=5000&imh=5000&ima=fit&impolicy=Letterbox&imcolor=%23000000&letterbox=false" alt="Character Showcase 1" width="100%"/>
</div>

| Attribute | Value |
|-----------|-------|
| Starting HP | 80 |
| Starting Gold | 99 |
| Theme Color | `#ffaf50` (Orange) |
| Starting Relic | Hand Crank (`HandCrank`) / Refinement: Deployer (`Deployer`) |
| Starting Deck | Strike ×4, Defend ×4, Basic Mining ×1, Basic Crafting ×1 |

#### Core Keywords
- **Materials (Plank / Cobblestone / Iron Ingot / Diamond)**: Basic and advanced resources used for crafting equipment or fueling material-spending payoffs.
- **Craft**: Displays craftable options based on your current materials, spends the required materials, and lets you choose a generated card (Swords, Pickaxes, Armor, Shield, and Sophisticated Backpack upgrades).
- **Stress / Steam / Planting / Digging**: When gaining materials from cards, spends 1 **Stress** to double that gain; pairs with **Steam**, **Planting**, and **Digging** to form a steady resource engine.
- **Plating / Exchange / Sword / Food**: End-of-turn armor scaling, rarity-based material conversion, sword synergies, and cookable/cooked food items.

#### Playstyle Overview
Built around a **Gather → Stress Doubling → In-Combat Crafting** loop. Forge wooden, stone, iron, and diamond weapons or armor on the fly to snowball through combat, or pivot into Plating tanking, Retain bursts, material dumping, and co-op mass-production support.

---

### 2. Magic WineFox

<div align="center">
  <img src="https://images.steamusercontent.com/ugc/9908360546731212253/915A1EC63FC59B3F25C6CC502FAC817BBCB9A634/" alt="Character Showcase 2" width="100%"/>
</div>

| Attribute | Value |
|-----------|-------|
| Starting HP | 88 |
| Starting Gold | 99 |
| Theme Color | `#b66bff` (Violet) |
| Starting Relic | Apprentice Staff (`MagicWineFoxWand`) / Refinement: Master Staff (`MagicWineFoxMasterWand`) |
| Base Spell Slots | 4 base slots (permanently expandable by defeating bosses; decoupled from the starter relic) |
| Starting Deck | Energy Bolt ×4, Defend ×4, Mana Ignition ×1, Quick Reload ×1 |

#### Core Keywords
- **Load**: Places a spell or spell modifier into your spell slots; loaded spells resolve in slot order at the end of your turn.
- **Release**: Immediately resolves all loaded spells in your wand and clears the slots; certain cards and powers increase the number of release rounds.
- **Spell Modifier**: Loads into your wand without casting on its own, modifying how target spells resolve (next spell, previous spell, entire wand release, or reverse replay) to enable multi-cast, damage/block scaling, elemental debuffs, and piercing chains.
- **Charge**: Stacks accumulated as you load spells, consumed by dedicated cards for Block, damage, or bonus effects.
- **Linger**: Number of releases a loaded spell can persist before leaving its slot.

#### Playstyle Overview
Plays like wand-programming: **Load Spells → Chain Modifiers → Explosive Release**. Arrange spells and modifiers in order to assemble rapid multi-hit combos, status cascades, sealed spell chains, or high-impact finishers. Supports switching between standard anime and flat card art styles globally or per card in Mod Settings.

---

## Installation

1. Download the mod and matching [STS2-RitsuLib](https://github.com/BAKAOLC/STS2-RitsuLib) dependency from **Releases** or Steam Workshop (requires game `>= 0.115.0` and `STS2-RitsuLib >= 0.6.18`).
2. For manual installation, create a lowercase `mods` folder in your `Slay the Spire 2` root directory and extract both mods into it.
3. Launch the game and enable `STS2-RitsuLib` and `STS2_WineFox` in the Mods menu.

---

## Project Structure

```text
STS2_WineFox/
├── Cards/
│   ├── WineFoxCard/            # WineFox cards (Basic / Common / Uncommon / Rare / Ancient / Token / WineFoxCardBase)
│   ├── MagicWineFoxCard/       # Magic WineFox cards (Basic / Common / Uncommon / Rare / SpellModifier / Token / MagicWineFoxSpellCard)
│   ├── CraftRecipeRegistry.cs  # Crafting recipe registry
│   ├── ICraftingCard.cs        # Crafting card marker interface
│   ├── WineFoxCardVarFactory.cs
│   └── WineFoxKeywords.cs      # Keyword ID constants
├── Character/                  # Character definitions, card/relic/potion pools, stories, and standee visuals
├── Combat/                     # In-combat HUD and wand runtime helpers
├── Commands/                   # Core commands (CraftCmd / MaterialCmd / MaterialPowerRegistry / StressCmd / MagicWineFoxSpellCmd)
├── Content/                    # Auto-registered keywords and character asset descriptors
├── Enchantments/               # Custom enchantments
├── Epoch/                      # Epoch unlock definitions
├── Events/                     # Custom events
├── Hooks/                      # Framework hooks
├── Mechanics/                  # Spell-chain interfaces, modifier state, cast listeners, preview & combat contexts
├── Network/                    # Multiplayer settings & standee synchronization
├── Nodes/                      # Attached combat nodes (spell slot bar, persistent power VFX, F8 debug VFX panel)
├── Patches/                    # Harmony runtime patches
├── Potions/                    # Custom potions and food
├── Powers/                     # Powers (WineFoxPower / MaterialPower / MaterialReactivePower / MagicWineFoxSpellSlotPower, etc.)
├── Relics/                     # Relics (including Sophisticated Backpack upgrade modules)
├── Rewards/                    # Custom rewards (boss spell-slot expansion, potion rewards)
├── Screens/                    # Custom UI screens (crafting codex, etc.)
├── Settings/                   # Mod settings pages, persistence store, and runtime sync
├── VFX/                        # Spell and power visual effects
├── STS2_WineFox/               # Godot export assets
│   ├── cards/                  # Card portraits (WineFox & Magic WineFox standard/flat)
│   ├── powers/                 # Power icons
│   ├── relics/                 # Relic icons
│   ├── ui/                     # UI and spell slot icons
│   └── localization/           # Localizations (zhs / eng / jpn / kor / mod_settings)
├── Const.cs                    # Global constants and asset paths
└── Main.cs                     # Mod entry point
```

---

## Development Guide & Public APIs

> This project uses **STS2-RitsuLib** attribute-driven auto-registration. `Main.cs` calls `ModTypeDiscoveryHub.RegisterModAssembly(Const.ModId, assembly)` on startup to automatically discover and register all annotated types.

### Auto-Registration Attributes

| Attribute | Purpose |
|-----------|---------|
| `[RegisterCharacter]` | Registers a character inheriting `ModCharacterTemplate<TCardPool, TRelicPool, TPotionPool>` |
| `[RegisterCard(typeof(TPool))]` | Registers a card to a pool (`WineFoxCardPool`, `MagicWineFoxCardPool`, `WineFoxTokenCardPool`, etc.) |
| `[RegisterCharacterStarterCard(typeof(TChar), count)]` | Adds a Basic card to a character's starting deck |
| `[RegisterRelic(typeof(TPool))]` | Registers a relic to a pool |
| `[RegisterCharacterStarterRelic(typeof(TChar))]` | Declares a character's starting relic |
| `[RegisterTouchOfOrobasRefinement(typeof(TUpgraded))]` | Declares starter relic refinement target |
| `[RegisterArchaicToothTranscendence(typeof(TTranscended))]` | Declares starter card transcendence target |
| `[RegisterPower]` | Auto-registers a Power type |
| `[RegisterOwnedCardKeyword(key, IconPath = ...)]` | Registers a mod-owned keyword and optional icon |
| `[RegisterNodeAttachment(typeof(TTarget), id, ...)]` | Attaches a Godot node to combat UI or creature nodes |

---

### WineFox (Materials / Craft / Stress) APIs

| Type / Interface | Description |
|------------------|-------------|
| `WineFoxCardBase` | Shared card base class providing asset profile lookup and helpers |
| `MaterialPowerRegistry` | Extensible material registry; addon mods can call `MaterialPowerRegistry.Register<T>()` during init to participate in `MaterialCmd.GainAllMaterials` |
| `MaterialCmd` | Material entry point: `GainMaterial<T>`, `GainMaterials`, `GainAllMaterials`, `LoseMaterial<T>`, `ConsumeAllMaterialsForSeries`, `ConsumeAllMaterialOfTypeForSeries<T>` |
| `CraftCmd` | Crafting entry point: `CanCraftAny`, `GetOptions`, `SelectOption`, `Craft`, `CraftIntoHand`, `CraftIntoHandMultipleFromSingleCost`, `TryConsumeMaterials`, plus turn/combat stat queries |
| `CraftRecipeRegistry` | Crafting recipe catalog (`All` / `TryGetRecipe`) with `CraftRecipe`, `CraftCost`, `CraftDeliveryMode`, and multiplayer constraints |
| `StressCmd` | Stress consumption entry point: `ConsumeOne(creature, source)` |
| `ICraftingCard` | Marker interface for crafting cards |
| `IMaterialEventListener` / `MaterialReactivePower` | Listeners/base power reacting to material gain and consumption events |
| `IStressConsumeListener` | Listener for Stress consumption events |

---

### Magic WineFox (Spell Slots / Load / Modifiers) APIs

| Type / Interface | Description |
|------------------|-------------|
| `MagicWineFoxSpellCard` | Base class for spells and modifiers inheriting `WineFoxCardBase`, exposing `Traits` (`SpellTraits`), `IsLoadable`, `PreviewDamage`, `PreviewBlock`, and `SpellIconPath` |
| `MagicWineFoxSpellCmd` | Single entry point for wand/slot operations: `EnsurePower`, `GetPower`, `Load`, `CastAll`, `CastOldest`, `ClearLoaded`, `ExpandPermanentSlots`, `GetPermanentBonusSlots`, `ResolveDefaultCapacity`, `DrawSpellsIntoHand`, `RefreshWandCardValues`, `GiveDoubleReleaseSigil` |
| `IMagicWineFoxSpellCard` | Castable spell contract: `Task CastAsSpell(MagicWineFoxSpellCastContext context)` |
| `IMagicWineFoxSpellModifierCard` | Standard spell modifier (applies to the immediately following spell): `void ApplyModifier(MagicWineFoxSpellModifierState modifiers)` |
| `IMagicWineFoxSpellLookBehindModifierCard` | Look-behind modifier affecting the nearest preceding spell in load order |
| `IMagicWineFoxSpellWandModifierCard` | Whole-release modifier applied across all spells during a release |
| `IMagicWineFoxSpellReverseModifierCard` | Reverse-traversal modifier that replays already-cast spells in reverse order |
| `IMagicWineFoxSpellCastListener` | Stage-ordered cast listener (`Order` via `SpellCastOrder`, `AllowMultiple`, `OnSpellCastAsync(SpellCastStage, MagicWineFoxSpellCastFrame)`) |
| `IMagicWineFoxSpellReleaseObserver` | Passive observer for `AfterSpellCastAsync` and `AfterSpellReleaseAsync` |
| `IMagicWineFoxSpellIconProvider` | Supplies the small slot/preview icon path (`SpellIconPath`) |
| `IChargeConsumer` | Marks cards that consume and convert `Charge` stacks |
| `ILimitedUseCard` / `ILimitedUseModifier` | Contracts for `Linger` multi-release spells and use-count modifiers |
| `ISpellSlotOffsetProvider` | Supplies additional spell-slot capacity offsets |

---

## Build Environment

| Dependency | Requirement |
|------------|-------------|
| Slay the Spire 2 | Game version `>= 0.115.0` |
| STS2-RitsuLib | Companion dependency `>= 0.6.18` |
| Godot | `4.5.1 Mono` (MegaDot PCK export) |
| .NET | `net10.0` |

Running `dotnet build STS2_WineFox.csproj` builds the DLL, exports the PCK, and deploys automatically to `{STS2Dir}\mods\STS2_WineFox\`.

---

## Credits

- Programmers: OLC, 灯火橘
- Balance & Card Design: IAmNotFood, 明风OuO, 晓月漓风, 末影酱安德Channel
- Card Art Production: 灯火橘, 钩ハ
- Spine Animation: Mr-susu呀, Vitech, 十一
- Artists: 穰雀, Linger铃, silly傻枭

---

## STAR

[![Star History Chart](https://api.star-history.com/svg?repos=LuoTianOrange/STS2_WineFox&type=Date)](https://star-history.com/#noodle-run/noodle&Date)

---

## Acknowledgements

- Thanks to [TartaricAcid (酒石酸菌)](https://github.com/TartaricAcid/WineFoxModel) for creating the adorable WineFox.
