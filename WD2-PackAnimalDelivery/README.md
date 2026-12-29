# WD2 Pack Animal Delivery

## 中文

**版本：** 0.1.7-alpha（卸货点改为独立的 WD 前哨卸货点；实机验证待完成）  
**目标：** RimWorld 1.7 / Waylith  
**依赖：** Harmony 3、Vanilla Expanded Framework（VEF）、World Domination 2.0（WD2）  
**不需要：** Vanilla Outposts Expanded（VOE）本体

### 功能

WD2 的地面前哨站货运抵达玩家殖民地时，不再直接把货物散落在地图上，而是：

1. 在殖民地地图边缘生成一只临时驮畜，优先选择出发前哨站所朝向的一侧。
2. 把 WD2 已经创建的实际货物对象装入驮畜物品栏，不重新生成第二份货物。
3. 驮畜前往卸货点，卸下全部货物，然后按 VEF 原生配送行为离开地图。
4. 卸货点优先级：本 Mod 的 **WD 前哨卸货点**（杂项分类可建造，沿用原版远行队牵引点贴图，但不具备牵引/拴系功能） → WD2 自带的 `TSA_WD_OutpostDeliverySpot` → 原版贸易投放点；不再使用原版远行队牵引点 `CaravanPackingSpot` 作为卸货点。
5. 驮畜种类只从殖民地生物群系中的原版（核心与官方 DLC）可驮运动物中选择；模组新增动物一律排除，没有合适种类时回退到原版 Muffalo。
6. 只有本补丁生成的临时驮畜，在运送期间可以打开玩家所属或未认领、继承游戏原生开门权限方法的普通门；通过后门按原版机制自动关闭。
7. 临时驮畜不会被牵引或拴到牵引点：自动/手动“牵引”工作、右键牵引命令、远行队集结牵引以及直接套绳调用都会跳过带隐藏标记的驮畜，避免打断其配送 LordJob。
8. 驮畜离图/Despawn 时移除隐藏标记；其他动物、殖民者和 modded 门的权限不受影响。

### 保留的 WD2 行为

- 世界地图运输队、行进速度、运输力量消耗、拦截和货物损失仍由 WD2 管理。
- 保留 WD2 生成的材质、品质、外观和独特物品实例。
- 仓库/前哨站之间的运输、虚拟食物、空投运输不由本补丁接管。
- 如果补丁无法安全生成驮畜或找不到可达卸货点，该批货物回退到 WD2 原始地面投放逻辑。

### 安装

1. 完全删除旧版 Mod 文件夹后，解压 GitHub Actions 提供的 `WD2-PackAnimalDelivery-1.7-v0.1.7-alpha.zip` 到 RimWorld `Mods` 目录。
2. 启用 Harmony、VEF、WD2，再启用本补丁；本补丁应排在三者之后。
3. 在殖民地地图上建造一个 **WD 前哨卸货点**（杂项分类，贴图与原版远行队牵引点相同），并确保驮畜可以从地图边缘走到该位置。
4. 等待 WD2 的地面货运抵达，观察驮畜进图、携货、卸货和离图。

无需安装 VOE。不要在正在进行货运的过程中卸载本补丁、VEF 或 WD2。

### 构建

项目使用仓库共用的 `ci/rw17/RimWorld17.props`，由 NuGet 获取 RimWorld 1.7 编译参考与 Harmony 3；不把游戏 DLL、Harmony DLL 或其他 Mod DLL 提交到仓库。GitHub Actions 会编译并上传可安装 ZIP Artifact。

本仓库统一编译参考当前为 RimWorld 1.7.5028；用户实装环境记录为 1.7.4984/4985。编译通过不等于已在这两个实装版本上完成运行验证。

### 当前限制与测试要求

- 指定卸货点不可达时，最多尝试 24 个替代地图入口，然后尝试附近真正可达的室外卸货点，再回退到入口附近安全点；均失败才使用 WD2 原投放。

- 0.1.4 启动时分别记录 `[WD2 Pack Delivery]` 的程序集加载、地面货运与开门钩子状态；开门钩子失败不再停用地面货运。抵达时记录驮畜生成及货物转移结果。
- 0.1.4 修复：`Building_MultiTileDoor` 继承 `Building_Door.PawnCanOpen` 未重写，旧版用 `AccessTools.Method` 取到继承方法后再次打补丁，被 Harmony 3 拒绝并抛异常，导致 `Building_Door.PawnCanOpen` 与 `Pawn.DeSpawn` 钩子虽然已打上，`doorInstalled` 却被置回 `false`，驮畜因此没有隐藏标记、无法打开围墙上的门。现改用 `AccessTools.DeclaredMethod` 只补丁真正声明的方法，并把可选的多格门探测隔离在独立 try/catch 中；核心开门钩子成功后立即置 `doorInstalled = true`，`MarkCarrier` 也不再依赖 `doorInstalled`。

- 0.1.5 新增牵引屏蔽：`NeedsToBeManagedByRope`、`WorkGiver_TakeToPen.JobOnThing`、`JobDriver_RopeToPen` / `JobDriver_RopeRoamerToHitchingPost` 的顺带牵引检查、`Pawn_RopeTracker.RopePawn` / `RopeToSpot`、`GatherAnimalsAndSlavesForCaravanUtility.CanRoperTakeAnimalToDest` 均对带隐藏标记的临时驮畜跳过或拦截；仅影响本补丁生成的驮畜，其他动物仍按原版规则可被牵引。
- 0.1.5-alpha 启动日志会输出 `temporary carrier rope-block hooks installed (7 hooks)`；CI 与游戏内验证状态见 PROGRESS.md。
- 0.1.6 新增原版动物过滤：`ChooseKind` 只接受 `modContentPack` 为核心或官方 DLC（`IsCoreMod || IsOfficialMod`）的 `PawnKindDef`，并同时校验其 `race` 定义来源；生物群系里没有符合条件者时固定回退原版 `Muffalo`。
- 0.1.7 新增独立卸货点 `WD2PackAnimalDelivery_OutpostUnloadSpot`（Defs/ThingDefs，杂项分类可建造，贴图复用原版 `Things/Building/Misc/CaravanHitchingSpot`，不带 `CompHitchingSpot`，中文名“WD前哨卸货点”）；`AddSpots` 不再读取 `CaravanPackingSpot`，优先级为本 Mod 卸货点 → `TSA_WD_OutpostDeliverySpot` → 原版贸易投放点。
- 需要验证货物总数、品质/材质/独特物品、多个集结点、集结点被阻挡、无合适驮畜、驮畜受伤、存读档和卸货后离图。
- MO、CE、DBH、Giddy-up! 的组合兼容性尚未验证。
- 本补丁复用 VEF 的 `Outposts.LordJob_Deliver`，不复制 VOE 源码，也不要求安装 VOE。
- 开门权限仅作用于本补丁生成、带有隐藏标记的临时驮畜及继承游戏开门权限方法的普通门；不开放敌对阵营门，也不绕过模组自定义门/门禁类的专有规则。

## English

**Version:** 0.1.7-alpha (unloading now uses a dedicated WD outpost unloading spot; in-game validation pending)  
**Target:** RimWorld 1.7 / Waylith  
**Dependencies:** Harmony 3, Vanilla Expanded Framework (VEF), World Domination 2.0 (WD2)  
**Not required:** Vanilla Outposts Expanded (VOE)

### Features

When a WD2 ground shipment reaches a player colony, this patch replaces the direct map drop with a temporary pack animal:

1. Spawn a temporary pack animal at a colony map edge, preferably on the side facing the sending outpost.
2. Transfer the actual Thing instances already created by WD2 into the animal's inventory; no duplicate cargo is generated.
3. The animal travels to the unloading point, unloads all carried goods, and exits the map using VEF's delivery behavior.
4. Unloading-point priority: this mod's **WD outpost unloading spot** (buildable under Misc, reusing the vanilla caravan hitching spot graphic without hitching/caravan functionality) → WD2's own `TSA_WD_OutpostDeliverySpot` → vanilla trade drop spot. The vanilla `CaravanPackingSpot` is no longer used as an unloading target.
5. Choose only from vanilla/official (Core and official expansion) pack-capable animals present in the colony biome; modded animals are excluded, falling back to vanilla Muffalo when none is available.
6. Only this patch's temporary carrier can open player-owned/unclaimed ordinary doors inheriting native permission methods while delivering; doors then close using vanilla behavior.
7. Temporary carriers cannot be roped or hitched: autonomous/manual rope work, direct rope orders, caravan gathering rope assignments and direct rope calls all skip marked carriers so their delivery LordJob is never interrupted.
8. Its hidden access marker is removed when the pawn despawns. Other animals, colonists and modded doors are unaffected.

### WD2 behavior preserved

- WD2 continues to own world-map travelers, movement speed, shipment-strength cost, interception and cargo-loss handling.
- Stuff, quality, visuals and unique Thing instances created by WD2 are preserved.
- Warehouse/outpost-to-outpost shipments, virtual food and drop-pod deliveries are not intercepted by this patch.
- If the patch cannot safely spawn a carrier or find a reachable unloading point, that shipment falls back to WD2's original ground-placement behavior.

### Installation

1. Completely remove the previous mod folder, then extract `WD2-PackAnimalDelivery-1.7-v0.1.7-alpha.zip` from the GitHub Actions artifact into RimWorld's `Mods` directory.
2. Enable Harmony, VEF and WD2, then enable this patch after all three.
3. Build a **WD outpost unloading spot** on the colony map (Misc category, using the vanilla caravan hitching spot graphic) and ensure it is reachable from a map edge.
4. Wait for a WD2 ground shipment and observe the animal entering, carrying cargo, unloading and leaving.

VOE itself is not required. Do not remove this patch, VEF or WD2 while a shipment is being delivered.

### Build

The project imports the repository-wide `ci/rw17/RimWorld17.props`. GitHub Actions restores RimWorld 1.7 compile references and Harmony 3 from NuGet, builds the mod, and uploads an installable ZIP artifact. Game DLLs, Harmony DLLs and other mod DLLs are not committed to this repository.

The repository's shared compile reference currently targets RimWorld 1.7.5028. The user's installed environment is recorded as 1.7.4984/4985. A successful compile does not establish runtime validation on those installed versions.

### Known limitations and required tests

- If the designated unloading point is unreachable, try up to 24 alternate map-edge entries, then a genuinely reachable outdoor unloading point nearby, then a safe cell near entry; WD2 placement resumes only if all fail.

- 0.1.4 logs `[WD2 Pack Delivery]` assembly load, ground-delivery and door-hook status separately; door-hook failure no longer disables ground delivery. Shipment arrival logs carrier spawn and transfer results.
- 0.1.4 fix: `Building_MultiTileDoor` inherits `Building_Door.PawnCanOpen` without overriding it. The old code resolved that inherited method via `AccessTools.Method` and patched it a second time, which Harmony 3 rejects with an exception. As a result `doorInstalled` was reset to `false` even though the `Building_Door.PawnCanOpen` and `Pawn.DeSpawn` hooks were already applied, so carriers received no hidden marker and could not open compound doors. The optional wide-door probe now uses `AccessTools.DeclaredMethod`, only patches genuinely declared methods, and runs in its own try/catch; `doorInstalled = true` is set as soon as the core hooks succeed, and `MarkCarrier` no longer depends on `doorInstalled`.

- 0.1.5 adds rope blocking: `NeedsToBeManagedByRope`, `WorkGiver_TakeToPen.JobOnThing`, the opportunistic checks on `JobDriver_RopeToPen` / `JobDriver_RopeRoamerToHitchingPost`, `Pawn_RopeTracker.RopePawn` / `RopeToSpot`, and `GatherAnimalsAndSlavesForCaravanUtility.CanRoperTakeAnimalToDest` all skip or block marked temporary carriers; only this patch's carriers are affected and ordinary animals remain ropeable under vanilla rules.
- 0.1.5-alpha logs `temporary carrier rope-block hooks installed (7 hooks)` at startup; see PROGRESS.md for CI and runtime evidence.
- 0.1.6 adds a vanilla-animal filter: `ChooseKind` accepts only `PawnKindDef`s whose `modContentPack` is Core or an official expansion (`IsCoreMod || IsOfficialMod`) and verifies the `race` def comes from the same official pool; falls back to vanilla `Muffalo` when the biome offers none.
- 0.1.7 adds a dedicated unloading marker `WD2PackAnimalDelivery_OutpostUnloadSpot` (Defs/ThingDefs, buildable under Misc, reusing the vanilla `Things/Building/Misc/CaravanHitchingSpot` graphic, without `CompHitchingSpot`, Chinese label “WD前哨卸货点”); `AddSpots` no longer reads `CaravanPackingSpot`, with priority this mod's spot → `TSA_WD_OutpostDeliverySpot` → vanilla trade drop spot.
- Validate cargo counts, quality/stuff/unique items, multiple or blocked packing spots, missing pack animals, animal injury, save/load, unloading and map exit.
- MO, CE, DBH and Giddy-up! combined compatibility is not yet verified.
- The patch reuses VEF's `Outposts.LordJob_Deliver`; it does not copy VOE source and does not require VOE to be installed.
- Door access is limited to marked temporary carriers and ordinary doors inheriting native `PawnCanOpen` permission methods owned by the player or unclaimed; it does not open hostile-faction doors or override modded door/access-control logic.
