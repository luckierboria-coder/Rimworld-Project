# 4磅活铁烧夷弹

简体中文 · 1.0.2 支持 CE 通用弹药，制作台显式注册。实机验证待完成。

English · 1.0.2 adds CE generic ammo compatibility and explicit workbench registration. In-game verification pending.

RimWorld **1.7** 独立 Mod：为 **Tasty Armory** 的 **四磅炮（4-pounder cannon）** 新增第 4 种可切换弹药 **活铁烧夷弹（Bioferrite Incendiary Shell）**，专为 **Combat Extended（CE）+ Medieval Overhaul（MO）+ Anomaly** 环境设计与实测。

- 本 Mod 包名（PackageId）：`workbuddy.bioferrite4pounder`
- 版本：`1.0.0.0`
- 不使用 Harmony Patch（无 `Patch` 类、无 HarmonyLib 引用），不修改任何原 Mod 或 DLC 文件。

---

## 1. 安装方法

1. 将 `Bioferrite4Pounder` 整个文件夹复制到 RimWorld 的 `Mods` 目录（或本地工坊目录）。
2. 在 Mod 列表中启用 `4磅活铁烧夷弹`。
3. 建议加载顺序（Mod 列表从上到下）：

   ```text
   Harmony
   Core
   Anomaly（异象 DLC）
   Vanilla Expanded Framework（MO 硬依赖）
   Processor Framework（MO 硬依赖）
   Combat Extended（17.8.0.0 实测）
   Medieval Overhaul（1.7.0.0 实测）
   Tasty Armory - Core
   Tasty Armory - Fire and Steel
   4磅活铁烧夷弹   <-- 本 Mod（放在以上全部之后）
   ```

   `About.xml` 已声明全部硬依赖 `modDependencies` 与 `loadAfter`，让 RimWorld 自动排序也会落在正确位置。

---

## 2. 新增内容与数值

| 项目 | DefName | 说明 |
|---|---|---|
| 弹药 | `Ammo_4lbsCannonBall_Bioferrite` | `ammoClass = FireShell`，中文名 `活铁烧夷弹`，堆叠 25、单件质量 2.2（继承 TA 基类） |
| 弹丸 | `Bullet_4lbsCannonBall_Bioferrite` | `thingClass = BioferriteIncendiaryProjectile`，速度 93，半径 2.5，基础伤害 15 |
| 配方 | `MakeAmmo_4lbsCannonBall_Bioferrite` | 一次制造 5 发，工作量 2600，4 种独立材料槽 |




### 挂载弹药组与炮塔

- 追加到 TA 的 **`AmmoSet_4lbsCannon`**（四磅炮专用弹药组），**未**加入 CE 通用 `AmmoSet_CannonBall`。
- 原三种弹药完整保留：`Ammo_4lbsCannonBall_Round`、`Ammo_4lbsCannonBall_Grape`、`Ammo_4lbsCannonBall_Canister`，其配方、`ammoClass`、材料、工作量均经游戏内实测未改动。
- 在炮塔弹药选择菜单中切换为“活铁烧夷弹”，装填 1 发后即可射击（与其他四磅炮炮弹规则一致）。

### 两阶段燃烧机制

1. **第一阶段：撞击爆燃**
   - 半径 `2.5` 格，基础伤害 `15`，穿甲 `0`（`armorPenetrationSharp/Blunt = 0` 且爆炸强制传 `0`）。
   - 基础伤害受 CE 热防护影响，实际伤害需在游戏中验证。
   - **无金属破片**（无 `CompProperties_Fragments`）、`pelletCount = 1`、无葡萄/鹿弹散射，不具备实心弹穿甲能力。
   - 额外物理爆炸（Bomb）以命中格为中心覆盖 3×3，每个可达目标一次 15 点基础伤害，穿甲 0。墙、山岩和关闭的门遮挡冲击、爆燃、压制与余燃。遮挡时按格直接施加热伤害，地面火由 CE 燃料维持。
   - Impact adds 15 Bomb damage once per exposed target in a 3×3 square. Walls, solid rock and closed doors block the blast and lingering fire.

## 1.0.3 · 2026-12-31
采用 CE PrometheumFlame 和 FilthPrometheum。可用落点或迎弹面放置燃料，其余暴露格在 2.5 格内按 15% 散布。取消区域伤害和定时灭火。旧控制器仅供读档清理。待游戏测试。

Uses CE PrometheumFlame and FilthPrometheum. Fuel lands at a valid impact or near face and scatters at 15% per exposed cell within 2.5 tiles. No zone damage or timed extinguishing. Legacy controllers retire on load. In-game validation pending.

### 制造配方与科技

- 工作台：带以下标签工作台可制造——TA 原本的铁匠铺（`FueledSmithy`、`ElectricSmithy`），以及 MO 的 **铁砧 `DankPyon_Anvil`**、**工作台 `DankPyon_Workbench`**（通过 CE `AmmoInjector` 的 `CE_AutoEnableCrafting_*` 标签自动注入 `recipeUsers`）。
- 材料（每 5 发）：

  | 材料槽 | DefName | 数量 | 来源 |
  |---|---|---|---|
  | 铁锭 | `DankPyon_IronIngot` | 20 | Medieval Overhaul（**不用 Steel 替代**） |
  | 火药 | `DankPyon_Gunpowder` | 10 | Medieval Overhaul |
  | 活铁 / 生物铁素 | `Bioferrite` | 5 | Anomaly DLC（控制产量的关键限制材料） |
  | 焦油 | `DankPyon_Tar` | 15 | Medieval Overhaul |

  四个材料槽各自固定唯一材料，不可跨槽互相替代；`fixedIngredientFilter` 不含 `Steel`。
- 研究前置
  - `CE_Gunpowder`（CE 火药）
  - `DankPyon_Gunpowder`（MO 火药，同时受 MO 自身研究/图纸机制约束）
  - `BioferriteExtraction`（活铁提取 / Bioferrite extraction）

### 贴图说明

按用户要求直接复用 CE 现成贴图，本 Mod 不含自定义贴图目录：

- 弹药图标：`Things/Ammo/Cannon/BlackPowder/Roundshot`（CE 简易实心弹图标，`Graphic_StackCount`）
- 飞行弹丸贴图：`Things/Projectile/Cannon/Blackpowder/CannonBall`（CE 炮弹贴图）

---

## 3. 语言文件

内置中文简体（`Languages/ChineseSimplified/DefInjected/`）与英文默认 Def 文本：
- 弹药：`4磅活铁烧夷弹` / `4-pounder bioferrite incendiary shell`
- 伤害：CE PrometheumFlame / Bomb
- 配方：`制造4磅活铁烧夷弹 ×5` 及中文描述/工作文本

---

## 4. 源码编译

源码位于 `Source/Bioferrite4Pounder/`，目标框架 `net10.0`（匹配 Waylith / RimWorld 1.7 .NET 10 分支）。无 NuGet 之外的运行时依赖（CE DLL 仅编译期引用，`Private=false` 不随包复制）。

### 本地游戏引用编译（默认）

```bash
dotnet build Source/Bioferrite4Pounder/Bioferrite4Pounder.csproj -c Release -p:GameDir="D:\你的游戏目录"
```
默认将 CE 路径作为 `CombatExtendedDll` 传入：`-p:CombatExtendedDll="...\Assemblies\CombatExtended.dll"`。编译输出直接写入本 Mod 的 `Assemblies/`。

### 免游戏目录编译（CI 方式，已本地验证 0 警告 0 错误）

```bash
dotnet build Source/Bioferrite4Pounder/Bioferrite4Pounder.csproj -c Release -p:UseNuGetRefs=true -p:CombatExtendedDll="<CombatExtended.dll 路径>"
```
使用 NuGet 包 `Krafs.Rimworld.Ref`（版本 `1.7.5028`）。`.github/workflows/build.yml` 已配置自动下载 CE 17.8.0.0 官方 Release ZIP、编译并上传可安装 Mod ZIP 构建产物。

---

## 5. 文档目录

- `Docs/DefName与依赖清单.md`
- `Docs/CE兼容性审计报告.md`
- `Docs/测试报告.md`（含游戏内自动化测试原始 JSON 快照 `Docs/test-artifacts/`）
- `Docs/已知问题清单.md`

## 1.0.4 · 2026-12-31
活铁燃烧粉末、活铁粉末附着、活铁烈焰使用独立定义，复用 CE 点火与附着组件及地面贴图。旧存档中的既有燃料不转换。待实机验证。

Separate bioferrite powder, coating and flame definitions reuse CE fire components and the ground texture. Existing fuel in saves is left intact. In-game testing pending.

## 1.0.5 · 2026-12-31
可用迎弹格仍保证散布，其余有效格概率升至 40%。粉末耐久 120，易燃性 800%，每点热伤害附着 0.08，每游戏日衰减 9。保留 CE 火势上限和原配方，待实机验证。

The valid impact face remains guaranteed. Other eligible cells have a 40% scatter chance. Powder has 120 HP and 800% flammability. Coating gains 0.08 per point of heat damage and loses 9 per game day. CE fire cap and recipe unchanged. Gameplay testing pending.
