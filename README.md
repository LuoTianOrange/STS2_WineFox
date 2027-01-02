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
    <b>简体中文</b> | <a href="README_EN.md">English</a>
  </div>
</div>

WineFox（酒狐）是一个出自于 Minecraft 模组 [车万女仆](https://modrinth.com/mod/touhou-little-maid) 的角色，现作为《杀戮尖塔 2》的自定义角色模组登场。模组目前包含 **酒狐（WineFox）** 与 **魔法酒狐（MagicWineFox）** 两位玩法截然不同的可玩角色，并附带专属事件、遗物、药水、食物与四语本地化（简体中文 / English / 日本語 / 한국어）。

---

## 角色介绍与核心玩法

### 1. 酒狐（WineFox）

<div align="center">
  <img src="https://images.steamusercontent.com/ugc/12487653452236818601/90911EE916170326B430E3DFBB39BD71D419A9BB/?imw=5000&imh=5000&ima=fit&impolicy=Letterbox&imcolor=%23000000&letterbox=false" alt="角色展示图 1" width="100%"/>
</div>

| 属性 | 数值 |
|------|------|
| 初始 HP | 80 |
| 初始金币 | 99 |
| 主题色 | `#ffaf50`（橙色） |
| 初始遗物 | 手摇曲柄（`HandCrank`）/ 进阶：神之手（`Deployer`） |
| 初始牌组 | 打击 ×4、防御 ×4、基础采掘 ×1、基础合成 ×1 |

#### 核心关键词
- **材料**（木板 / 圆石 / 铁锭 / 钻石）：基础与高级资源，用于合成装备或驱动资源消耗类强力卡牌。
- **合成**：根据当前持有的材料数量，展示可用配方并花费对应材料即时选择生成卡牌（包含剑、镐、护甲、盾牌以及精妙背包升级模块）。
- **应力 / 蒸汽 / 种植 / 挖掘**：通过卡牌获取材料时自动花费 1 层 **应力** 使本次材料翻倍；配合 **蒸汽**、**种植** 与 **挖掘** 组建稳定的资源产出引擎。
- **覆甲 / 交换 / 剑牌 / 食物**：提供回合末自动护甲、按卡牌稀有度兑换材料、剑牌联动以及可烹饪/烹饪后食物药水体系。

#### 玩法简述
围绕「**采集资源 → 应力翻倍 → 战中合成装备**」的循环展开。既可以在战斗中现场锻造木/石/铁/钻系列武器与防具滚起雪球，也可以走覆甲盾反、保留手牌爆发、资源倾泻或多人联机量产援护等多元构筑路线。

---

### 2. 魔法酒狐（MagicWineFox）

<div align="center">
  <img src="https://images.steamusercontent.com/ugc/9908360546731212253/915A1EC63FC59B3F25C6CC502FAC817BBCB9A634/" alt="角色展示图 2" width="100%"/>
</div>

| 属性 | 数值 |
|------|------|
| 初始 HP | 88 |
| 初始金币 | 99 |
| 主题色 | `#b66bff`（紫罗兰） |
| 初始遗物 | 学徒法杖（`MagicWineFoxWand`）/ 进阶：大师法杖（`MagicWineFoxMasterWand`） |
| 初始法术槽 | 基础 4 槽（击败 Boss 可永久扩容，与初始遗物解耦） |
| 初始牌组 | 能量弹 ×4、防御 ×4、魔力激发 ×1、快速装填 ×1 |

#### 核心关键词
- **装填**：将法术或法术修正放入法术槽；默认在回合结束时按槽位顺序依次结算。
- **释放**：立即触发法术槽内已装填的全部法术并清空槽位，部分卡牌与能力可增加**释放轮数**。
- **法术修正**：装入法术槽后本身不施放，而是修改目标法术的结算方式（如紧邻后续法术、前置法术、整轮法杖或逆向重放），可实现多重释放、增伤增盾、元素异常、连锁穿透等效果。
- **蓄能**：装填法术时累积的层数，可被特定卡牌消耗转化为格挡、伤害或额外收益。
- **滞留**：法术装填后可保留的释放次数，次数耗尽后才会移出法术槽。

#### 玩法简述
围绕类似法杖编程的「**装填构筑 → 修正链编排 → 爆发释放**」展开。通过合理排布法术与法术修正的先后顺序，自由拼接出高频连发、多段增幅、异常扩散、封存法术链或单回合大招爆发等流派。模组设置中支持在常规二次元与扁平双风格卡面之间自由切换（支持全局及单卡覆盖）。

---

## 安装指南

1. 在 **Releases** 或 Steam 创意工坊获取酒狐模组及对应版本的 [STS2-RitsuLib](https://github.com/BAKAOLC/STS2-RitsuLib) 前置（最低游戏版本 `0.115.0`，前置要求 `STS2-RitsuLib >= 0.6.18`）。
2. 若为手动安装，打开游戏根目录（`Slay the Spire 2`），创建小写 `mods` 文件夹，并将模组与前置解压放入其中。
3. 启动游戏并在模组列表中启用 `STS2-RitsuLib` 与 `STS2_WineFox`。

---

## 项目结构

```text
STS2_WineFox/
├── Cards/
│   ├── WineFoxCard/            # 酒狐卡牌（Basic / Common / Uncommon / Rare / Ancient / Token / WineFoxCardBase）
│   ├── MagicWineFoxCard/       # 魔法酒狐卡牌（Basic / Common / Uncommon / Rare / SpellModifier / Token / MagicWineFoxSpellCard）
│   ├── CraftRecipeRegistry.cs  # 合成配方注册表
│   ├── ICraftingCard.cs        # 合成卡标记接口
│   ├── WineFoxCardVarFactory.cs
│   └── WineFoxKeywords.cs      # 关键字常量定义
├── Character/                  # 双角色定义、卡池、遗物池、药水池、故事线与立绘配置
├── Combat/                     # 战斗内 HUD 与法杖运行时辅助
├── Commands/                   # 核心命令（CraftCmd / MaterialCmd / MaterialPowerRegistry / StressCmd / MagicWineFoxSpellCmd）
├── Content/                    # 关键字自动注册与角色资源描述符
├── Enchantments/               # 附魔效果
├── Epoch/                      # 纪元解锁配置
├── Events/                     # 自定义事件
├── Hooks/                      # 框架钩子
├── Mechanics/                  # 魔法酒狐法术链接口、修正状态、监听器、伤害/格挡预览与上下文
├── Network/                    # 多人设置/立绘同步
├── Nodes/                      # 战斗附加节点（法术槽条、持续能力特效、F8 调试特效预览面板等）
├── Patches/                    # Harmony 运行时补丁
├── Potions/                    # 自定义药水与食物
├── Powers/                     # 双方能力（WineFoxPower / MaterialPower / MaterialReactivePower / MagicWineFoxSpellSlotPower 等）
├── Relics/                     # 自定义遗物（含精妙背包升级模块）
├── Rewards/                    # 自定义奖励（如 Boss 法术槽扩容与药水奖励）
├── Screens/                    # 自定义界面（合成图鉴等）
├── Settings/                   # 模组设置页、配置存储与运行时同步
├── VFX/                        # 法术与能力特效
├── STS2_WineFox/               # Godot 导出资源目录
│   ├── cards/                  # 酒狐与魔法酒狐（常规 / 扁平）卡面
│   ├── powers/                 # 能力图标
│   ├── relics/                 # 遗物图标
│   ├── ui/                     # UI 与法术槽图标
│   └── localization/           # 多语言文本（zhs / eng / jpn / kor / mod_settings）
├── Const.cs                    # 全局常量与资源路径
└── Main.cs                     # Mod 入口与补丁/服务初始化
```

---

## 开发指南与公开接口

> 本项目基于 **STS2-RitsuLib** 的属性驱动自动注册机制。`Main.cs` 启动时调用 `ModTypeDiscoveryHub.RegisterModAssembly(Const.ModId, assembly)` 扫描程序集，所有带注册特性的类型都会自动发现并注册。

### 自动注册特性一览

| 特性 | 用途 |
|------|------|
| `[RegisterCharacter]` | 注册自定义角色（继承 `ModCharacterTemplate<TCardPool, TRelicPool, TPotionPool>`） |
| `[RegisterCard(typeof(TPool))]` | 注册卡牌至指定卡池（`WineFoxCardPool`、`MagicWineFoxCardPool`、`WineFoxTokenCardPool` 等） |
| `[RegisterCharacterStarterCard(typeof(TChar), count)]` | 将基础牌加入对应角色初始牌组 |
| `[RegisterRelic(typeof(TPool))]` | 注册遗物至指定遗物池 |
| `[RegisterCharacterStarterRelic(typeof(TChar))]` | 声明角色初始遗物 |
| `[RegisterTouchOfOrobasRefinement(typeof(TUpgraded))]` | 声明初始遗物的先古进阶替换关系 |
| `[RegisterArchaicToothTranscendence(typeof(TTranscended))]` | 声明基础卡的先古升华替换关系 |
| `[RegisterPower]` | 自动注册 Power 类型 |
| `[RegisterOwnedCardKeyword(key, IconPath = ...)]` | 注册模组专属关键字及可选图标 |
| `[RegisterNodeAttachment(typeof(TTarget), id, ...)]` | 将自定义 Godot 节点附加到战斗 UI 或生物节点上 |

---

### 酒狐（材料 / 合成 / 应力）核心接口

| 类型 / 接口 | 说明 |
|-------------|------|
| `WineFoxCardBase` | 模组通用卡牌基类，封装资源路径解析、关键字与通用辅助 |
| `MaterialPowerRegistry` | 扩展材料注册表；联动模组可在初始化阶段调用 `MaterialPowerRegistry.Register<T>()` 注册自定义 `MaterialPower` 子类，参与 `MaterialCmd.GainAllMaterials` 等批量流程 |
| `MaterialCmd` | 材料操作入口：`GainMaterial<T>`、`GainMaterials`、`GainAllMaterials`、`LoseMaterial<T>`、`ConsumeAllMaterialsForSeries`、`ConsumeAllMaterialOfTypeForSeries<T>` |
| `CraftCmd` | 合成流程入口：`CanCraftAny`、`GetOptions`、`SelectOption`、`Craft`、`CraftIntoHand`、`CraftIntoHandMultipleFromSingleCost`、`TryConsumeMaterials` 及本回合/本场合成与材料计数查询 |
| `CraftRecipeRegistry` | 合成配方表（`All` / `TryGetRecipe`），定义配方产物 `CraftRecipe`、`CraftCost`、`CraftDeliveryMode` 与多人约束 |
| `StressCmd` | 应力消耗入口：`ConsumeOne(creature, source)` |
| `ICraftingCard` | 标记具有合成能力的卡牌 |
| `IMaterialEventListener` / `MaterialReactivePower` | 监听材料获取与消耗事件，用于实现资源响应类能力 |
| `IStressConsumeListener` | 监听应力消耗事件 |

---

### 魔法酒狐（法术槽 / 装填 / 法术修正）核心接口

| 类型 / 接口 | 说明 |
|-------------|------|
| `MagicWineFoxSpellCard` | 魔法酒狐法术/修正卡基类，继承 `WineFoxCardBase`，提供 `Traits`（`SpellTraits`）、`IsLoadable`、`PreviewDamage`、`PreviewBlock`、`SpellIconPath` |
| `MagicWineFoxSpellCmd` | 法术槽与释放唯一入口：`EnsurePower`、`GetPower`、`Load`、`CastAll`、`CastOldest`、`ClearLoaded`、`ExpandPermanentSlots`、`GetPermanentBonusSlots`、`ResolveDefaultCapacity`、`DrawSpellsIntoHand`、`RefreshWandCardValues`、`GiveDoubleReleaseSigil` |
| `IMagicWineFoxSpellCard` | 可释放法术接口：`Task CastAsSpell(MagicWineFoxSpellCastContext context)` |
| `IMagicWineFoxSpellModifierCard` | 标准法术修正接口（作用于紧随其后的下一张法术）：`void ApplyModifier(MagicWineFoxSpellModifierState modifiers)` |
| `IMagicWineFoxSpellLookBehindModifierCard` | 前置修正接口：作用于装填顺序中位于自身之前、最近的一张法术 |
| `IMagicWineFoxSpellWandModifierCard` | 整轮修正接口：释放开始时统一结算，持续作用于本次释放中的所有法术 |
| `IMagicWineFoxSpellReverseModifierCard` | 逆序重放修正接口：触发时倒序重放此前已释放的法术，后方法术留在槽中 |
| `IMagicWineFoxSpellCastListener` | 修正符在施放生命周期各阶段（`SpellCastStage`）挂载逻辑的监听器接口，包含 `Order`（见 `SpellCastOrder`）、`AllowMultiple` 与 `OnSpellCastAsync` |
| `IMagicWineFoxSpellReleaseObserver` | 被动监听单次法术施放完成（`AfterSpellCastAsync`）或整轮释放完成（`AfterSpellReleaseAsync`），不参与修正排序 |
| `IMagicWineFoxSpellIconProvider` | 提供法术槽与悬停预览中显示的法术小图标路径（`SpellIconPath`） |
| `IChargeConsumer` | 声明卡牌对「蓄能」层数的消耗与转化 |
| `ILimitedUseCard` / `ILimitedUseModifier` | 声明「滞留」次数有限的法术及其次数修正 |
| `ISpellSlotOffsetProvider` | 为法术槽容量提供额外偏移量（如遗物或能力） |

---

### 添加新卡牌 / Power 简要流程

1. **新增卡牌**：
   - 酒狐卡牌放于 `Cards/WineFoxCard/{Rarity}/`，继承 `WineFoxCardBase`，标注 `[RegisterCard(typeof(WineFoxCardPool))]`（Token 牌使用 `WineFoxTokenCardPool` 且 `showInCardLibrary: false`）。
   - 魔法酒狐法术/修正牌放于 `Cards/MagicWineFoxCard/{Rarity|SpellModifier}/`，继承 `MagicWineFoxSpellCard`，实现 `IMagicWineFoxSpellCard` 或对应 `IMagicWineFoxSpellModifierCard` 子接口，标注 `[RegisterCard(typeof(MagicWineFoxCardPool))]`。
   - 在 `Const.Paths` 补充卡面（及法术图标）路径，将图片放入 `STS2_WineFox/cards/`（魔法酒狐同时提供 `magic_common/` 与 `magic_flat/`）。
   - 在 `STS2_WineFox/localization/{zhs,eng,jpn,kor}/cards.json` 补齐四语 `title` 与 `description`（数值建议使用 `{VarName:diff()}` 动态占位符）。
2. **新增 Power**：
   - 在 `Powers/` 创建继承 `WineFoxPower`（或 `MaterialPower` / `MaterialReactivePower`）的类，标注 `[RegisterPower]`。
   - 在 `Const.Paths` 注册图标路径，并在四语 `powers.json` 中补充 `title`、`description`（纯文本）与 `smartDescription`（支持 `{Amount}` 等动态变量）。

---

## 环境配置

| 依赖 | 说明 |
|------|------|
| Slay the Spire 2 | 游戏版本 `>= 0.115.0` |
| STS2-RitsuLib | 仓库子目录 / 同级前置，版本 `>= 0.6.18` |
| Godot | `4.5.1 Mono`（MegaDot 导出 PCK） |
| .NET | `net10.0` |

执行 `dotnet build STS2_WineFox.csproj` 后会自动编译 DLL、导出 PCK 并部署至 `{STS2Dir}\mods\STS2_WineFox\`。

---

## 作者

- 程序员：OLC，灯火橘
- 数值策划，卡牌设计：IAmNotFood，明风OuO，晓月漓风，末影酱安德Channel
- 卡面制作：灯火橘，钩ハ
- Spine动画：Mr-susu呀，Vitech，十一
- 画师：穰雀，Linger铃，silly傻枭

---

## STAR

[![Star History Chart](https://api.star-history.com/svg?repos=LuoTianOrange/STS2_WineFox&type=Date)](https://star-history.com/#noodle-run/noodle&Date)

---

## 鸣谢

- 感谢 [酒石酸菌](https://github.com/TartaricAcid/WineFoxModel) 创作了可爱的酒狐
