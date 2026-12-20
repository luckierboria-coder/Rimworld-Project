# Changelog / 更新日志

## 0.1.7-alpha — 2026-12-20

### 中文
- 卸货点不再使用原版远行队牵引点 `CaravanPackingSpot`；新增本 Mod 专属建筑 **WD 前哨卸货点**（`WD2PackAnimalDelivery_OutpostUnloadSpot`，杂项分类可建造，沿用原版远行队牵引点贴图 `Things/Building/Misc/CaravanHitchingSpot`，不带拴系组件，不影响远行队/牵引逻辑），并附带简体中文名称与说明。
- 卸货点优先级改为：本 Mod 的 WD 前哨卸货点 → WD2 自带的 `TSA_WD_OutpostDeliverySpot` → 原版贸易投放点。
- 构建工作流现在会把 `Languages` 目录一起打包并校验其中的 XML。

### English
- The unloading point no longer uses the vanilla `CaravanPackingSpot`; this mod now adds its own buildable **WD outpost unloading spot** (`WD2PackAnimalDelivery_OutpostUnloadSpot`, Misc category, reusing the vanilla `Things/Building/Misc/CaravanHitchingSpot` graphic, without a hitching comp so caravan/roping logic is unaffected), with Simplified Chinese label and description.
- Unloading-point priority is now: this mod's WD outpost unloading spot → WD2's `TSA_WD_OutpostDeliverySpot` → vanilla trade drop spot.
- The build workflow now packages the `Languages` folder and validates its XML.

## 0.1.6-alpha — 2026-12-20

### 中文
- 临时驮畜只使用原版动物：`ChooseKind` 现在过滤 `map.Biome.AllWildAnimals`，仅接受内容包为核心游戏或官方 DLC（`ModContentPack.IsCoreMod || IsOfficialMod`）的可驮运动物，并同时校验其 `race` 定义来源；任何模组新增的驮畜（例如存档中出现过的模组动物）不再被选为配送驮畜。
- 生物群系没有符合条件的原版驮畜时回退原版 `Muffalo`；选择逻辑、货物转移、牵引屏蔽与开门权限不变。

### English
- Temporary carriers now use vanilla animals only: `ChooseKind` filters `map.Biome.AllWildAnimals` to pack-capable animals whose content pack is Core or an official expansion (`ModContentPack.IsCoreMod || IsOfficialMod`) and also verifies the `race` def source; pack animals added by mods (such as the modded animal seen in the user's save) are never selected.
- Falls back to vanilla `Muffalo` when the biome offers no eligible official pack animal; cargo transfer, rope blocking and door access are unchanged.

## 0.1.5-alpha — 2026-12-20

### 中文
- 临时驮畜禁止被牵引/拴系：带隐藏标记的驮畜不再被原版牵引系统管理，避免驯兽师自动或手动把正在配送的驮畜牵回畜栏/拴到牵引点，打断其 `LordJob_Deliver` 导致货物滞留或配送失败。
- 在 7 处原版入口做屏蔽：`AnimalPenUtility.NeedsToBeManagedByRope`、`WorkGiver_TakeToPen.JobOnThing`、`JobDriver_RopeToPen` 与 `JobDriver_RopeRoamerToHitchingPost` 的顺带牵引检查、`Pawn_RopeTracker.RopePawn` / `RopeToSpot`，以及 `GatherAnimalsAndSlavesForCaravanUtility.CanRoperTakeAnimalToDest`。仅对带隐藏标记的临时驮畜生效，其他动物行为不变。
- 钩子独立安装并输出 `temporary carrier rope-block hooks installed (7 hooks)`，部分失败不影响地面配送。实机验证待用户重启游戏后确认。

### English
- Temporary carriers can no longer be roped or hitched: marked carriers are excluded from vanilla rope management so handlers neither automatically nor manually lead a delivering animal back to a pen or hitching post, which would interrupt `LordJob_Deliver` and strand the shipment.
- Seven vanilla entry points are filtered: `AnimalPenUtility.NeedsToBeManagedByRope`, `WorkGiver_TakeToPen.JobOnThing`, the opportunistic checks on `JobDriver_RopeToPen` and `JobDriver_RopeRoamerToHitchingPost`, `Pawn_RopeTracker.RopePawn` / `RopeToSpot`, and `GatherAnimalsAndSlavesForCaravanUtility.CanRoperTakeAnimalToDest`. Only marked temporary carriers are affected; ordinary animals keep vanilla behavior.
- Hooks install independently and log `temporary carrier rope-block hooks installed (7 hooks)`; partial failure does not disable ground delivery. Runtime confirmation awaits a game restart by the user.

## 0.1.4-alpha — 2026-12-19

### 中文
- 修复用户实机日志确认的开门钩子初始化失败：`Building_MultiTileDoor` 未重写 `PawnCanOpen`，旧代码用 `AccessTools.Method` 取到继承自 `Building_Door` 的方法后再次补丁，被 Harmony 3 以 `ArgumentException` 拒绝，导致 `doorInstalled` 被置回 `false`，临时驮畜拿不到隐藏标记，无法打开围墙上的门。
- 可选多格门探测改用 `AccessTools.DeclaredMethod`，仅补丁类型自身声明的方法，并隔离在独立 try/catch 中；核心 `Building_Door.PawnCanOpen` 与 `Pawn.DeSpawn` 钩子成功后立即设置 `doorInstalled = true`。
- `MarkCarrier` 不再依赖 `doorInstalled`；驮畜创建失败日志输出完整异常。已推送至 GitHub 分支并通过 GitHub Actions 构建 0.1.4-alpha，实机验证待用户下载安装后确认。

### English
- Fix door-hook initialization failure confirmed by the user's runtime log: `Building_MultiTileDoor` does not override `PawnCanOpen`, and the old code resolved the inherited `Building_Door` method via `AccessTools.Method` and patched it again. Harmony 3 rejected it with `ArgumentException`, resetting `doorInstalled` to `false`, so temporary carriers never received the hidden marker and could not open compound doors.
- The optional wide-door probe now uses `AccessTools.DeclaredMethod`, patches only methods declared on the type itself, and runs in its own try/catch. `doorInstalled = true` is set as soon as the core `Building_Door.PawnCanOpen` and `Pawn.DeSpawn` hooks succeed.
- `MarkCarrier` no longer depends on `doorInstalled`; carrier setup failures log the full exception. Pushed to the GitHub branch and built via GitHub Actions as 0.1.4-alpha; runtime confirmation awaits installation and a game restart by the user.

## 0.1.3-alpha — 2026-12-17

### 中文
- 修复日志确认的不可达路径自动删除空驮畜问题：先重试入口及附近可达卸货点，再回退原投放。
- 临时驮畜支持继承原版权限方法的门类（含普通多格门）；保留禁止门和模组自定义门禁。
- 增加低频门类和连通性诊断；不修改正常动物、围栏或墙体规则。实机验证待完成。

### English
- Address runtime-confirmed empty-carrier deletion on unreachable path: retry alternate entries and nearby reachable cells before WD2 fallback.
- Temporary carriers can use doors inheriting native permission methods (including ordinary wide doors); preserve forbidden doors and custom permission overrides.
- Low-frequency door and connectivity diagnostics; no change to ordinary animals, fences or walls. Runtime validation pending.


## 0.1.2-alpha — 2026-12-17

### 中文
- 修复 0.1.1 开门钩子初始化失败导致地面货运整体失效的源码缺陷；门钩子独立失败回退。
- 明确根目录加载路径并新增启动/配送日志，移除门方法必须为虚方法的限制。实机验证待完成。

### English
- Fix 0.1.1 source defect where door-hook initialization failure disabled all ground delivery; door hooks now fail independently.
- Explicit root load path, startup/shipment diagnostics, and removal of the virtual door-method requirement. In-game validation pending.


## 0.1.1-alpha — 2026-12-16

### 中文

- 新增临时驮畜开门权限：仅本补丁生成的驮畜可打开玩家所属或未认领的普通原版门。
- 使用隐藏 Hediff 标记区分临时驮畜；Pawn 离图/Despawn 时清除标记。
- 不修改其他动物行为，不接管敌对阵营门或模组自定义门禁。
- 构建包现在包含 Defs XML，并在 CI 中校验 XML 格式。
- GitHub Actions 编译通过（0 Warning、0 Error），Defs XML 格式校验及安装包打包通过；实机验证仍待完成。

### English

- Added temporary carrier door access: only this patch's generated carriers can open ordinary vanilla doors owned by the player or unclaimed.
- Uses a hidden Hediff marker; the marker is removed when the pawn despawns/exits the map.
- Does not change other animals, hostile-faction doors or modded access-control doors.
- The build package now includes Defs XML and validates XML syntax in CI.
- GitHub Actions compilation passed (0 warnings, 0 errors); Defs XML validation and package creation passed; in-game validation remains pending.


## 0.1.0-alpha — 2026-12-16

### 中文

- 初版：将 WD2 地面前哨站货运改为临时驮畜携货进图、前往远行队集结点卸货并离图。
- 复用 VEF 配送 LordJob；不要求安装 VOE。
- 保留 WD2 原始货物实例、世界地图运输及拦截流程。
- CI 编译通过（0 Warning、0 Error）；游戏内验证仍待完成。

### English

- Initial version: WD2 ground outpost shipments use a temporary pack animal that enters the map carrying cargo, unloads at the caravan packing spot and exits.
- Reuses VEF's delivery LordJob; VOE itself is not required.
- Preserves WD2 cargo instances, world-map travel and interception behavior.
- CI compilation passed (0 warnings, 0 errors); in-game validation remains pending.
