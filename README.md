# SPT-InRaidRepair

[English](README.en.md) · [贡献与参考指南](Contribution.md) · [许可证 MIT](LICENSE)

适用于 **SPT 4.1.6** 的《逃离塔科夫》战局内维修模组，由白丝小猫娘编写与维护。它不会修改 `items.json`、物品模板、商人或玩家存档文件；所有玩法都在客户端完成，并沿用游戏自身的耐久/维修套件/技能/卢布数据。

> 界面语言：简体中文 / English（自动跟随游戏语言）。
>
> 适用环境：EFT 0.16.9.5.40743（build 731d7a2）、SPT 4.1.6、BepInEx 5.4.23.5（64 位）、单机模式。

## 功能一览

- **可修物品**：防弹衣（护甲）、头盔、面具/面罩（`FaceCover`）、防弹插板、枪械（全部 `Weapon`；不含近战、武器配件）。只对自己携带的物品生效，位置不限：装备栏、口袋、胸挂、背包、安全箱。
- **右键菜单**：对可修物品右键，游戏原生右键菜单中的「修理」条目会变为可用；点击后打开本模组的维修窗口，由滑块选择免费、卢布或维修套组方式（不会进入原版维修流程，也不会一键修满）。
- **滑块与实时预览**：弹出小窗口，拖动滑块选择修复量；实时显示修理后的当前耐久/上限、实际恢复量、上限损耗、卢布价格、维修套件消耗、经验与免费剩余次数/冷却。确认后立即完成，没有读条。
- **拖拽维修套件**：把兼容的维修套件拖到可修物品上——
  - 目标为护甲、头盔或面具/面罩时，整组一起处理：物品本体和装在它上面的可修部件（插板、面罩等）会一起计算、显示与修复；
  - 套件资源足够完全修复时，直接扣除套件资源完成整修，不弹窗；
  - 资源不足时，打开滑块窗口，修复量上限限制为套件付得起的量；完全付不起则只提示原因。
  - 带勾（战局内拾取）和不带勾（局外带入）的维修套件同样有效，只看套件类型与剩余资源。
- **三类结算**（可分别开关）：
  - **免费修理**：无经验、更高的耐久上限损耗倍率、按物品冷却、每局次数上限；
  - **卢布修理**：先扣身上的实体卢布（自动拆整叠、找零），不足再扣仓库卢布；
  - **维修套件**：扣除套件自身的维修资源（`RepairKitComponent.Resource`）；**不损耗被修物品的耐久上限**。
- **套件对应关系**：护甲维修套件 → 护甲 / 头盔 / 面具与面罩 / 防弹插板；武器维修套件 → 枪械。不能混用；以套件自身的 `CanRepair` 与策略类型为准。整组修理时只处理该套件能修的部件。
- **技能**：
  - 武器保养（`WeaponTreatment`）：枪械；
  - 轻甲（`LightVests`）或重甲（`HeavyVests`）：按护甲的 `ArmorType`（轻/重）对应；头盔、面具/面罩与插板按自身护甲类型归类；
  - 智力（`Intellect`）：对全部修理提供较小的全局加成；
  - 对应技能与智力的等级共同降低上限损耗、卢布价格与套件消耗（默认合计减免上限 50%）。
- **经验**：按实际恢复的耐久给对应技能经验；智力获得一份小额经验。每件物品每局与每局总计分别设经验上限。免费修理不给经验。
- **范围**：只在战局内出现；耐久已满不出现入口；耐久为 0 可以修。只能修自己的物品（背包/容器/地面/仓库中的物品不会出现入口，拖拽也只接受自己携带的目标）。
- **不修改存档文件、不新增持久化**：免费冷却/次数、经验上限等运行状态只保存在内存中，新战局自动重置；耐久、上限、套件资源、卢布与技能变化完全通过游戏正常的战局存档流程保存。兼容 Fika？未做支持，见「限制与未验证内容」。

## 安装

1. 先完全退出游戏和服务端，并备份现有 `BepInEx\plugins\InRaidRepair\` 与 `SPT_Runtime\user\mods\InRaidRepair\`（如果有）。
2. 把发布文件放到：

   ```text
   <游戏目录>\BepInEx\plugins\InRaidRepair\InRaidRepair.Client.dll
   <游戏目录>\SPT_Runtime\user\mods\InRaidRepair\InRaidRepair.dll
   <游戏目录>\SPT_Runtime\user\mods\InRaidRepair\package.json
   <游戏目录>\SPT_Runtime\user\mods\InRaidRepair\config.json
   ```

3. 启动服务端与游戏。第一次加载客户端时会在 `BepInEx\plugins\InRaidRepair\config.json` 生成默认设置（服务端的 `config.json` 只是随包占位文件，目前没有玩法设置；玩法设置全部在客户端）。
4. 可选：需要游戏内改设置时请启用 **BepInEx ConfigurationManager**（`F12`）。

### 卸载

退出游戏后删除这两个文件夹即可（先备份其中自建的配置）：

```text
<游戏目录>\BepInEx\plugins\InRaidRepair\
<游戏目录>\SPT_Runtime\user\mods\InRaidRepair\
```

模组不向 `items.json` 或玩家存档写入额外字段，因此无需清理数据。

## 使用方法

1. 进入战局，打开背包/装备界面并找到自己的可修物品（护甲、头盔、面具/面罩、插板、枪械）。组内任意部件耐久不满时，右键护甲/头盔/面具会整组修理；插板本身仍可单独右键修理。
2. 左键点击「修理」：本模组会打开自己的维修窗口。窗口顶部的标签用于选择结算方式（只列已启用的方式）：
   - **免费修理**：无需卢布和套件；受冷却与每局次数限制；不给经验；上限损耗倍率为 2.0。
   - **卢布修理**：按实际恢复量与物品基础价计价；卢布不足时无法确认。
   - **维修套组**：列出自己携带、与目标兼容且仍有资源的维修套件；选定后才会显示该套件的消耗与上限。
3. 在滑块窗口里拖动滑块（默认拉到最大可修量）。窗口实时显示：
   - 当前耐久与当前上限 → 修理后的耐久与上限；
   - 实际恢复量、上限损耗、实际费用（卢布或套件资源）、可获得的经验；
   - 当前方式的限制（冷却、每局剩余次数、余额不足、套件资源不足等）。
4. 点击「确认修理」立即生效；点击「取消」、按 `Esc` 或点击窗口外空白处关闭窗口，不扣任何东西。
5. 也可以直接把维修套件从背包拖到可修物品上：护甲/头盔/面具会连同其上的可修部件整组处理；资源够整修就直接修满并弹出提示；只够部分修理就打开滑块窗口并自动把滑块上限压到付得起的量。

### 小提示 / 常见现象

- 右键/拖拽入口只在**战局内**出现，仓库、藏身处与主菜单都不会出现。
- 物品已被修满、耐久上限等于当前耐久时不出现入口。
- 如果右键自己的可修物品后没有出现「修理」条目：先确认当前在战局内、物品耐久未满且仍在自己的携带栏中；也可把 `General.DebugLog` 设为 `true`，右键一次后把含 `[Repair]` 的 `BepInEx\LogOutput.log` 发给作者排查（正常时会出现 `Native Repair menu entry activated`）。
- 启用后若界面文案不是中文：把配置里的 `General.Language` 改为 `zh` 或 `en`（`auto` 跟随游戏语言），等待下一次刷新即可。
- 想重置配置：退出游戏后删除 `BepInEx\plugins\InRaidRepair\config.json`，下次启动会重新生成默认值。

## 规则与公式

所有数值都可在配置中修改。默认值如下。

### 耐久上限损耗（仅免费与卢布修理）

令：

- `B` = 对应技能等级（枪械→武器保养；护甲/头盔/插板→轻甲或重甲，按物品护甲类型）；`I` = 智力等级；
- `S = 1 − min(MaxSkillReduction, B × SkillReductionPerLevel + I × IntellectReductionPerLevel)`，默认 `S = 1 − min(50%, 0.01×B + 0.0025×I)`；
- `T` = 物品模板原始耐久上限（`RepairableComponent.TemplateDurability`，是模板值，不随使用降低）；
- `M0` = 当前耐久上限，`D0` = 当前耐久；滑块选择的名义修复量 `R ∈ [0, M0 − D0]`；
- `k` = 本次修理的损耗率：免费 `BaseMaxLossRate × Free.DurabilityLossMultiplier × S`，卢布 `BaseMaxLossRate × S`，维修套件 `0`；
- `Lmax` = 上限最多还能损失的量 = `max(0, M0 − max(MinFloorPoints, T × MinRemainingMaxRatio))`。

损耗按**实际恢复的耐久 `A`** 计算。先按“修到新上限为止”的平衡关系求实际恢复量：

- `A = min(R, (M0 − D0) ÷ (1 + k))`
- `L = k × A`
- 若 `L > Lmax`（耐久地板限制）：`L = Lmax`，`A = min(R, (M0 − D0) − L)`

最终 `M1 = M0 − L`，`D1 = min(D0 + A, M1)`，**实际恢复量 `A = D1 − D0`**。因此免费/卢布修理在滑块拉满时，若上限因损耗下降，当前耐久会停在新上限；`A` 是最终真正恢复的耐久。维修套件的 `k = 0`，所以 `A = R`、`L = 0`。计价、经验、套件消耗都使用这个 `A`；卢布价格分母也始终使用原始模板上限 `T`。

> 默认：基础损耗率 3%，免费倍率 ×2，最低保留原始上限的 10%（且至少 1 点）。只有免费与卢布修理会降低上限；套件与技能都不能让上限提高，只能减少之后的损耗。

### 整组修理（多部件）

- 带插板的护甲、带头盔附件的头盔、面具/面罩，都按“一整个目标”修理：候选部件是本体加上 `GetItemComponentsInChildren<RepairableComponent>()` 找到的全部可修子件；枪械只处理枪本体（不修武器配件）。
- 各部件分别拥有自己的 `M0、D0、T`，先按上面的公式独立计算（因此每个部件的 10% 地板保护互不影响，也不会拿整组的总耐久去套单个部件），再汇总价格、套件消耗与经验。卢布价格按每个部件自己的 `Template.CreditsPrice ÷ 该部件 T × 该部件实际恢复量` 求和。
- 滑块值 `R` 是整组的目标恢复量；按各部件当前缺失耐久占比分配到各部件（最后一部件吸收舍入误差），再各自计算实际恢复量。如果其中某部件受地板保护不能再掉上限，剩余额度仍会分配给其他部件。
- 维修套件按 `RepairKit.CanRepair(子件)` 与套件策略类型过滤部件；套件不支持的部件会保留原样。整组修理仍不损耗任何部件的耐久上限。
- 价格、经验上限、免费冷却/次数和经验上限键都按你右键或拖拽的目标物品（例如整件护甲）的 `Id` 计。

### 卢布价格

- 优先使用物品模板基础价：`ceil(Template.CreditsPrice ÷ T × A × Roubles.PriceFactor × S)`；
- 若模板基础价缺失或不为正：`ceil(A × Roubles.FallbackPricePerPoint × S)`。
- 默认 `PriceFactor = 0.30`、`FallbackPricePerPoint = 150`。
- 结算顺序：先扣自己携带的全部卢布堆（装备栏/口袋/胸挂/背包/安全箱），仍不足时再扣仓库卢布；会按叠数拆分整叠，扣完的堆自动从所在容器移除。余额不足时无法确认。

### 维修套件消耗

- `套件消耗 = A × Kit.ConsumptionPerDurability × S`，直接写入 `RepairKitComponent.Resource`（不会低于 0）。
- 默认 `ConsumptionPerDurability = 1.0`，即恢复 1 点耐久消耗 1 点套件资源；技能可降低消耗。
- 拖拽整修时，套件需要能支付整修的全部消耗，否则改为打开限制上限的滑块窗口。

### 经验

- 免费：`0` 经验。
- 卢布 / 维修套件：`基础经验 = A × Xp.PerDurability`（默认 1:1）。
- 同时受 `Xp.PerItemPerRaidCap`（每件物品每局上限，默认 10）和 `Xp.PerRaidCap`（本局总计上限，默认 30）限制；先扣可用额度再结算。
- 对应技能获得基础经验；智力额外获得 `基础经验 × Xp.IntellectShare`（默认 20%）。默认不把智力那一份计入上面两个基础经验上限。
- 经验通过游戏自身的 `Skill.OnTrigger(SkillManager.SkillProgress, …)` 流程发放，遵循游戏的技能进度/倍率/日志行为。

### 免费限制

- 冷却按物品实例记录在内存中（默认 180 秒，从上一次免费修理完成起算）；
- 每局最多免费 3 次（跨物品合计）；
- 免费修理不给经验；
- 冷却/次数在离开并进入新战局后重置。

## 配置

文件位置：`BepInEx\plugins\InRaidRepair\config.json`（首次加载自动生成）。也可以在游戏内用 **F12 ConfigurationManager** 修改。

- JSON 字段与 ConfigurationManager 中的设置一一对应；任一方式修改都会写回另一处。
- 外部直接编辑 JSON 会立即生效（插件每 0.5 秒检查文件修改时间）；修改后不需要重启或重开战局，下一次预览/确认就用新值。
- JSON 解析失败时插件会保留原设置并在 BepInEx 日志里报错；下次保存时会被覆盖。
- `General.DebugLog` 打开后会把每次预览/成功/失败的细节写进 `BepInEx\LogOutput.log`，排错用。
- `General.Language`：`auto`（跟随游戏语言）| `zh` | `en`。

默认 JSON：

```json
{
  "General": { "Enable": true, "Language": "auto", "DebugLog": false },
  "Free": {
    "Enabled": true,
    "DurabilityLossMultiplier": 2.0,
    "CooldownSeconds": 180.0,
    "MaxPerRaid": 3
  },
  "Roubles": {
    "Enabled": true,
    "PriceFactor": 0.3,
    "FallbackPricePerPoint": 150.0
  },
  "Durability": {
    "BaseMaxLossRate": 0.03,
    "MinRemainingMaxRatio": 0.1,
    "MinFloorPoints": 1.0,
    "SkillReductionPerLevel": 0.01,
    "IntellectReductionPerLevel": 0.0025,
    "MaxSkillReduction": 0.5
  },
  "Kit": { "Enabled": true, "ConsumptionPerDurability": 1.0 },
  "Xp": {
    "Enabled": true,
    "PerDurability": 1.0,
    "IntellectShare": 0.2,
    "PerItemPerRaidCap": 10.0,
    "PerRaidCap": 30.0
  }
}
```

| 字段 | 默认 | 含义 |
|---|---:|---|
| `General.Enable` | `true` | 模组总开关；关闭后不接管原生右键修理入口、不处理拖拽、不打开对话框 |
| `General.Language` | `auto` | `auto` / `zh` / `en` |
| `General.DebugLog` | `false` | 详细日志 |
| `Free.Enabled` | `true` | 启用免费修理 |
| `Free.DurabilityLossMultiplier` | `2.0` | 免费修理的上限损耗倍率 |
| `Free.CooldownSeconds` | `180` | 每件物品免费冷却秒数 |
| `Free.MaxPerRaid` | `3` | 每局免费总次数 |
| `Roubles.Enabled` | `true` | 启用卢布修理 |
| `Roubles.PriceFactor` | `0.3` | 卢布价格系数 |
| `Roubles.FallbackPricePerPoint` | `150` | 模板无基础价时每点耐久的替代价格 |
| `Durability.BaseMaxLossRate` | `0.03` | 每点实际恢复耐久的基础上限损耗率 |
| `Durability.MinRemainingMaxRatio` | `0.1` | 原始模板上限的最低保留比例（地板） |
| `Durability.MinFloorPoints` | `1` | 地板至少不低于该点数 |
| `Durability.SkillReductionPerLevel` | `0.01` | 对应技能每级减少的损耗/价格/套件消耗比例 |
| `Durability.IntellectReductionPerLevel` | `0.0025` | 智力每级减少的上述比例 |
| `Durability.MaxSkillReduction` | `0.5` | 技能合计最多减免 50% |
| `Kit.Enabled` | `true` | 启用维修套件修理（含右键与拖拽） |
| `Kit.ConsumptionPerDurability` | `1.0` | 每恢复 1 点耐久消耗的套件资源 |
| `Xp.Enabled` | `true` | 允许卢布/套件修理给经验 |
| `Xp.PerDurability` | `1.0` | 每恢复 1 点耐久的基础经验 |
| `Xp.IntellectShare` | `0.2` | 智力分得的基础经验比例 |
| `Xp.PerItemPerRaidCap` | `10` | 每件物品每局的基础经验上限 |
| `Xp.PerRaidCap` | `30` | 每局总计基础经验上限 |

> 所有配置值会在使用前做范围保护（负数/NaN 不会造成增加耐久或负扣款）；若把数值改得极端，请自行确认结果符合预期。

## 从源码构建

前置：.NET SDK（开发时使用 `11.0.100-preview.7`）、SPT 4.1.6 服务端运行时与 BepInEx 5 游戏目录。工程**不会**把 SPT 或游戏的程序集复制到输出目录。

```powershell
# 服务端（根目录工程，目标 net10.0）
dotnet build .\InRaidRepair.csproj -c Release -p:SptDir="E:\Escape From Takov\SPT_Runtime"

# 客户端（目标 netstandard2.1，BepInEx 5）
dotnet build .\client\InRaidRepair.Client\InRaidRepair.Client.csproj -c Release -p:GameDir="E:\Escape From Takov"
```

- `SptDir` 默认 `..\SPT_Runtime`，`GameDir` 默认从客户端工程向上四级；目录结构不同请用参数覆盖。
- 客户端需要游戏目录下的 `BepInEx\core\BepInEx.dll`、`0Harmony.dll` 及 `EscapeFromTarkov_Data\Managed\` 中的 `Assembly-CSharp.dll`、`Comfort.dll`、`Newtonsoft.Json.dll`、`UnityEngine*.dll`；均以 `Private=false` 引用，运行时由游戏提供。
- 服务端输出在根目录 `bin\Release\`（`InRaidRepair.dll`、`package.json`、`config.json`、文档、`LICENSE`）。客户端输出在 `client\InRaidRepair.Client\bin\Release\InRaidRepair.Client.dll`。
- SPT 4.1.6 通过程序集内的 `IModMetadata` 实现识别服务端 mod；`package.json` 用于展示/打包信息。

## 工程结构

```text
InRaidRepair.csproj               服务端工程（net10.0，不含客户端源码）
Mod.cs                            服务端 IOnLoad + IModMetadata（仅日志/元数据）
package.json, config.json         发布元数据；服务端 config.json 为占位
LICENSE, README.md, README.en.md, Contribution.md
client/InRaidRepair.Client/
  InRaidRepair.Client.csproj      客户端工程（netstandard2.1，BepInEx 5）
  Plugin.cs                       BepInPlugin 入口：加载/清理 Harmony、生命周期、UI 绘制、配置计时
  Patches.cs                      原生 Repair 右键条目启用/拦截、拖拽目标解析与套件修理、拖拽高亮的 Harmony 补丁
  RepairService.cs                纯计算 + 结算：资格、套件匹配、报价、扣卢布/套件/耐久/上限、经验、免费状态
  RepairDialog.cs                 IMGUI 滑块预览窗口、方式标签页、套件列表、提示与本地化字体
  ModConfig.cs                    BepInEx ConfigEntry 与 JSON 文件双向同步
  Localization.cs                 中英文文案、语言选择、物品/技能/方式显示名
```

### 客户端侧关键点（给维护者）

- 右键入口：Harmony Postfix `ItemContextInteractionsSwitcher.IsActive` / `IsInteractive`，当战局内、配置启用、玩家自己的受支持物品组内有损坏部件且上下文不是 `RepairItemContext` 时，让原生 `EItemInfoButton.Repair` 可用（不再要求物品已检查，也不限制背包界面类型）；`BaseItemContextInteractions.ExecuteInteractionInternal` 的 Prefix 在该按钮点击时拦截并打开自己的 `RepairDialog`。菜单构建、原生「修理」按钮文案和重绘交给游戏；不新增 `DynamicContextInteraction`，不创建自定义 UGUI 按钮。该入口思路与三个 Harmony 切入点参考了旧版 In-Raid Repair 对原生 Repair 按钮的启用/拦截方式；具体补丁代码由本项目自行编写，未复制其源代码。
- 原生拖拽使用的 `RepairItemContext` 不在此入口启用范围内；拖拽仍走 `ItemView.ProcessItem` 的自有路径。
- 拖拽：Harmony Prefix `ItemView.ProcessItem` 在原生容器接收/取消之前处理携带的 `RepairKit`；目标物品视图由 `pointerEnter`、`pointerCurrentRaycast` 以及鼠标位置处的 `EventSystem.RaycastAll` 多路解析，优先选第一个兼容的可修目标，修复拖拽时偶尔丢失目标的问题；`CanInteract` 在兼容目标上强制返回 `true` 以允许高亮；`dragItemContext.DragCancelled()` 取消原生拖放。
- 维修范围：`Armor`、`Headwear`、`ArmorPlate`、`FaceCover` 都继承自 `ArmoredEquipment`；枪械必须是 `Weapon`（近战 `Knife` 不继承 `Weapon`，因此被排除）。维修数据来自 `RepairableComponent.Durability/MaxDurability`。`RepairService.GetRepairParts` / `CollectRepairComponents` 负责护甲/头盔/面具的整组部件收集与去重，`RepairPartQuote` 保存每个部件自己的上限地板、价格、恢复量与损耗；`ComputeQuote` 汇总为整组 `RepairQuote`，`ApplyQuote` 再逐件写回。枪械只使用自身的 `RepairableComponent`。
- 技能经验：`Skill.OnTrigger(profile.Skills.SkillProgress, amount)`；不直接改文件。运行状态只在内存中，雷同原生拖拽/菜单的对象生命周期，战局切换时 `ResetRaidState()`。
- **不读写 `.env`、Token、玩家 profile 文件或 `items.json`。**

## 限制与未验证内容

- **只支持单机（离线）模式**；不承诺 Fika 联机。Fika 未安装也未测试。如果安装 Fika，本模组没有专门同步逻辑，客户端本地修改可能造成不同步；请勿在联机使用后反馈“无效”。
- **与 SAIN、SVM、NoInsureFilter、KmyTarkovApi、ConfigurationManager 等的兼容性**：开发机环境同时装有这些模组，启动加载未报错；但没有做每个模组的专项交互回归测试。若你的组合出现冲突，请附带 `BepInEx\LogOutput.log` 与复现步骤报告。
- **验证状态（2026-12-19）**：
  - 已完成：服务端 Release 编译；客户端 Release 编译（多部件整组修复版 0 错误、9 个 CS0618 警告）；服务端通过 SPT 4.1.6 ModValidator 加载并写入加载日志；客户端由 BepInEx 加载、Harmony 补丁成功应用、默认配置生成。右键修复版（客户端 DLL 58,368 字节，SHA-256 `22B50C4882186562…`）在 17:01 左右成功加载；修复后的右键入口曾由用户在战局内验证：插板可右键修理、枪械拖拽可修、右键入口当时仍缺失。
  - **本次多部件整组修复版**：新增枪械/头盔/面具右键入口、带插板护甲的整组报价与修复、部件明细预览及面具/面罩支持；客户端 DLL 60,928 字节，SHA-256 `9266585106700944…`，已重新编译并部署。17:46 的 BepInEx 日志确认 `Loading [InRaidRepair 1.0.0]`、`Harmony patches applied.` 与 KmyTarkovConfiguration 的 `CRC32:63F95BC9`，启动日志没有 InRaidRepair 异常。**尚未完成**：本次版本在战局内对枪械右键、带插板护甲整件修复、头盔/面具/面罩及多部件滑块预览的真实人工回归；自动化桌面工具对游戏窗口的访问授权请求仍然超时，未能进入战局操作。请按上面的「使用方法」自测并先备份存档。
  - 使用 `InGameStatus.InRaid` 会触发游戏程序集的 CS0618 “已过时”编译警告（9 处），目前仍能正常工作；若未来 SPT 更新引入更严格的战局判断 API，需要替换。
- 本模组的滑块窗口为 Unity IMGUI 运行时绘制（非原生 UI Prefab），字体使用系统动态字体（微软雅黑/黑体/Arial），在 4K 或非标准 HUD 缩放下的精确外观未做广泛测试。
- 免费冷却基于 `Time.time`（正常游戏时间），不跨战局/不跨进程持久化；重连或异常退出可能让本局免费次数重置——这是内存态设计，避免写入玩家存档。
- 卢布扣款的极端情形（容器拒绝移除已扣空的堆）会尝试把堆置 0 并刷新，极少数情况下可能留下 0 数量堆而不是被删除；不影响正常游戏存档格式，但请报告。
- 研发环境为简体中文 Windows + SPT 4.1.6；没有做 Linux/Wine、其他游戏版本或 EFT 更新后的兼容验证。

## 备份与回滚（作者自用说明）

- 部署前若目标目录存在，先整个复制到 `E:\Escape From Takov\work\backup\inraidrepair-deploy-<时间戳>\`。本仓库不包含或修改任何游戏原始 DLL、安全校验/hook/签名校验。
- 回滚：删除安装章节里的两个模组目录，再重启游戏即可；如果之前有备份，把备份目录放回原位。
- 部署后回滚不需要改动 `items.json` 或玩家存档。

## 许可、参考来源与特别感谢

本项目以 [MIT License](LICENSE) 发布，Copyright © 2026 白丝小猫娘 `<whitesocks_crs@outlook.com>`。

### 参考项目

- 仓库：[WYYQWQ-1 / InRaidRepair](https://github.com/WYYQWQ-1/InRaidRepair)
- 旧版名称与作者：In-Raid Repair v1.1.1，作者 **Kirisame dish**
- 上游许可：**MIT License**，Copyright © 2026 Kirisame dish

### 借鉴了什么

阅读上游源码后，本项目在以下行为设计上参考了它，并在自己的实现中重新编写代码：

- **右键入口**：让游戏原生的 `EItemInfoButton.Repair` 在战局内重新可用，再拦截点击并打开自己的维修界面。对应的三个 Harmony 切入点是 `ItemContextInteractionsSwitcher.IsActive`、`ItemContextInteractionsSwitcher.IsInteractive` 与 `BaseItemContextInteractions.ExecuteInteractionInternal`。
- **整组修复的范围**：枪械只处理自身；护甲、头盔和面具/面罩类物品连同安装在其中的可修部件（如防弹插板、面罩）一起处理。

### 本项目自行实现的部分

修复滑块与即时预览、多部件报价与逐部件上限地板、技能对上限损耗/价格/套件消耗的减免、智力经验加成、免费修理的冷却/次数限制与更高损耗、卢布“先身上后仓库”的付款顺序、拖拽目标的多路解析、双语 IMGUI 界面与配置双向热加载等，均由本项目自行设计实现。项目源代码由本项目自行编写；没有复制上游的源文件、整段函数、独立模块、二进制文件或资源，也没有包含旧版的便携维修套件/商人商品模块。少量与上游字面相同的短语句是完成相同引擎 API 调用的通用写法（如设置 `SuccessfulResult.New`、遍历 `RepairableComponent`、刷新物品显示）。

`Reference: logic inspired by WYYQWQ-1 / InRaidRepair (In-Raid Repair by Kirisame dish)`

### 特别感谢

特别感谢 **Kirisame dish** 编写并开源旧版 In-Raid Repair。这份公开分享为本项目的右键入口与整组修复设计提供了重要参考；也感谢 SPT、BepInEx 与开源社区的所有作者和贡献者。

> 如果你也想在自己的项目中参考本项目，请先阅读 [Contribution.md](Contribution.md) 中的引用、致谢与许可说明。工程约定与结构还参考了 SPT-NoInsureFilter、SPT-NoMagDebuff 等仓库。游戏与 SPT 的版权归各自权利人所有。
