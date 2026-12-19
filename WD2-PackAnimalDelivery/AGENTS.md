# WD2 Pack Animal Delivery — Agent Guide

## 中文

### 项目边界

- 本项目是 WD2 2.0 的独立 RimWorld 1.7 补丁，不修改 WD2、VEF 或游戏本体文件。
- 只接管 WD2「前哨站 → 玩家殖民地」的地面货运抵达地图投放环节。
- 必须保留 WD2 原有世界地图运输、拦截、货物损失、空投及前哨站间物流行为。
- 目标流程：真实驮畜从地图边缘进入 → 携带 WD2 货物 → 到原版远行队集结点卸货 → 驮畜离图。
- 优先复用 VEF 的 `Outposts.LordJob_Deliver` 和 `Pawn_InventoryTracker.TryAddItemNotForSale`；不复制 VOE 实现，不要求 VOE 本体。

### 必读文件

1. `README.md`：用户功能、安装、构建和已知限制。
2. `PROGRESS.md`：真实开发状态与 CI 证据。
3. `ROADMAP.md`：里程碑与验收标准。
4. `Source/PackDelivery.cs`：Harmony 接入点及运输运输驮畜流程。
5. `Source/WD2.PackAnimalDelivery.csproj`：共享 RimWorld 1.7 编译参考。
6. `.github/workflows/build-wd2-pack-animal-delivery.yml`：构建与 Artifact 打包。

### 技术约束

- 通过 Harmony 前缀拦截 WD2 `ExecuteOutpostDeliveryColonyCaravan` 调用范围内的 `TryPlaceDeliveryThing`；不跳过 WD2 外层到达处理。
- 货物必须使用 WD2 已构造的 Thing 实例转移，禁止重新创建一份副本。
- 只对玩家殖民地地图的非空地面货运启用；空投和其他运输目标不得被接管。
- 驮畜失败时安全回退到 WD2 原始投放；不得丢失或重复生成货物。若首选卸货点不可达，先重试地图入口和附近真实可达的卸货点再回退；不得用忽略门墙的路径实际移动。
- 通过 VEF LordJob 管理移动、卸货和离图；禁止新增每 Tick 全图扫描。
- 临时驮畜使用隐藏 Hediff 标记；仅允许标记驮畜打开玩家/未认领的继承游戏开门权限方法的普通 `Building_Door`（含普通多格门），并在 Pawn.DeSpawn 时清除标记。
- 不修改全局动物开门规则；不允许通过本补丁打开敌对阵营门或覆盖模组自定义门禁。
- 不提交原版游戏程序集、Harmony DLL、WD2/VEF 第三方程序集、反编译源码或用户私人数据。
- 所有管理文档必须中英双语；每次状态变化同步更新 `PROGRESS.md`。

### 验证要求

- CI 编译成功只代表编译通过，不代表游戏内运行通过。
- 运行时至少验证普通货物、独特物品、堆叠合并、多个/不可达卸货点、无驮畜、驮畜受伤、存读档、卸货后离图。
- 用户环境为 RimWorld 1.7.4984/4985；仓库共享编译参考当前为 1.7.5028，必须明确区分。
- 不得把 MO/CE/DBH/Giddy-up! 兼容性标记为通过，除非实际测试。

## English

### Project boundaries

- This is a standalone RimWorld 1.7 patch for WD2 2.0. It must not modify WD2, VEF or base-game files.
- It only intercepts the map-side ground-delivery placement for WD2 shipments from an outpost to a player colony.
- Preserve WD2 world-map travel, interception, cargo-loss, drop-pod and outpost-to-outpost logistics behavior.
- Target flow: real pack animal enters from a map edge → carries WD2 cargo → unloads at the vanilla caravan packing spot → exits the map.
- Prefer reusing VEF's `Outposts.LordJob_Deliver` and `Pawn_InventoryTracker.TryAddItemNotForSale`. Do not copy VOE implementation or require VOE itself.

### Required reading

1. `README.md`: user features, installation, build and known limitations.
2. `PROGRESS.md`: actual development status and CI evidence.
3. `ROADMAP.md`：里程碑与验收标准。
4. `Source/PackDelivery.cs`：Harmony 接入点及运输驮畜流程。
5. `Source/WD2.PackAnimalDelivery.csproj`：共享 RimWorld 1.7 编译参考。
6. `.github/workflows/build-wd2-pack-animal-delivery.yml`: build and artifact packaging.

### Technical constraints

- Use Harmony prefixes within WD2's `ExecuteOutpostDeliveryColonyCaravan` call scope to intercept `TryPlaceDeliveryThing`; do not skip WD2's outer arrival handler.
- Transfer the exact Thing instances constructed by WD2. Never create a duplicate copy of the cargo.
- Activate only for non-empty ground deliveries to loaded player-colony maps. Do not intercept drop pods or other destinations.
- On carrier failure, safely fall back to WD2's original placement. Never lose or duplicate cargo. Retry alternative entries and genuinely reachable nearby unloading cells before fallback; never move using a route that ignores walls or doors.
- Use VEF's LordJob for travel, unloading and map exit. Do not add map-wide per-tick scans.
- Mark temporary carriers with a hidden Hediff. Only marked carriers may open ordinary `Building_Door` instances inheriting native opening permissions (including ordinary multi-tile doors) owned by the player or unclaimed; remove the marker on `Pawn.DeSpawn`.
- Do not alter global animal door behavior or bypass hostile-faction doors / modded access-control doors.
- Do not commit base-game assemblies, Harmony DLLs, third-party WD2/VEF assemblies, decompiled source or private user data.
- Management documents must be bilingual; update `PROGRESS.md` with every meaningful status change.

### Validation requirements

- A successful CI build proves compilation only, not in-game behavior.
- Runtime validation must cover ordinary cargo, unique items, stack merging, multiple/unreachable unloading spots, no available pack animal, animal injury, save/load and exit after unloading.
- The user's installed environment is RimWorld 1.7.4984/4985; the repository's shared compile reference currently targets 1.7.5028. Keep these distinct.
- Do not mark MO/CE/DBH/Giddy-up! compatibility as passed without actual tests.
