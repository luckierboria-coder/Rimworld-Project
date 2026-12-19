# MFSF Telescope / 望远镜

Bilingual feature note. Chinese first, English second. This document describes the
implemented telescope feature on branch `feature/mfsf-telescope`. Compilation and
standalone logic tests are **not** in-game runtime verification.

## 中文

### 功能概述
望远镜（`MFSF_Telescope`）是放在 Pawn 物品栏中的工具，不是武器或服装：不占用武器/服装槽，没有近战/远程/武器属性、verb、tool 或 weaponClass，使用时不卸下原武器。Pawn 物品栏里有望远镜时会自动获得“望远观测 / Observe through telescope” Gizmo；单击后进入地图目标选择（可选择任意有效格，包括战争迷雾区域），确认后 Pawn 原地站立、面向目标并瞄准（默认 180 ticks，原版进度条），随后持续观测直到主动停止或中断。取消/停止/中断会立即撤销该望远镜的视野来源；无冷却、无次数/耐久/营养消耗，观测时长无限。切换目标会重新开始 180 ticks 瞄准。

### 物品与配方
- 物品 Def：`1.7/Defs/ThingDefs_Items/MFSF_Telescope.xml`，`techLevel Medieval`、`stackLimit 1`、`Mass 0.8`、`MaxHitPoints 100`、无品质、无装备/服装/武器字段。`thingClass` 仍为默认 `ThingWithComps`，通过 `CompProperties_MSFTelescope` 提供右键“拾取到物品栏”选项与玩家物品提示。
- 配方 Def：`1.7/Defs/RecipeDefs/MFSF_Telescope.xml`，整份带 `MayRequire="DankPyon.Medieval.Overhaul"`，只在 MO 存在时加载。
- 使用 MO 真实 DefName：秘银 `Plasteel` ×15、铁 `DankPyon_IronIngot` ×15、研究前置 `DankPyon_Engineering`（MO 工程学）、工匠台 `DankPyon_Workbench`。工作量为 3000 ticks（`workAmount`），最低技能 Crafting 6（`skillRequirements`），工作技能 `Crafting`。
- 非 MO 环境下望远镜物品仍可由其他来源生成/调试获得，但 MO 配方不加载。

### 观测规则
- 目标选择：`TelescopeTargetingSource` 只请求格子目标，不查询、不绘制迷雾中的 Pawn/建筑/物品；悬停时只按几何范围（默认观测直径 15 格，即半径 7 格）绘制轮廓和方向线，不泄露迷雾信息。选中正在观测的 Pawn 时，也会显示其观测区域轮廓与方向线。
- 视线基准：直径 15 格（半径 7 格）观测区域内每一格是否可见，都以观测 Pawn 自身的有效视线起点做 LOS 判定，绝不以目标格中心作为虚拟起点。
- 遮挡：普通墙、关闭的门、山体/岩石按 MFSF 普通不透明度阻挡；部分遮挡只点亮未被遮挡且 LOS 通过的格子。临时障碍出现时 Pawn 保持观测并自动撤销被遮挡格的视野，障碍消失后自动恢复，无需重新瞄准。临时遮挡不视为中断。
- 高架：当观测者位于已启用且开启穿墙规则的 MFSF 瞭望塔上（`ExperimentalLookout` 与 `LookoutPenetrateWalls` 同时开启）时，继承最新版瞭望塔 LOS 特性，只受硬不透明度（天然岩石/厚岩顶等）阻挡，并排除硬不透明格。其余情况使用普通不透明度。
- 视野来源：每个观测者通过 `MapSightRegistry.UpsertCells` 注册为显式来源（负 sourceId，与 Pawn/建筑正 sourceId 分离），不占用阴影投射 dirty FIFO 预算。停止/中断/失效/离开地图/丢物/失能/死亡时移除来源并撤销其全部格子；重叠来源取并集，单个停止不会撤销其他来源。
- 盟友共享：设置开启“盟友视野共享”和“与盟友共享望远镜视野”时，望远镜来源直接写入观测者所属阵营的常规阵营网格，按现有 `CanShareFrom`/`SharingFactionIds` 规则与同阵营、直接盟友共享，并参与现有地形共享与已探索记忆。关闭望远镜共享时，来源写入观测者阵营的私有网格（`~faction.loadID`），只供本阵营读取并计入己方迷雾渲染与探索记忆，不共享给盟友。
- 潜行：望远镜只提供格子可见性，不直接揭示或标记潜行单位；潜行单位是否被发现仍由 MFSF 原有发现/反潜行规则决定。
- CE：未修改任何 CE 武器射程、弹道、命中、射击 LOS、穿透或伤害逻辑；望远镜只写入物品栏并通过可选反射桥通知 CE 重算携带重量（若 CE 已加载且存在 `CompInventory.UpdateInventory()`）。

### 动作与中断
- 独立 `JobDriver_UseTelescope`（JobDef `MFSF_UseTelescope`）：原地站立、自动持续面向目标、瞄准与观测期间显示手持望远镜叠加层（见素材说明）、不可同时移动或攻击。
- 可开始条件：物品栏有望远镜、未死亡、未击倒、非精神失常、视力与操作能力均大于 0% 且不低于设置阈值；征召/非征召均可，地面/瞭望塔均可。
- 中断条件：主动取消/停止、移动或攻击导致 Job 被替换、击倒、失能、死亡、丢弃望远镜、视力/操作能力低于阈值、离开地图、Job 被替换；中断立即撤销视野来源。临时 LOS 遮挡不触发中断。
- 瞭望与望远镜同时使用：正在瞭望塔执行 `MFSF_ManLookout` 瞭望工作且位于塔中心的守卫可以直接点击“用望远镜观测”。望远镜 Job 接管期间瞭望塔视为仍在工作（塔的视野设施与高架规则保持有效），不会释放守卫岗位；观测因停止、取消或被其他 Job 中断结束后，若守卫仍满足条件（未征召、塔仍启用、仍在塔中心、自动配置仍允许）且当前为空闲 Job，则在下一 Tick 自动重新接取瞭望 Job，否则按原规则释放岗位。若守卫在观测期间被征召或塔被禁用/摧毁，则按原有规则处理。
- 存读档：依赖 RimWorld 原生的 Job/JobDriver 序列化保存当前 Job、目标格和 Toil 进度；读档后观测 Toil 的 tick 动作会以 O(1) 重新通知视野组件并重建手持叠加层，不会产生幽灵视野或重复注册。

### NPC 携带与自动使用
- 携带分配接入 `PawnInventoryGenerator.GenerateInventoryFor` 的 Postfix，只在 Pawn 生成时执行一次。仅对满足条件的 NPC 战斗角色（袭击者、防守者、巡逻、瞭望塔守卫等 `kindDef.isFighter` 且非商人/商队/囚犯/玩家阵营/殖民者、所属阵营科技等级 ≥ Medieval）按确定性哈希概率（默认 35%）发放望远镜；普通访客和商队默认不携带，也不会让所有 NPC 默认携带。玩家可在 Mod 设置中调整概率或设为 0 关闭。
- 自动使用由 `TelescopeNpcController` 低频驱动，只在该 Pawn 已被 MFSF 有界 Pawn 采样循环访问到时运行，不额外全图扫描 Pawn。NPC 只在空闲 Job（Wait/Wander 等）时启动，使用自身朝向或地图中心投影出的静态格子作为目标（不读取任何隐藏 Pawn 坐标），按 90° 轮换方向，默认观测 900 ticks 后结束并进入 1200 ticks 冷却。战斗（征召/Stance_Busy/攻击 Job）、失能、不再满足条件或关闭自动使用时立即中断；不会替换玩家的强制 Job 或非观测 Job。
- 自动使用开关：设置项 `TelescopeNpcAutoUse`（默认开启），可完全关闭 NPC 自动使用；关闭后 NPC 不会主动开始观测，但已有观测会在下次检查时结束。

### 设置（复用 MFSF 设置窗口）
| 设置 | 默认 | 说明 |
|---|---|---|
| 瞄准时间 `TelescopeAimTicks` | 180 ticks | 1–6000 |
| 观测直径（设置内部为半径 `TelescopeRadius`=7） | 15 格（3–65 格） | 半径 1–32 |
| 最大观测距离 `TelescopeMaxRange` | 0（无限） | 0–512，0 表示无限 |
| 冷却 `TelescopeCooldownTicks` | 0 | 0–60000，0 表示无冷却 |
| 最低视力 `TelescopeMinSight` | 0.001（>0%） | 0.001–1 |
| 最低操作能力 `TelescopeMinManipulation` | 0.001（>0%） | 0.001–1 |
| NPC 自动使用 `TelescopeNpcAutoUse` | 开 | 可关闭 |
| 盟友视野共享 `TelescopeShareWithAllies` | 开 | 需同时开启现有盟友共享规则 |
| 手持渲染 `TelescopeHandheldRender` | 开 | 无授权贴图时自动禁用可见叠加层 |
| NPC 携带概率 `TelescopeNpcCarryChance` | 35% | 0–100% |
| NPC 观测时长 `TelescopeNpcObserveTicks` | 900 ticks | 120–6000 |
| NPC 冷却 `TelescopeNpcCooldownTicks` | 1200 ticks | 0–60000 |
| 每 Tick 检查预算 `TelescopeChecksPerTick` | 4 | 1–32 |

所有界面文案、Gizmo、物品/配方/Job 名称与描述均提供英文与简体中文。

### 性能设计
- 显式来源只在创建、目标/位置/半径/穿透/共享网格变化、或本地不透明度变化（`MapSightRegistry.Invalidate` 按来源包围盒通知）时重算；重算进入 `telescopeDirty` 队列，由 `UpdateTelescopes` 以 `TelescopeChecksPerTick` 为每 Tick 上限处理，并记录 `TelescopeUpdate` 阶段与 `TelescopeChecks/TelescopeUpdates/TelescopeMaskBuilds/TelescopeNpcChecks/TelescopeNpcStarts/TelescopeNpcStops` 计数器。
- 无望远镜使用者时没有额外周期开销：`UpdateTelescopes` 队列与列表为空时立即返回，`TelescopeNpcController.UpdatePawn` 在 Pawn 没有望远镜时提前返回。
- 热路径避免 LINQ、反射与每 Tick 分配；重复通知为 O(1) 字典查找。局部遮挡变化触发同 Tick 重算（预算内），预算耗尽时最多延后到后续 Tick，期间旧掩码可能短暂保留，属于已知取舍。
- 无全局 Harmony 热路径补丁：新增的 Harmony 补丁只有 `PawnInventoryGenerator.GenerateInventoryFor` 的生成时 Postfix；Gizmo 注入复用现有 `Patch_Pawn_GetGizmos`。

### 已完成的验证与未完成的验证
- 已完成：本地 `GridTests` 全部通过（含新增 `TelescopeTests`：区域裁剪、LOS、遮挡、临时障碍、高架硬不透明度、NPC 策略、显式来源注册/失效/移除）；`Source/MedievalStealth.csproj` 在公开 RimRef 1.7.5028 + Harmony 3.0.0-rc.2 下编译通过（0 警告 0 错误）；`Tools/package_alpha.py` 校验通过（见 CI 产物）。
- **未完成（需在真实 RimWorld 1.7 + MO + CE/Waylith 环境中验证）**：Gizmo 显示与点击、Targeter 目标选择与轮廓、JobDriver 实际瞄准/进度条/朝向、手持渲染位置与四方向、瞭望塔高架渲染与穿墙 LOS、迷雾渲染与共享/私有网格、存读档恢复、NPC 生成携带与自动观测、CE 兼容与性能实测。本环境没有可启动的 RimWorld，未伪造截图或运行结果。

## English

### Overview
The Telescope (`MFSF_Telescope`) is an inventory tool, not a weapon or apparel: it occupies no weapon/apparel slot, has no melee/ranged/weapon stats, verbs, tools or weapon classes, and does not unequip the Pawn's weapon. When a Pawn carries a telescope, it automatically unlocks the "Observe through telescope" Gizmo. Clicking it enters map cell targeting (any valid cell, including fogged cells); on confirmation the Pawn stands still, faces the target and aims (default 180 ticks with a native progress bar), then observes indefinitely until stopped or interrupted. Cancelling/stopping/interrupting immediately withdraws that telescope's sight source. There is no cooldown, ammo, durability or nutrition cost, and observation lasts indefinitely. Switching targets restarts the 180-tick aim.

### Item and recipe
- Item Def: `1.7/Defs/ThingDefs_Items/MFSF_Telescope.xml`, `techLevel Medieval`, `stackLimit 1`, `Mass 0.8`, `MaxHitPoints 100`, no quality, no equipment/apparel/weapon fields. `thingClass` remains the default `ThingWithComps`; `CompProperties_MSFTelescope` adds the "pick up into inventory" float menu option and player tool hint.
- Recipe Def: `1.7/Defs/RecipeDefs/MFSF_Telescope.xml`, the whole `RecipeDef` carries `MayRequire="DankPyon.Medieval.Overhaul"`, so it loads only with MO present.
- Real MO DefNames: mithril `Plasteel` ×15, iron `DankPyon_IronIngot` ×15, research prerequisite `DankPyon_Engineering`, workbench `DankPyon_Workbench`. `workAmount` 3000 ticks, minimum Crafting 6 (`skillRequirements`), work skill `Crafting`.
- Outside MO the item can still be spawned by other sources, but the MO recipe does not load.

### Observation rules
- Targeting: `TelescopeTargetingSource` requests cell targets only and never queries or draws Pawns/buildings/items in fog. Hovering draws only the geometric area outline (default observation diameter 15, i.e. radius 7) and a direction line, leaking no fogged information. Selecting an observing Pawn also draws its observed region outline and direction line.
- LOS origin: every cell in the diameter-15 (radius-7) region is tested for LOS from the observing Pawn's own effective sight origin, never from a virtual origin at the target cell centre.
- Occlusion: ordinary walls, closed doors and rock block per MFSF ordinary opacity; partial occlusion reveals only unoccluded cells with clear LOS. When a temporary obstacle appears the Pawn keeps observing and occluded cells are withdrawn automatically; when it disappears vision is restored without re-aiming. Temporary occlusion is not an interruption.
- Elevated posts: when the observer stands on an enabled MFSF lookout with wall-penetrating rules enabled (`ExperimentalLookout` and `LookoutPenetrateWalls`), the lookout's LOS rule is inherited: only hard opacity (natural rock/thick roof, etc.) blocks, and hard-opaque cells are excluded. Otherwise ordinary opacity is used.
- Sight source: each observer registers as an explicit source via `MapSightRegistry.UpsertCells` (negative sourceId, separate from positive Pawn/building IDs) and never enters the shadowcasting dirty FIFO budget. Stop/interruption/invalidity/map exit/item loss/incapacity/death removes the source and all its cells. Overlapping sources union; stopping one never withdraws another.
- Ally sharing: when both existing ally sharing and "share telescope vision with allies" are enabled, the source writes into the observer faction's normal grid and follows existing `CanShareFrom`/`SharingFactionIds` sharing, terrain sharing and exploration memory. When telescope sharing is disabled, the source writes into the faction's private grid (`~faction.loadID`), readable only by that faction and included in its own fog rendering and exploration memory, not shared with allies.
- Stealth: the telescope only provides cell visibility; it never directly reveals or marks sneaking units. Detection still follows existing MFSF discovery/anti-stealth rules.
- CE: no CE weapon range, ballistics, hit chance, shooting LOS, penetration or damage logic is changed. The telescope only enters Pawn inventory and notifies CE's optional `CompInventory.UpdateInventory()` via a cached reflection bridge so carried mass can be recalculated when CE is present.

### Jobs and interruption
- Standalone `JobDriver_UseTelescope` (JobDef `MFSF_UseTelescope`): stands still, continuously faces the target, shows the handheld overlay while aiming/observing (see asset note), and cannot move or attack simultaneously.
- Start conditions: telescope in inventory, not dead, not downed, not in a mental state, sight and manipulation > 0% and at or above configured thresholds; drafted or undrafted; ground or lookout tower.
- Interruptions: manual cancel/stop, job replacement by move/attack, downing, incapacitation, death, dropping the telescope, sight/manipulation below threshold, leaving the map, or job replacement. Interruption immediately withdraws the sight source. Temporary LOS occlusion does not interrupt.
- Lookout and telescope at the same time: a guard currently working the `MFSF_ManLookout` watch job at the centre of a lookout tower can click "Observe through telescope" directly. While the telescope job owns the Pawn, the lookout tower stays operational (its sight facility and elevated rule remain active) and the guard post is not released. When observation ends (stop, cancel or interruption by another job), the guard automatically retakes the lookout watch job on the next tick if still eligible (not drafted, tower enabled, still at the tower centre, auto-staffing still allows it) and currently idle; otherwise the post is released per the existing rules. If the guard is drafted or the tower is disabled/destroyed during observation, existing rules apply.
- Save/load: relies on native RimWorld Job/JobDriver serialization for the current job, target cell and toil progress. After loading, the observe toil's tick action re-notifies the sight component and rebuilds the overlay in O(1), with no ghost vision or duplicate registration.

### NPC carrying and automatic use
- Carrying is integrated through a Postfix on `PawnInventoryGenerator.GenerateInventoryFor`, running once at Pawn generation. Only eligible NPC fighter kinds (raiders, defenders, patrols, lookout guards: `kindDef.isFighter`, not traders/caravans/prisoners/player faction/colonists, faction tech level ≥ Medieval) receive a deterministic-hash roll (default 35%). Ordinary visitors and caravans do not carry by default, and not every NPC carries. The chance can be changed or set to 0 in Mod settings.
- Automatic use is driven at low frequency by `TelescopeNpcController`, only for Pawns already visited by the bounded MFSF Pawn sampling loop; no extra full-map Pawn scan. NPCs start only from idle jobs (Wait/Wander etc.), aim at a static cell projected from their own facing or the map centre (never reading hidden Pawn positions), rotate direction by 90°, observe for a default 900 ticks and then enter a 1200-tick cooldown. Combat (drafted/Stance_Busy/attack job), incapacity, lost eligibility or disabled auto-use ends the observation immediately. Player-forced or non-telescope jobs are never replaced.
- Auto-use toggle: `TelescopeNpcAutoUse` (default on). When off, NPCs never start observing and any running observation ends at the next check.

### Settings (reuse the existing MFSF settings window)
| Setting | Default | Range / note |
|---|---|---|
| Aim ticks `TelescopeAimTicks` | 180 ticks | 1–6000 |
| Observation diameter (stored as radius `TelescopeRadius`=7) | 15 cells (3–65) | radius 1–32 |
| Max range `TelescopeMaxRange` | 0 (unlimited) | 0–512, 0 = unlimited |
| Cooldown `TelescopeCooldownTicks` | 0 | 0–60000, 0 = none |
| Min sight `TelescopeMinSight` | 0.001 (>0%) | 0.001–1 |
| Min manipulation `TelescopeMinManipulation` | 0.001 (>0%) | 0.001–1 |
| NPC auto-use `TelescopeNpcAutoUse` | On | Can be disabled |
| Ally sharing `TelescopeShareWithAllies` | On | Requires existing ally sharing rules |
| Handheld render `TelescopeHandheldRender` | On | Visible overlay auto-disabled without authorized art |
| NPC carry chance `TelescopeNpcCarryChance` | 35% | 0–100% |
| NPC observe ticks `TelescopeNpcObserveTicks` | 900 ticks | 120–6000 |
| NPC cooldown `TelescopeNpcCooldownTicks` | 1200 ticks | 0–60000 |
| Checks per tick `TelescopeChecksPerTick` | 4 | 1–32 |

All UI labels, Gizmos, item/recipe/job names and descriptions have English and Simplified Chinese entries.

### Performance design
- Explicit sources rebuild only on creation, target/position/radius/penetration/shared-grid change, or local opacity change (`MapSightRegistry.Invalidate` notifies by source bounds). Rebuilds enter the `telescopeDirty` queue and are processed by `UpdateTelescopes` with `TelescopeChecksPerTick` as the per-tick cap, recorded under the `TelescopeUpdate` phase with `TelescopeChecks/TelescopeUpdates/TelescopeMaskBuilds/TelescopeNpcChecks/TelescopeNpcStarts/TelescopeNpcStops` counters.
- No extra periodic cost without telescope users: `UpdateTelescopes` returns immediately when queues/lists are empty; `TelescopeNpcController.UpdatePawn` returns early for Pawns without a telescope.
- Hot paths avoid LINQ, reflection and per-tick allocations; repeated notifications are O(1) dictionary lookups. Local occlusion changes recompute in the same tick within budget; when the budget is exhausted, recomputation may slip to a later tick and the old mask may briefly persist (known trade-off).
- No global Harmony hot-path patches: the only new Harmony patch is the generation-time Postfix on `PawnInventoryGenerator.GenerateInventoryFor`; the Gizmo reuses the existing `Patch_Pawn_GetGizmos`.

### Verification status
- Done: all local `GridTests` pass (including new `TelescopeTests`: region clipping, LOS, occlusion, temporary obstacles, elevated hard opacity, NPC policy, explicit source register/invalidate/remove); `Source/MedievalStealth.csproj` compiles against public RimRef 1.7.5028 + Harmony 3.0.0-rc.2 with 0 warnings/0 errors; `Tools/package_alpha.py` validation passes (see CI artifact).
- **Not done (requires real RimWorld 1.7 + MO + CE/Waylith)**: Gizmo display/click, Targeter selection and outline, JobDriver aiming/progress bar/facing, handheld overlay placement and four directions, lookout elevated rendering and wall-penetrating LOS, fog rendering with shared/private grids, save/load restoration, NPC generated carrying and automatic observation, CE compatibility and performance measurement. No launchable RimWorld exists in this environment; no screenshots or runtime results were fabricated.
