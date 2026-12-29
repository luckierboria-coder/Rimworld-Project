# Progress / 开发进度

## 2026-12-16

### 中文

- 创建独立项目 `WD2-PackAnimalDelivery`，位于 `luckierboria-coder/Rimworld-Project`。
- 已根据公开 WD2 2.0 与 VEF 源码确定接入点：保留 WD2 外层到达处理，仅将地面货物放置转为装入临时驮畜物品栏。
- 驮畜复用 VEF `Outposts.LordJob_Deliver`，目标优先为原版 `CaravanPackingSpot`，随后回退 WD2 交货点和原版贸易投放点。
- 已建立 .NET 10 / RimWorld 1.7 / Harmony 3 GitHub Actions 构建与 ZIP Artifact 工作流。
- 当前状态：源码实现完成，GitHub Actions 已编译通过；未完成游戏内测试。
- 编译参考为仓库共享 RimWorld 1.7.5028 NuGet 包；用户实装版本为 1.7.4984/4985，运行兼容性仍需实测。

### 验证证据

- WD2 公开源码审计基线：`Likewise87/World-Domination-2.0` commit `9de6166cece1fbcd9577ad0ae3524673832409bd`。
- VEF 公开源码审计基线：`Vanilla-Expanded/VanillaExpandedFramework` commit `e83fc1ee3167aa969fc9d48fd0325bed0a32fa39`。
- CI：run `49817141852` 成功；PR 分支 commit `a275e3172424dbf5f7b0c067287b0744f54eae6d`。

### 下一步

1. 检查首次 GitHub Actions 编译日志并修复 API/编译问题。
2. 下载 CI Artifact，核验 ZIP 结构与 DLL 哈希。
3. 在 RimWorld 1.7.4984/4985 实测驮畜抵达、卸货、离图、存读档及货物完整性。

### English

- Created the standalone `WD2-PackAnimalDelivery` project in `luckierboria-coder/Rimworld-Project`.
- Reviewed public WD2 2.0 and VEF source to identify the integration point: preserve WD2's outer arrival handler and redirect only ground-cargo placement into a temporary pack animal's inventory.
- Reuse VEF's `Outposts.LordJob_Deliver`; target the vanilla `CaravanPackingSpot` first, then fall back to WD2's delivery spot and the vanilla trade drop spot.
- Added a .NET 10 / RimWorld 1.7 / Harmony 3 GitHub Actions build and ZIP artifact workflow.
- Current status: source implementation complete; GitHub Actions compilation passed; no in-game testing completed.
- Compile reference: repository-shared RimWorld 1.7.5028 NuGet package. The user's installed version is 1.7.4984/4985; runtime compatibility still requires testing.

### Verification evidence

- WD2 public-source audit baseline: `Likewise87/World-Domination-2.0` commit `9de6166cece1fbcd9577ad0ae3524673832409bd`.
- VEF public-source audit baseline: `Vanilla-Expanded/VanillaExpandedFramework` commit `e83fc1ee3167aa969fc9d48fd0325bed0a32fa39`.
- CI: run `49817141852` passed on PR head commit `a275e3172424dbf5f7b0c067287b0744f54eae6d`.

### Next steps

1. Inspect the first GitHub Actions compilation log and fix API/compiler issues.
2. Download the CI artifact and verify ZIP structure and DLL hash.
3. Test delivery arrival, unloading, map exit, save/load and cargo integrity on RimWorld 1.7.4984/4985.


## CI build evidence / CI 构建证据

### 中文

- GitHub Actions：成功，run ID `49817141852`；PR #89 的 head commit：`a275e3172424dbf5f7b0c067287b0744f54eae6d`。
- 环境：Windows Server 2025、.NET SDK 10.0.405、仓库共享 RimWorld 1.7.5028 / Harmony 3 NuGet 编译参考。
- 结果：`dotnet restore` 成功；`dotnet build -c Release` 成功，0 Warning、0 Error；运行时程序集隔离检查通过；ZIP 安装包生成并上传。
- DLL SHA-256：`5017f810d2720598458f5fbd71c698b188f60fa8b3dcb70969bc08582b87903a`。
- GitHub Actions Artifact：`WD2-PackAnimalDelivery-1.7-alpha`，Artifact ID `17009269450`，保留至 2027-01-15。
- Artifact ZIP SHA-256：`afcaf83cb4be0a3fd7f79a38e3a8a43de571678fb8e31cbe0ecb436a69945d1e`。
- 结论：M1 编译与打包验收通过；M2 实机验收仍未开始。

### English

- GitHub Actions: successful, run ID `49817141852`; PR #89 head commit: `a275e3172424dbf5f7b0c067287b0744f54eae6d`.
- Environment: Windows Server 2025, .NET SDK 10.0.405, repository-shared RimWorld 1.7.5028 / Harmony 3 NuGet compile references.
- Result: `dotnet restore` passed; `dotnet build -c Release` passed with 0 warnings and 0 errors; runtime-assembly isolation check passed; installable ZIP created and uploaded.
- DLL SHA-256: `5017f810d2720598458f5fbd71c698b188f60fa8b3dcb70969bc08582b87903a`.
- GitHub Actions artifact: `WD2-PackAnimalDelivery-1.7-alpha`, artifact ID `17009269450`, retained until 2027-01-15.
- Artifact ZIP SHA-256: `afcaf83cb4be0a3fd7f79a38e3a8a43de571678fb8e31cbe0ecb436a69945d1e`.
- Installable inner ZIP SHA-256: `59e44a80a2812f90cbfd6fe45dd0b89ee2a7edb0a0c0d843feeffa64b6fd0e98`.
- Conclusion: M1 compilation and packaging acceptance passed; M2 in-game acceptance has not started.


## 2026-12-16 — Temporary carrier door access / 临时驮畜开门权限

### 中文

- 根据原版门机制确认：普通动物无法通过关闭的普通门；原版路径与开门判定均经过 `Building_Door.PawnCanOpen(Pawn)`。
- 新增隐藏 Hediff 标记 `WD2PackAnimalDelivery_CarrierMarker`，只添加给本补丁生成的临时驮畜；在 `CanReach` 路径检查前添加，确保初次寻路就能通过普通门。
- Harmony 仅扩展原版 `Building_Door`（精确基类类型）对玩家所属/未认领门的开门许可；敌对阵营门、模组自定义门和门禁逻辑保持原样。
- 在 `Pawn.DeSpawn` 后清除标记；其他动物的全局行为不变，无新增 Tick 扫描。
- 构建工作流现在把 `Defs/` 一并打包，并对 XML 做格式校验。
- 当前状态：GitHub Actions run `49833312712` 编译通过（0 Warning、0 Error），Defs XML 校验及安装包打包通过；实机验证仍待完成。

### English

- Confirmed vanilla door behavior: ordinary animals cannot pass closed ordinary doors; vanilla pathing/open permission checks `Building_Door.PawnCanOpen(Pawn)`.
- Added hidden Hediff marker `WD2PackAnimalDelivery_CarrierMarker`, applied only to this patch's temporary carriers before the initial `CanReach` check so pathfinding can use ordinary doors immediately.
- Harmony extends permission only for exact vanilla `Building_Door` instances owned by the player or unclaimed. Hostile-faction doors, modded door classes and access-control logic remain unchanged.
- The marker is removed after `Pawn.DeSpawn`; global animal behavior is unchanged and no Tick scan is added.
- The build workflow now packages `Defs/` and validates XML syntax.
- Current status: GitHub Actions run `49833312712` passed with 0 warnings and 0 errors; Defs XML validation and package creation passed. In-game validation remains pending.


### 0.1.1-alpha CI verification / 0.1.1-alpha 构建验收

- Commit：`5e856536c8c8cf44fcfd511313cb01f920b7f9e7`。
- GitHub Actions run：`49833312712`，结论 `success`。
- 环境：Windows runner、.NET SDK 10.0.405、共享 RimWorld 1.7.5028 / Harmony 3 编译参考。
- `dotnet restore` 成功；`dotnet build -c Release` 成功，0 Warning、0 Error。
- Defs XML 解析校验通过；ZIP 已包含 About、Defs、README 和唯一运行时 DLL。
- DLL SHA-256：`50c472861235a36f51d6c21aa411f284c7246b6a71aa9a78b4947fd8c4fe0fe1`。
- GitHub Actions Artifact ID：`17016726512`；外层 Artifact SHA-256：`65b205e8711dc1423a87d7dbb91c85a0fea63d34adc6f858b202ca6f11ce78e3`。
- 内层可安装 ZIP SHA-256：`b8dc53232edcb43350cc96be7e7a87788d01b4d9b8cb054070040aa3d66c40cf`。
- 结论：M1 编译与打包验收通过；M2 仍需在 RimWorld 1.7.4984/4985 实机验证门通行、卸货和离图流程。



### Final packaged build / 最终安装包构建

- Docs-bearing branch commit：`5b7f8a83d461abec19db6ded269399bbc08bf854`。
- GitHub Actions run：`49834011244`，结论 `success`；0 Warning、0 Error。
- Artifact ID：`17016548954`；外层 Artifact SHA-256：`e2bf3189f333f5246f9d4e4482fbceeed424fd7af9276bbe4d5c0f933138cf47`。
- 内层可安装 ZIP SHA-256：`f5353a8e99419897f3bcf3fad899eab3adc1c6ad373bf3474634c69f7a8d6975`。
- 最终 DLL SHA-256：`355d8acba3704bc44e8094b89d4e353025f61e6726d2a5b1dc774f4e590c6b01`。
- 已下载并检查内层 ZIP：仅包含补丁 DLL、About、Defs 和 README；两个 XML 均解析通过，运行时 DLL 数量为 1。
- 结论：M1 构建与安装包检查通过；仍未进行 RimWorld 实机验证。

## 2026-12-17 — 0.1.2-alpha regression recovery / 回归修复

### 中文
- 用户确认 0.1.0 能生成驮畜，0.1.1 完全不生成。启动日志没有补丁启动记录，因此精确运行时失败点尚不能确认。
- 源码确认 0.1.1 将地面货运、HediffDef 和门钩子签名检查绑在同一个失败开关；任何开门初始化异常均会禁用地面货运。
- 0.1.2 恢复旧版地面货运独立初始化；开门钩子单独安装，移除不必要的虚方法限制，标记添加失败时仍尝试普通配送。
- 根目录 Assemblies/Defs 配合明确 LoadFolders.xml；Mod 构造、初始化、配送生成和货物转移均有低频日志。保持 WD2 回退与货物实例完整性。
- 状态：实现，CI 与实机验证待完成。用户的 1.7.4985 实机测试仍为最终验收；如失败，请提供本次启动及地面货运抵达后的日志。

### English
- User confirms 0.1.0 spawns carriers, but 0.1.1 never spawns them. The startup log contains no patch startup entry, so the exact runtime failure is unconfirmed.
- Source confirms 0.1.1 coupled ground shipment setup, HediffDef resolution, and door-signature checks behind one failure switch; any door setup exception disables ground delivery.
- 0.1.2 restores independent ground-delivery initialization; door hooks install separately, the unnecessary virtual-method condition is removed, and a marker-add failure still attempts ordinary delivery.
- Root Assemblies/Defs with explicit LoadFolders.xml; low-frequency messages for Mod construction, initialization, carrier spawn and shipment transfer. Preserve WD2 fallback and original cargo instances.
- Status: implemented, CI and in-game validation pending. User runtime 1.7.4985 remains final acceptance; if failure persists, collect a fresh startup and post-arrival log.

### CI and packaged artifact evidence / CI 与安装包证据

- 2026-12-17: GitHub Actions run [50080251548](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50080251548), job `154398746251`; compiled successfully, 0 Warning(s), 0 Error(s). / 编译通过，无警告及错误。
- Source commit / 源码提交: `04ae1dceae89f499bd69f905c21f4542222d9ce1`; PR [#91](https://github.com/luckierboria-coder/Rimworld-Project/pull/91).
- Artifact ID: `17130170802`; ZIP SHA-256: `7961b76b296c0fce42a02740fd04b32586a230cd0cca118c5b4177a48464983b`; DLL SHA-256: `57b68cfd52939f8c38a348e34e4c2c29f066585961abdd7fc95fb758b9f15f20`.
- Validated archive integrity, root load-folder XML, marker XML, About XML and exactly one runtime DLL. / ZIP 完整性、根目录 LoadFolders、标记 XML、About XML 以及唯一运行时 DLL 校验通过。
- Compilation targets 1.7.5028 references; actual 1.7.4985 runtime not yet verified. / 编译参考 1.7.5028，尚未在 1.7.4985 游戏中实测。

## 2026-12-17 — 0.1.3-alpha reachability repair / 寻路修复

### 中文
- 实机日志确认：地面货运钩子确实执行，已生成驮畜，但所有候选卸货点的 CanReach 返回 false；原先回退时删除空驮畜，导致表面上完全不生成。用户确认同一存档和集结点，集结点在城墙内，门来自第三方门 Mod。
- 在 SpawnSetup 前设置标记；从仅精确原版 Building_Door 改为支持继承游戏原生开门权限方法的普通门（含普通多格门）。保留敌对门、明确禁止门和第三方自定义开门权限 override。
- 优先原集结点，最多采样 24 个候选地图边缘入口，实际验证替代入口的路径。若无法抵达指定卸货点，尝试原点附近可达的室外点，再尝试入口附近安全点；仍不可达则保留 WD2 原投放。
- 增加仅在初始化/货运阶段产生的版本、标记、门类及道路连通性诊断。忽略门及围栏的寻路只作诊断，不用于移动。不修改全局栅栏行为，也不穿墙。
- 状态：源码实现，CI/实机验证待完成。尚未明确用户第三方门 Mod 的具体类；若其自定义门禁方法阻拦，需针对该 Mod 源码适配。

### English
- Runtime log confirms the ground shipment hook runs and generates a carrier, but all candidate unload cells fail CanReach; the original fallback deletes the empty carrier, making it appear not to spawn. User confirms the same save and packing spot, within colony walls and a third-party door mod.
- Apply marker before SpawnSetup; support ordinary doors that inherit native game permission methods (including native multi-tile doors), instead of exact vanilla Building_Door only. Preserve hostile/explicitly forbidden doors and custom third-party permission overrides.
- Prioritize the intended spot; sample at most 24 alternative map-edge entries and verify actual reachability. If the intended unload point cannot be reached, try a reachable outdoor cell nearby, then a safe cell near entry; if neither exists preserve WD2 placement.
- Diagnostic messages only at startup/arrival include version, marker, door types and connectivity. Door/fence-ignoring reachability is diagnostic only and never used for movement. No global fence changes or wall traversal.
- Status: source implemented, CI and runtime validation pending. Exact third-party door class is unknown; custom permission overrides may require dedicated source-level integration.

### CI / artifact evidence · 编译与安装包证据

- Run [50085919474](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50085919474), job `154418807244`, success; 0 compiler warnings/errors. / CI 成功，编译 0 警告、0 错误。
- Source commit / 源码提交 `18522d8cc0d7b368724b686f68bbed8b9d9907ea`, PR [#92](https://github.com/luckierboria-coder/Rimworld-Project/pull/92).
- Artifact ID `17131054560`; inner ZIP SHA-256 `6b32fb6ff1d9c5cbedeedf39eb13fc9fc9ab8b3ff88c919ab5685a3f74531f3e`; DLL SHA-256 `6bb70b7dc47e56f7aedcdc7bc8750a0d2fda87e7725b5f64487041e1b48cea20`.
- Verified ZIP CRC, three XML files, root load folder and exactly one runtime assembly. / ZIP 完整性、三份 XML、根目录加载及唯一运行时程序集检查通过。
- Compile reference 1.7.5028; 1.7.4985 and the user's actual gate mod are not yet runtime validated. / 编译参考 1.7.5028；尚未通过 1.7.4985 和用户实际门 Mod 实机验证。

## 2026-12-19 — 0.1.4-alpha door-hook fix / 开门钩子修复

### 中文
- 用户日志（2026-12-19 20:28:21）确认 `0.1.3: ground delivery hooks installed`，但随后 `Door access disabled ... System.ArgumentException: You can only patch implemented methods/constructors. Patch the declared method virtual System.Boolean RimWorld.Building_Door::PawnCanOpen(Verse.Pawn p) instead.`，异常位置为 `InstallDoorHooks` 第 110 行，即对 `Building_MultiTileDoor` 的重复补丁。
- 游戏 1.7.4984 的 `Building_MultiTileDoor` 未声明 `PawnCanOpen`；`AccessTools.Method` 返回继承自 `Building_Door` 的 `MethodInfo`，Harmony 3 拒绝补丁非声明方法。该异常使外层 catch 把 `doorInstalled` 置回 `false`，于是 `MarkCarrier` 跳过隐藏标记，`AllowDeliveryCarrierDoorAccess` 也直接返回，驮畜无法通过围墙上的门，卸货点不可达后回退到墙外投放。
- 0.1.4 将可选多格门探测改为 `AccessTools.DeclaredMethod` 并校验 `DeclaringType == type`，放入独立 try/catch；核心门钩子成功后立即置 `doorInstalled = true`；`MarkCarrier` 不再依赖 `doorInstalled`；创建驮畜失败时记录完整异常。
- 修复提交至 `agent/gpt62/wd2-pack-animal-delivery-20261217-reachability` 分支（PR #92），由仓库既有 GitHub Actions 工作流（.NET SDK 10.0.405 + RimWorld 1.7.5028 NuGet 参考 + Harmony 3）构建 0.1.4-alpha 安装包；实机验证待完成。

### English
- The user's log (2026-12-19 20:28:21) confirms `0.1.3: ground delivery hooks installed`, followed by `Door access disabled ... System.ArgumentException: You can only patch implemented methods/constructors. Patch the declared method virtual System.Boolean RimWorld.Building_Door::PawnCanOpen(Verse.Pawn p) instead.` at `InstallDoorHooks` line 110 — the duplicate patch of `Building_MultiTileDoor`.
- In game 1.7.4984 `Building_MultiTileDoor` does not declare `PawnCanOpen`; `AccessTools.Method` returns the inherited `Building_Door` `MethodInfo`, and Harmony 3 rejects patching non-declared methods. The exception made the outer catch reset `doorInstalled` to `false`, so `MarkCarrier` skipped the hidden marker and `AllowDeliveryCarrierDoorAccess` returned immediately; carriers could not open compound doors, the unload point was unreachable, and cargo fell back outside the wall.
- 0.1.4 switches the optional wide-door probe to `AccessTools.DeclaredMethod` with a `DeclaringType == type` check inside its own try/catch; sets `doorInstalled = true` immediately after the core door hooks succeed; decouples `MarkCarrier` from `doorInstalled`; logs the full exception on carrier setup failure.
- The fix was committed to branch `agent/gpt62/wd2-pack-animal-delivery-20261217-reachability` (PR #92) and is built by the repository's GitHub Actions workflow (.NET SDK 10.0.405 + RimWorld 1.7.5028 NuGet references + Harmony 3) as a 0.1.4-alpha package; in-game validation remains pending.

### CI and packaged artifact evidence (0.1.4-alpha) / CI 与安装包证据

- 2026-12-19: GitHub Actions run [50499342109](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50499342109), job `155818975342`, `success`; 0 compiler warnings/errors. / 编译成功，0 警告、0 错误。
- Source commit / 源码提交: `97d9eea51483d2d3274778f375bc9a9810213c11`, PR [#92](https://github.com/luckierboria-coder/Rimworld-Project/pull/92).
- Artifact: `WD2-PackAnimalDelivery-1.7-v0.1.4-alpha` (ID `17313709614`); inner ZIP `WD2-PackAnimalDelivery-1.7-v0.1.4-alpha.zip`; DLL SHA-256 `ddf36ff1ae97e0f37cb853771aee728f0ec251aadaf7ea9f24e81817233d3bfa`; README SHA-256 `49ff5e846ef63cca5952ddecc7c9414a2d91bf567f8b4bcf7aac18ea2d99a14b`.
- Verified the packaged ZIP contains only About, Defs, LoadFolders.xml, README.md and one runtime DLL; installed into the user's RimWorld 1.7.4984 mod folder. / 已校验 ZIP 仅包含 About、Defs、LoadFolders.xml、README.md 与唯一运行时 DLL，并安装到用户 RimWorld 1.7.4984 Mod 目录。
- In-game validation on 1.7.4984 remains pending (requires a game restart). / 1.7.4984 实机验证仍待完成（需重启游戏）。

## 2026-12-20 — 0.1.5-alpha carrier rope-block / 禁止牵引临时驮畜

### 中文
- 需求：生成的临时驮畜不准被牵引（原版 `TakeToPen` / `TakeRoamingAnimalsToPen` / `RebalanceAnimalsInPens` 的“牵引”工作，以及右键牵引、远行队集结牵引）。这些牵引会调用 `Pawn_RopeTracker.CreateRope` 打断驮畜当前的 `LordJob_Deliver`，导致货物滞留或配送失败。
- 0.1.5 新增 `InstallRopeHooks()`，对带隐藏标记的临时驮畜屏蔽 7 个原版入口：`AnimalPenUtility.NeedsToBeManagedByRope`、`WorkGiver_TakeToPen.JobOnThing`、`JobDriver_RopeToPen.ShouldOpportunisticallyRopeAnimal(Pawn)`、`JobDriver_RopeRoamerToHitchingPost.ShouldOpportunisticallyRopeAnimal(Pawn)`、`Pawn_RopeTracker.RopePawn`、`Pawn_RopeTracker.RopeToSpot`、`GatherAnimalsAndSlavesForCaravanUtility.CanRoperTakeAnimalToDest`。普通动物不受影响。
- 启动日志输出 `0.1.5: temporary carrier rope-block hooks installed (7 hooks)`；牵引钩子独立安装，失败不影响地面配送。实机验证待用户重启游戏后确认。

### English
- Requirement: spawned temporary carriers must not be roped (vanilla `TakeToPen` / `TakeRoamingAnimalsToPen` / `RebalanceAnimalsInPens` "rope" work, right-click rope orders, and caravan gathering). Roping calls `Pawn_RopeTracker.CreateRope`, which interrupts the carrier's `LordJob_Deliver` and can strand the shipment.
- 0.1.5 adds `InstallRopeHooks()`, filtering 7 vanilla entry points for marked temporary carriers: `AnimalPenUtility.NeedsToBeManagedByRope`, `WorkGiver_TakeToPen.JobOnThing`, `JobDriver_RopeToPen.ShouldOpportunisticallyRopeAnimal(Pawn)`, `JobDriver_RopeRoamerToHitchingPost.ShouldOpportunisticallyRopeAnimal(Pawn)`, `Pawn_RopeTracker.RopePawn`, `Pawn_RopeTracker.RopeToSpot`, and `GatherAnimalsAndSlavesForCaravanUtility.CanRoperTakeAnimalToDest`. Ordinary animals are unaffected.
- Startup logs `0.1.5: temporary carrier rope-block hooks installed (7 hooks)`; rope hooks install independently and never disable ground delivery. Runtime confirmation awaits a game restart by the user.

### CI and packaged artifact evidence (0.1.5-alpha) / CI 与安装包证据

- 2026-12-20: GitHub Actions run [50573467679](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50573467679), job `156050465585`, `success`; `Build succeeded`, 0 Warning(s), 0 Error(s). / 编译成功，0 警告、0 错误。
- Source commit / 源码提交: `d98b6b63950a1aed6e2e4daa105d9d437a02c468`, PR [#92](https://github.com/luckierboria-coder/Rimworld-Project/pull/92).
- Artifact: `WD2-PackAnimalDelivery-1.7-v0.1.5-alpha` (ID `17344900482`); inner ZIP `WD2-PackAnimalDelivery-1.7-v0.1.5-alpha.zip`; DLL SHA-256 `36bd48f1f4d0e8560c75d8b50fb540e3d1e42f59ef295e6b619966df59b63cf8`; About.xml SHA-256 `cb71380548d94c698f4189ec63255f62f6014177e0caed1873166d6e66806ab7`.
- Verified the packaged DLL contains the 0.1.5 rope-block strings (`0.1.5: temporary carrier rope-block hooks installed`, `RopePawn`, `RopeToSpot`, `NeedsToBeManagedByRope`, `JobOnThing`, `ShouldOpportunisticallyRopeAnimal`, `CanRoperTakeAnimalToDest`); installed into the user's RimWorld 1.7.4984 mod folder. / 已校验 DLL 含 0.1.5 牵引屏蔽逻辑，并安装到用户 RimWorld 1.7.4984 Mod 目录。
- In-game validation on 1.7.4984 remains pending (requires a game restart). / 1.7.4984 实机验证仍待完成（需重启游戏）。

## 2026-12-20 — 0.1.6-alpha vanilla-only carriers / 驮畜只准用原版动物

### 中文
- 需求：生成的驮畜只准使用原版动物，避免模组动物（用户存档中曾出现 `Jade_Dragon` 等模组驮畜）被选为配送驮畜。
- 0.1.6 修改 `ChooseKind`：遍历 `map.Biome.AllWildAnimals` 时，仅接受 `modContentPack` 为核心或官方 DLC（`IsOfficialMod || IsCoreMod`）且 `race` 定义同样来自官方内容包的可驮运动物；没有符合条件的候选时回退原版 `Muffalo`。选择之外的配送、牵引屏蔽、开门权限逻辑不变。
- 实机验证待用户重启游戏后确认。

### English
- Requirement: spawned carriers must use vanilla animals only, so modded pack animals (e.g. `Jade_Dragon` previously seen in the user's save) are never chosen.
- 0.1.6 changes `ChooseKind`: when scanning `map.Biome.AllWildAnimals`, only pack-capable animals whose `modContentPack` is Core or an official expansion (`IsOfficialMod || IsCoreMod`) and whose `race` def comes from the same official pool are eligible; falls back to vanilla `Muffalo` when none qualify. Delivery, rope blocking and door access logic are unchanged.
- Runtime confirmation awaits a game restart by the user.

### CI and packaged artifact evidence (0.1.6-alpha) / CI 与安装包证据

- 2026-12-20: GitHub Actions run [50576761808](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50576761808), job `156060793180`, `success`; build succeeded with 0 Warning(s), 0 Error(s). / 编译成功，0 警告、0 错误。
- Source commit / 源码提交: `3b4107c` (branch `agent/gpt62/wd2-pack-animal-delivery-20261217-reachability`, PR #92).
- Artifact: `WD2-PackAnimalDelivery-1.7-v0.1.6-alpha` (ID `17345029025`); DLL SHA-256 `6a1473d3968bb3a2d19d19f32bee32b1671646a11c8ded3467e87fc8f69e8074`; About.xml SHA-256 `f6e8ac7b1049089a9505c89276ade02492e894a20df4b931f1f4c053c494f78f`.
- Verified the packaged DLL contains the 0.1.6 vanilla-animal filter strings (`IsOfficialMod`, `IsCoreMod`, `modContentPack`, `ChooseKind`, `Muffalo`); installed into the user's RimWorld 1.7.4984 mod folder. / 已校验 DLL 含原版动物过滤逻辑并安装到用户 Mod 目录。
- In-game validation on 1.7.4984 remains pending (requires a game restart). / 1.7.4984 实机验证仍待完成（需重启游戏）。

## 2026-12-20 — 0.1.7-alpha dedicated WD outpost unloading spot / 独立 WD 前哨卸货点

### 中文
- 需求：卸货点不再使用原版远行队牵引点，改为本 Mod 自己的 WD 前哨卸货点，贴图沿用原版远行队牵引点。
- 0.1.7 新增 `Defs/ThingDefs/WD2PackAnimalDelivery_OutpostUnloadSpot.xml`：杂项分类可建造的 1x1 标记（`ParentName="BuildingBase"`，`WorkToBuild=0`、`useHitPoints=false`、`passability=Standable`、`altitudeLayer=FloorEmplacement`），贴图复用原版 `Things/Building/Misc/CaravanHitchingSpot`，不带 `CompHitchingSpot`，因此不会成为远行队/拴系点。另附 `Languages/ChineseSimplified/DefInjected/ThingDef/WD2PackAnimalDelivery_OutpostUnloadSpot.xml`（“WD前哨卸货点”）。
- `TryCreateCarrier` 的 `AddSpots` 顺序改为：`WD2PackAnimalDelivery_OutpostUnloadSpot` → `TSA_WD_OutpostDeliverySpot` → 原版贸易投放点，不再读取 `CaravanPackingSpot`。工作流新增 `Languages/**` 触发路径、XML 校验与打包复制。
- 实机验证待用户重启游戏后确认。

### English
- Requirement: stop using the vanilla caravan packing spot and add a dedicated WD outpost unloading spot that reuses the caravan hitching spot graphic.
- 0.1.7 adds `Defs/ThingDefs/WD2PackAnimalDelivery_OutpostUnloadSpot.xml`: a buildable 1x1 Misc marker (`ParentName="BuildingBase"`, `WorkToBuild=0`, `useHitPoints=false`, `passability=Standable`, `altitudeLayer=FloorEmplacement`) reusing the vanilla `Things/Building/Misc/CaravanHitchingSpot` graphic, without `CompHitchingSpot`, so it is not a caravan/roping hitching spot. Adds `Languages/ChineseSimplified/DefInjected/ThingDef/WD2PackAnimalDelivery_OutpostUnloadSpot.xml` with the Chinese label “WD前哨卸货点”.
- `TryCreateCarrier`'s `AddSpots` order is now: `WD2PackAnimalDelivery_OutpostUnloadSpot` → `TSA_WD_OutpostDeliverySpot` → vanilla trade drop spot; `CaravanPackingSpot` is no longer read. The workflow now triggers on `Languages/**`, validates its XML and copies it into the package.
- Runtime confirmation awaits a game restart by the user.

### CI and packaged artifact evidence (0.1.7-alpha) / CI 与安装包证据

- 2026-12-20: GitHub Actions run [50577964531](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50577964531), job `156064506350`, `success`; `Build succeeded`, 0 Warning(s), 0 Error(s). / 编译成功，0 警告、0 错误。
- Source commit / 源码提交: `4b3a0ff` (branch `agent/gpt62/wd2-pack-animal-delivery-20261217-reachability`, PR #92).
- Artifact: `WD2-PackAnimalDelivery-1.7-v0.1.7-alpha` (ID `17346162171`); DLL SHA-256 `f53bfb322c0c48c550a72b6c980026c103fc4bc9043f8719c7fc69c13473dcf0`; Defs XML SHA-256 `f857d8eb1f37813122114e35f0b81d6ef7e785dc84c56ffdb642cd88ab20c0b0`.
- Verified the package includes `Defs/ThingDefs/WD2PackAnimalDelivery_OutpostUnloadSpot.xml` and `Languages/ChineseSimplified/DefInjected/ThingDef/WD2PackAnimalDelivery_OutpostUnloadSpot.xml`; DLL references the new def and no longer contains `CaravanPackingSpot`. Installed into the user's RimWorld 1.7.4984 mod folder. / 已校验包内含新卸货点定义与中文翻译，DLL 不再引用 `CaravanPackingSpot`，并安装到用户 Mod 目录。
- In-game validation on 1.7.4984 remains pending (requires a game restart). / 1.7.4984 实机验证仍待完成（需重启游戏）。
