# M0 development ledger — 2026-12-08
## Approved scope
Distance/route eligibility only. No declaration, combat, random-weight, scheduling, diplomacy or resolution redesign. Normal cap defaults to 60, world-war cap is twice configured normal cap. Native passability (including ocean) is authoritative; passable ocean x1.5. No new path engine. All RimPacts strategic attack entrances must be covered before release.
## Verified CI
- 0a588d4: core 25/25, run 47952922422.
- 04ec504: native path adapter reference smoke build, run 47953486594, success.
- e89e822: native sea policy, bridge, hook prototypes. Run 47954884189: 26/26 core assertions; integration build 0 errors, 1 warning (unbound prototype Bridge). These are reference builds, not live RimWorld 1.7.9790 tests.
## Current development
Build 04: special candidate filters and settings. No auto-installer or user-installable package until coverage and actual assembly checks complete.
## IL coverage audit
Reopened supplied RimPacts 1.7 DLL; call tokens and offsets refer to that binary, not source line numbers.
- MpQueueOffensive: LINQ FirstOrDefault at IL_015f before new conquest IL_016a; actor local 0.enc.
- MpPurgeQueue: FirstOrDefault IL_01a8 before purge creation IL_01b3; actor local 0.cus.
- MlQueueCrusadeOffensive: FirstOrDefault IL_019e before conquest IL_01a9; actor component.mlImperium.
- N6OffensiveNow: FirstOrDefault IL_007c before conquest IL_0087; actor arg 1.
- YrFateTarget: RandomElementWithFallback IL_0041, candidate Where IL_003b; actor arg 1. Called as fallback by ProcessOffensivePlans at IL_0539.
- WorldWarTreeQuarterAutoRetake: random faction selection IL_00c1, target local 4; queues offensive plan IL_0185.
- WorldWarQuestPickAssault: OrderLikeReachable at IL_00d3, also calls CanOrderPuppetAttack; WorldWarLotBordersBuyer also calls OrderLikeReachable, so do NOT globally patch that helper (land purchase is not an attack).
- RaceDipNextSysOffensiveBlocked is called from ResolveOffensiveInner; do not globally add new distance checks to combat settlement via that helper.
- WorldWarRaidPickSender: candidate faction list add IL_0112, map arg 2; requires explicit map-target semantics before hooking.
## Remaining coverage
Direct PendingConquest construction callers (21 total): AtFrontRoll, AtFrontAttack, AtTargetStrike, MpQueueOffensive, MpPurgeQueue, MhOrderAttack, AxRaidOpen, N6OffensiveNow, AdRetakeTry, HyLandRequest, MlQueueCrusadeOffensive, MlSkyRequest, OsOrderAttack, NxDevSpectatePair, TtWarnChosen, RkPmcRogueStrike, RkSdPurgeStart, VnPunitiveRun, AnnounceOffensive, OrderPuppetAttack, ResolveConquestAfterDefendLoss. Last is resolution and needs distinction from new attacks. AnnounceOffensive callers: LgcRiseAnnounce, RlKnPurgeRaidStart, EpPendAnnounce, TtWarTry, WfAnnounce, Ft2StartTrack, TryRevertConquered, RunOffensiveDirection, ProcessOffensivePlans. Audit before resources, counters and announcements; do not cancel after side effects.
## Unresolved
Exact 1.7.9790 runtime, native callback semantics, candidate scope invalidation during ownership/treaty changes, explicit NPC bilateral treaty sources, CBF/VOE/EES coverage, direct player orders, world-war raids and special operations, save/TPS tests. Reference builds use 1.7.5028 / .NET 10 / Harmony 3.0.0-rc.10. Original game/mod binaries must remain outside public git.

## Build 04 implementation update
Added uninstalled audited candidate filters for four ordered special conquest paths, YrFateTarget fallback, world-war auto-retake actor selection, and a caller-specific WorldWarQuestPickAssault reachability adapter. No global OrderLikeReachable hook. Added persisted settings prototype (integer 1–300 technical UI bound; normal default 60, WW doubles). No automatic patch activation or live gameplay tests yet. Retake local binding and all hooks require exact IL/runtime validation. The larger direct-conquest/announcement coverage audit remains open.

### Build 04 CI result
Commit f1c0714, [run 47955620682](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/47955620682): core 26/26 assertions passed; integration smoke build succeeded with 0 warnings and 0 errors. This establishes reference compilation only, not live Harmony installation, actual-game execution, complete attack-entry coverage or TPS validation. Next work: direct conquest/announcement call sites, caller resource side effects, world-war raid sender filtering, exact target binary validation, installation and package tests. The repo remains on a development branch; no installable mod released.

## Build 05 implementation
Actual binary SHA-256: RimPacts 96435aec35c7bd84c435597a04aadf978bda985cec60b16cd0a2ac76878c8422; Assembly-CSharp 0be7a7ea4b3111d4430f45b36c234a5e43287880b0514b23915f2ef9a0629e16. Verified MhOrderAttack IL_008b before silver; HyLandRequest IL_002e before favor; OsOrderAttack IL_00c1/00e6 before both FirstOrDefault calls; MlSkyRequest IL_003e before silver; WorldWarRaidPickSender IL_0112 at List<Faction>.Add. Added corresponding uninstalled hooks. Map target check uses effective settlement ownership where available, otherwise map parent faction and tile; missing owner fails admission. Sky request currently checks selected target before charging, not yet full candidate-pool filtering. Raid rejection counters for other mods are preserved; a separate GWP counter is not added. Remaining: caller-specific direct conquest paths and actual Harmony/runtime validation. No installable package yet.

### Build 05 CI result
Commit f930bad, [run 47956227393](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/47956227393): both jobs succeeded; integration 0 errors, 0 warnings; core 26/26 assertions. Rechecked exact game binary IL: FloodPathsWithCost invokes the terminator at IL_0355 after dequeue, stale queue checks, neighbor relaxation and marking the node closed. Its priority queue uses IntMinComparer, so first settled target gives minimum cost. FindPath reads layerMovementDifficulty and applies 3300 x difficulty x road multiplier before integer conversion. PerceivedMovementDifficultyAt reads the same cached array. Region OwnerLoadIdAt uses -1 as unowned; EnsureBuilt can defer inside a batch, so stale/unavailable ownership handling still needs runtime integration. Added fingerprints of 16 audited RimPacts methods to guard future exact-target hook activation. Fingerprints alone do not prove IL injection or runtime behavior. Remaining direct/announcement entrance coverage and live tests still block a complete release.


## Build 06 update
The first Build 06 integration smoke attempt exposed three C# compile errors in the new direct-special hook (one unused helper return type and two MethodBase/MethodInfo return-type checks). They were corrected in commit 42fef94. The corrected CI run 47986680018 succeeded: core 31/31 assertions; integration build 0 warnings and 0 errors. Added exact binary fingerprints for 12 direct-conquest callers and the nested VnPunitiveRun settlement predicate. Added pre-cost Vn punitive target preflight and filtered target pool. The installer remains deliberately uncalled pending runtime Harmony smoke tests.


## Build 08 audit expansion
Added exact early checks for LgcRiseAnnounce, EpPendAnnounce and WfAnnounce before their pending-event records; RlKnPurgeRaidStart rechecks PickTarget's selected target before creating its purge record; Ft2StartTrack checks the resolved attacker/target before creating the persistent track; TryRevertConquered checks the original-owner retake before revolt/corridor state changes. Added fingerprints for these six methods. Fixed MlSkyRequest's pre-silver guard to branch before loading the target/price arguments, preventing an invalid IL evaluation-stack return on rejection. Build 07 CI run 47987246049 succeeded: core 31/31, integration 0 warnings/0 errors. Build 08 compile pending.


## Build 09 — mod bootstrap and packaging
Added GwpMod, persisted opt-in setting (disabled by default), safe assembly discovery, fingerprint-gated startup installation, explicit uninstall, Mod/About metadata, CI staging and ZIP artifact. Latest baseline before this change: commit db9563d, run 47988048645 success (core 31/31, integration 0 warnings/errors). This build is the first staged test package, not a release. No game runtime validation has been performed; keep integration disabled in normal saves.


## Build 10 — diagnostics and path-safety hardening
Added opt-in rejection diagnostics (off by default), a post-install invariant requiring every fingerprinted strategic target method to receive a GWP-owned patch, and safe above-cap edge cost if the native flood callback evaluates an edge before the impassability predicate. Expanded core policy tests for directional alliance precedence and inconsistent two-pass search results. Build 09 CI passed: core 31/31; integration 0 warnings/errors; opt-in Mod ZIP uploaded as artifact 16137657279. Runtime Harmony execution remains untested; package checkbox defaults OFF.


## Build 10 follow-up
Added optional route-rejection diagnostics, runtime patch-count invariant (all 35 fingerprinted strategic methods must receive a GWP hook), safe blocked-edge sentinel in the native search adapter, and expanded policy assertions. Added a disposable-save test protocol. The latest CI for commit 750015e is running; do not call this build validated until that run completes.


### Build 10 CI result
Commit 7d4dfa0, [run 47992743280](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/47992743280): core 35/35 assertions passed; integration build 0 warnings/0 errors; staged opt-in ZIP artifact ID 16137982060 (37,727 bytes). Earlier attempt bf1fc73 failed on the debug setting's static reference; corrected in 750015e and the final build passed. The runtime smoke protocol is in RUNTIME_SMOKE_TEST.md. Still not runtime-validated in RimWorld; keep Enable experimental integration OFF in normal saves.


## Build 10 metadata refinement
Declared Harmony and RimPacts package dependencies and load-after ordering in Mod/About/About.xml. RimPacts package ID is wowgag.RimPacts. No source/game binaries were added to the repository.


### Build 10 final metadata CI
Commit 8d98a9a, [run 47993286251](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/47993286251): core 35/35; integration build 0 warnings/0 errors; opt-in package artifact ID 16136429607 (37,816 bytes). Mod metadata now declares Harmony (brrainz.harmony) and RimPacts (wowgag.RimPacts) dependencies and load order. This package is ready for disposable-save smoke testing only; it is not release-validated.

## Build 11 — NPC treaty audit and scoped batch search
Reopened exact RimPacts DLL. NpcTreatyBetween only compares AllyOf(a) with b; ActiveTreaty index has one counterparty. Added mutually active NPC trade league as friendly x1.5 (not military ally), using verified native pair/active APIs. Other special truce types not assumed. Pre-indexed origin/blocker sets, memoized faction-level politics, added adaptive bounded multi-target native search using terminal-only enemy settlements, and removed broad snapshot scope from the potentially mutating ProcessOffensivePlans loop. Fixed early hard-block edge handling. Shared core comparison tests expanded. See NPC_DIPLOMACY_AND_BATCH_AUDIT.md. Runtime and TPS validation remain open; CI reference build only.

### Build 11 verification
Commit 31f41ff, CI run 47997732744: 43/43 core assertions passed; integration compiled with 0 warnings and 0 errors; opt-in package artifact 16140150829 (39,906 bytes). Independent test-only directed positive-edge graph model: 250 deterministic random graphs and 4,971 target comparisons matched per-target versus terminal-blocker batch search. This is not an execution test of RimWorld's native pathfinder. No live TPS measurements, Harmony application test or save compatibility validation yet.

## Build 12 — user-approved advanced settings and on-demand diagnostic
Persisted configurable ally/same-bloc, friendly treaty, ocean, world-war and third-party cost factors, plus two blockade toggles and restore-design-defaults. Factors are 0.5–4.0 in 0.5 steps so native quarter-tick integer precision remains exact. Normal cap remains 1–300 subject to dynamic 600 maximum world-war cap. Default policy unchanged. Added read-only diagnostic window accessible via settings and a separate world-object gizmo hook, with explicit calculation, actual current owner, all valid origin count, budget, minimum within budget and reason. Does not calculate paths on Draw or add ticking. No path line overlay. Native integration remains experimental and default OFF. Diagnostic requires audited binaries and a loaded world. No runtime test yet.

### Build 12 CI result
Commit bab084b, run 47999366335: 55/55 core assertions, integration reference compilation 0 errors/0 warnings. Artifacts: [{"id":16140976141,"name":"GWP-M0-core-dev-NOT-A-MOD","size":7581,"expired":false},{"id":16139234338,"name":"RimPacts-GWP-M0-DEV-opt-in","size":46925,"expired":false}]. Advanced settings and read-only diagnostic are implemented, but not yet verified in actual RimWorld 1.7.9790. UI is English; no map route overlay, no exact over-budget route cost. Test settings persistence, reset behavior, world map gizmo, diagnostic with integration disabled/enabled, and policy equivalence with defaults before release.


## Build 13 — dedicated military audit logging
- Added a dedicated GWP audit directory under the RimWorld Config folder, separate from Player.log.
- Added persisted audit levels: Off, Basic events, Military decision audit (default), and Detailed search trace.
- Level 1 records integration install/uninstall, assembly discovery failures, fingerprint/Harmony failures and route-check exceptions.
- Level 2 records each GWP route eligibility decision with the hook entry point when scoped, attacker/defender, target tile, allow/reject reason, minimum cost, configured budget, origin count and world-war context.
- Level 3 adds native-search edge evaluations, tile political context, settled-tile costs, batch target/depth-block results and cache/flood counters. It is a bounded search trace, not a reconstructed final path polyline: RimWorld's FloodPathsWithCost callback does not expose a predecessor chain.
- Audit writes are queued and flushed by a background worker. Queue is bounded; files roll by UTC date and 5 MiB, with retention capped to 14 files / 100 MiB. Overflow is counted and reported.
- No route policy, movement cost, target ordering, random selection or war-resolution behavior is intentionally changed by the audit layer.
- Build/CI and in-game verification pending.


### Build 13 CI result
Commit 4e3c2a4, [run 48020915757](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/48020915757): core 55/55 assertions passed; integration compiled with 0 warnings and 0 errors; opt-in package artifact 16149982046 (53,514 bytes). This is a successful reference build, not a live RimWorld runtime validation. The audit file writer, queue/rotation behavior, and in-game settings persistence still need disposable-save testing.


## Build 14 — remove assembly fingerprint gate and bilingualize user-facing UI
- Removed the RimWorld/RimPacts file SHA-256 allowlist and all pre-recorded target-method IL hashes.
- Removed metadata-token/RID guards from direct and special transpilers; target entry points are resolved by declaring type + semantic method name.
- Retained live structural checks in each transpiler (required call sites, local types, resource-charge anchors, branch labels and exception-region boundaries). Incompatible IL rolls back all GWP-owned patches with the concrete compatibility error.
- Route diagnostic no longer invokes the retired fingerprint verifier.
- Bilingualized Mod Settings, route diagnostic, rejection/error messages, audit levels and log headers; rewrote install, audit and runtime test documentation in English/Chinese.
- Added CI static contract test to ensure the old fingerprint gate does not return.
- CI and disposable-save runtime verification pending.

## Build 14 / 构建 14：删除程序集指纹门槛并完成用户界面双语化
- 删除 RimWorld／RimPacts DLL SHA-256 白名单及全部预记录目标方法 IL 哈希。
- 删除直接命令和特殊军事入口中的 Metadata Token／RID 检查；改为按所属类型与语义方法名动态解析入口。
- 保留每个 Transpiler 的实时结构检查（必要调用、局部变量类型、资源扣除锚点、分支标签及异常区域边界）。IL 不兼容时回滚 GWP 自己安装的全部补丁，并报告具体兼容性错误。
- 路线诊断不再调用已删除的指纹验证器。
- Mod 设置、路线诊断、拒绝／错误提示、审计等级和日志头改为中英双语；安装、审计和运行测试文档完成双语化。
- 增加 CI 静态契约测试，防止旧指纹门槛重新引入。
- CI 编译及独立存档运行验证待完成。


### Build 14 CI result / 构建 14 CI 结果
Final package metadata commit `b79d8f4`, [CI run #25 / CI 运行 25](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/48206723638): compatibility-contract test passed; core policy tests 55/55 passed; integration compiled with 0 warnings and 0 errors; opt-in Mod ZIP artifact `16238558474` (53,767 bytes). This is a successful reference compile and package build, not a live RimWorld runtime validation. / 兼容性契约测试通过；核心规则测试 55/55 通过；集成程序集编译 0 警告、0 错误；Mod 测试包已生成。以上仅代表参考环境编译和打包成功，不代表已完成真实 RimWorld 运行验证。
