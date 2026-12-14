# Common Sense Performance 1.6 — M5 集成源码

**构建状态：** M5 已使用现有 GitHub Actions 针对 RimWorld 1.6.4871 成功编译（0 错误）。未验证游戏行为/TPS 兼容性。

## 权威上游与目标
- Common Sense 1.6 源码：https://github.com/catgirlfighter/RimWorld_CommonSense（Source/CommonSense16/CommonSense）
- 已审计热路径：Utility.SelectAllFilth、Utility.OptimizePath、OpportunisticTasks.Cleaning_Opportunity、IngredientPriority.PreProcess / DoSort、JobGiver_DoBIll_Rework、Utility.CleanFilthToil、MealStacking、RandomIngredients。
- 上传原版 1.6 CommonSense.dll SHA（Git blob）：145f41329d2f69b03fac198a6132ad1bf8ad6c61；审计时匹配上游。

## 组件
1. M1：单遍污物候选选择，消除重复 LINQ 枚举。
2. M2：Cleaning_Opportunity 第三次寻路的可证明空结果剪枝（原版启用时）。
3. M3-A：仅 8+ 候选时，在成分 List.Sort 前对 MedicalPotency 和腐烂桶键作单次调用快照，保留原比较器；私有 helper Prefix，无跨 Tick 缓存。
4. M3-B：消除 Common Sense 私有扩展储存搜索的冗余 GetSlotGroup() 请求，保留集合顺序、验证器及 pawn.CanReach。
5. M4：优化清洁目标与成分 ThingCount 队列贪心排序，比较/平局规则相同，减少列表/位置重复读取；不跨 Tick 缓存 CleaningSpeed 或地形清洁因子。
6. M5：M3/M4 可关闭设置、逐目标 Harmony 冲突拒绝安装、精确签名检查、异常回退、源码审计、构建流水线及回归清单。

## 兼容和验证边界
独立补丁，不替换原 Common Sense DLL。不全局修补 Pawn 寻路、WorkGiver_DoBill、属性计算或线程。各补丁拒绝附加到已 Harmony 修补目标；运行时异常禁用受影响模块至本次游戏会话结束，回退上游逻辑。未验证与用户 Missile Girl、Performance Fish、Performance Optimizer、Common Sense - Fix 等实际 Mod 兼容性；需游戏加载及 Harmony 补丁清单和实机分析。

## 明确排除的高风险优化
- 跨 Tick 缓存寻路、清洁速度、预约、房间归属、工作设置。
- 重写属性依赖的 CleanFilthToil tickAction（地形/属性变化影响结果）。
- 替换 Common Sense 全局引擎 transpiler。
- 无精确程序集测试时重写 Job 构建使用的 IngredientPlaceCellsInOrder 或 JumpIfTargetInsideBillGiver 反射。
- 更改 List.Sort 平局行为或替换贪心排序算法。
- 多线程 Pawn 工作处理。

## 测试与回滚
1. 在 Harmony + Common Sense 后安装；勿与旧 M1/M2 副本共装；Missile Girl 保持推荐位置。
2. 首次启动用备份测试档，核对 [CS Perf] / [CS Perf M2] / [CS Perf M3-A] / [CS Perf M3-B] / [CS Perf M4-*]。
3. 测试工作前后脏车间清洁、医疗照料、大房间、门、允许区、WorkGiver 预约、药品/食物仓、腐烂偏好、配方成分、工作账单、Pawn 搬运能力。
4. 用 Dubs Performance Analyzer 对比相同存档快照、速度、镜头、Tick 窗口：TPS、Update/Tick、CleanOnOpportunity/SelectAllFilth、Cleaning_Opportunity/FindPathNow、成分搜索与队列排序、GC Alloc。
5. 分别测试功能开关及与 Missile Girl、Performance Fish、Performance Optimizer 组合。编译成功不是兼容证据。
6. 异常行为时关闭单独 M3/M4 功能（重启）或移除独立补丁，原 Common Sense 不变。

## 构建及产物
既有 GitHub Actions 使用 Krafs.Rimworld.Ref 1.6.4871、Lib.Harmony、net472。编译验证后发布 ZIP 至 dist-artifacts/CommonSense_Performance_1.6_M5.zip。

---

# Common Sense Performance 1.6 — M5 integrated source

**Build status:** M5 successfully compiled with existing GitHub Actions for RimWorld 1.6.4871 (0 errors). Gameplay/TPS compatibility is NOT verified.

## Authoritative upstream and targets
- Common Sense 1.6 source: https://github.com/catgirlfighter/RimWorld_CommonSense (Source/CommonSense16/CommonSense)
- Audited the following hot-path implementations: Utility.SelectAllFilth, Utility.OptimizePath, OpportunisticTasks.Cleaning_Opportunity, IngredientPriority.PreProcess / DoSort, JobGiver_DoBIll_Rework, Utility.CleanFilthToil, MealStacking, RandomIngredients.
- Original uploaded 1.6 CommonSense.dll SHA (Git blob): 145f41329d2f69b03fac198a6132ad1bf8ad6c61; matches upstream at audit time.

## Included components
1. M1 — one-pass filth candidate selection, removing repeat LINQ enumeration.
2. M2 — provable null-result pruning of third path search in Cleaning_Opportunity (when enabled in original).
3. M3-A — single-call snapshots of MedicalPotency and rot-bucket keys before ingredient List.Sort, preserving the original comparator, only for 8+ candidates; private helper Prefix; no cross-tick caches.
4. M3-B — eliminate a redundant GetSlotGroup() request in Common Sense's private extended storage search, preserving collection order, validators, and pawn.CanReach.
5. M4 — optimize greedy ordering for cleaning targets and ingredient ThingCount queues, same comparison/tie rules, fewer repeated list/position reads. No cross-tick caching of CleaningSpeed or terrain cleaning factor.
6. M5 — opt-out settings for M3/M4, per-target Harmony conflicts fail closed, exact signature checks, error fallbacks, source audit, build pipeline and regression checklist.

## Compatibility and verification boundary
This is an independently installed patch (no original Common Sense DLL replacement).
It does NOT globally patch pawn paths, WorkGiver_DoBill, stat calculations, or threading.
Each patch refuses to attach to an already Harmony-patched target. Runtime exceptions disable the affected module for the remainder of that game session and fall back to upstream logic.
**Unverified**: actual runtime compatibility with the user's Missile Girl, Performance Fish, Performance Optimizer, Common Sense - Fix or other installed mods. Those need a loaded Game + Harmony patch list and in-game profiling.

## Explicitly excluded high-risk optimizations
- Cross-tick caching of pathfinding, cleaning speeds, reservations, room membership, work settings.
- Rewriting stat-dependent CleanFilthToil tickAction (terrain/stat changes can alter results).
- Replacing Common Sense's global game-engine transpilers.
- Rewriting IngredientPlaceCellsInOrder or JumpIfTargetInsideBillGiver reflection used by job construction without exact assembly-level tests.
- Changing List.Sort tie behavior or the greedy ordering to another algorithm.
- Multithreaded pawn work processing.

## Test and rollback
1. Install after Harmony + Common Sense. Do not install alongside older M1/M2 copies. Keep Missile Girl in its recommended position.
2. Use a backed-up **test save** for first startup. Verify console messages [CS Perf] / [CS Perf M2] / [CS Perf M3-A] / [CS Perf M3-B] / [CS Perf M4-*].
3. Test: dirty workshop cleaning before/after job, tending, giant rooms, doors, allowed zones, WorkGiver reservations, medicine and food stockpiles, spoiling preference, recipe ingredient choice, work bills, pawn carrying capacity.
4. With Dubs Performance Analyzer compare identical save snapshots, speed, camera area and tick windows: TPS, Update/Tick time, CleanOnOpportunity/SelectAllFilth, Cleaning_Opportunity/FindPathNow, ingredient search and queue ordering, GC Alloc.
5. Test feature toggles individually and paired with Missile Girl, Performance Fish and Performance Optimizer. Never interpret successful compilation as compatibility proof.
6. On any unexpected behavior, uncheck individual M3/M4 features (restart) or remove this independent patch. Existing Common Sense is not modified.

## Build and artifacts
Build on existing GitHub Actions pipeline using Krafs.Rimworld.Ref 1.6.4871, Lib.Harmony and net472. On a verified compilation, the release ZIP is published at dist-artifacts/CommonSense_Performance_1.6_M5.zip.
