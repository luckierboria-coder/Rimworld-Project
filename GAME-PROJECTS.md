# 游戏项目索引

本索引仅分类导航，不代表项目已经完成、编译或发布。现阶段保留原仓库、目录、分支和 CI。

## RimWorld

| 类别 | 入口（main 上可见目录） |
| --- | --- |
| TA 四磅炮活铁烧夷弹 / TA 4-Pounder Bioferrite Incendiary Shell | [main · Bioferrite4Pounder](Bioferrite4Pounder/) · [进度与验证 / Status and verification](Bioferrite4Pounder/PROGRESS.md) · RimWorld 1.7 / CE / MO |
| 性能与诊断 | [RimMT](RimMT/)、[RimMT S5.2](RimMT-S5.2-NoResult-Diagnostics/)、[RimMT S5.3](RimMT-S5.3-Composite-Optimizer/)、[CommonSense Performance](CommonSense-Performance-1.6/)、[Pawn Idle Diagnostics](Pawn-Idle-Diagnostics-1.5/)、[FPS RimThreaded](FPS-RimThreaded-1.5-Backport/) |
| 中世纪、世界与存档 | - [World Settlement Cleaner](World-Settlement-Cleaner/) — RimWorld 1.7 世界地图开发者工具：批量删除敌对或全部非玩家派系定居点；保留玩家据点及非 Settlement 世界对象。当前为未编译、未实测的 WIP。
| 中世纪, world and saves | - [World Settlement Cleaner](World-Settlement-Cleaner/) — RimWorld 1.7 world-map developer utility for deleting hostile or all non-player faction settlements while preserving player settlements and non-Settlement world objects. WIP; not yet compiled or runtime-tested.
| 中世纪、世界与存档 | [CSM](CSM/)、[MFSF 开发路径](开发路径.md)、[MedievalVehicle RealDraftAnimals](MedievalVehicle-RealDraftAnimals/)、[DBH Animal Portable Water](DBH-Animal-Portable-Water/)、[MOOWC](MOOWC/)、[WD MO Production Expansion](WD-MO-ProductionExpansion/)、[Faction Territories](Faction-Territories-1.5-Backport/) |
| 游戏机制、兼容与移植 | Animal-Apparel-Framework、AnimalGear、PUAH、GUCC、LTS 系列、MO/Coinage 系列、WTL、Smart Medicine、Combat Stands、Smarter Raider AI 等：保留各原目录。 |
| 美术与共享工具 | [RVTS](RVTS/)、[.agents](.agents/)、[ci](ci/)、[RimWorld 1.7.5025](https://github.com/luckierboria-coder/Private-Project/tree/main/RimWorld-Reference-Assemblies) |
| 产物 | [BuildArtifacts](BuildArtifacts/)、[dist-artifacts](dist-artifacts/)；不把历史产物当成现行源码或有效测试证据。 |

已观察到的开发分支（不保证为最新批准版本）：`feature/medieval-stealth-framework-1.7`、`feature/csm-m1-save-analyzer`、`feature/rimmt-v0.4-path-job-burst`、`medieval-real-draft-animals-v01`、`hd-spike-optimizer`、`feature/wd2-fow-visuals`。继续开发前核对分支、交接文档、实际源码、最新提交和构建。不要仅按 main 判断项目缺失。

## Starfield

- [Starfield Transmog Framework](https://github.com/luckierboria-coder/General-Projects/tree/main/Starfield-Transmog-Framework)：归入游戏类，暂保留在原通用仓库，现有工作流继续使用。尚未迁移，不创建重复实现。
- [Fleet Carrier Command](https://github.com/luckierboria-coder/General-Projects/tree/feature/starfield-fleet-carrier-command-m0/FleetCarrierCommand)：位于 General-Projects 的 `feature/starfield-fleet-carrier-command-m0` 分支，已核对 P0 源码探针、M0 设计及文档；无专用 CI、未编译或游戏验证。不得只检索 main 后重复创建。
- 其他游戏工程须通过实际仓库/分支检索确认位置，再登记；不要因聊天中存在计划就假定仓库中已实现。

## 后续物理整合

建议把本仓库扩展为 Game-Projects（待实际重命名或新仓库建立），再按游戏归类。现阶段不移动 RimWorld 目录，避免破坏大量分支、历史链接和构建路径。Starfield 跨仓库迁移需保留历史、许可证、CI、引用及测试，并核验迁移目标后再处理原路径。未经授权的第三方代码、反编译结果、原版程序集及资产不得进入公共仓库；历史 archive 分支及产物须另行做内容和许可证审计，不因名称推断是否可公开。

---

# Game project index

This index is navigation/classification only; it does not establish completion, compilation or release. Current repository, paths, branches and CI remain unchanged.

## RimWorld

| Category | Entry points (directories visible on main) |
| --- | --- |
| Performance and diagnostics | [RimMT](RimMT/), [RimMT S5.2](RimMT-S5.2-NoResult-Diagnostics/), [RimMT S5.3](RimMT-S5.3-Composite-Optimizer/), [CommonSense Performance](CommonSense-Performance-1.6/), [Pawn Idle Diagnostics](Pawn-Idle-Diagnostics-1.5/), [FPS RimThreaded](FPS-RimThreaded-1.5-Backport/) |
| Medieval, world and saves | [CSM](CSM/), [MFSF development path](开发路径.md), [MedievalVehicle RealDraftAnimals](MedievalVehicle-RealDraftAnimals/), [DBH Animal Portable Water](DBH-Animal-Portable-Water/), [MOOWC](MOOWC/), [WD MO Production Expansion](WD-MO-ProductionExpansion/), [Faction Territories](Faction-Territories-1.5-Backport/), [World Settlement Cleaner](World-Settlement-Cleaner/) (WIP: not compiled/runtime-tested) |
| Gameplay, compatibility and ports | Animal-Apparel-Framework, AnimalGear, PUAH, GUCC, LTS series, MO/Coinage series, WTL, Smart Medicine, Combat Stands, Smarter Raider AI, etc.; retain original directories |
| Art and shared tools | [RVTS](RVTS/), [.agents](.agents/), [ci](ci/), [RimWorld 1.7.5025](https://github.com/luckierboria-coder/Private-Project/tree/main/RimWorld-Reference-Assemblies) |
| Artifacts | [BuildArtifacts](BuildArtifacts/), [dist-artifacts](dist-artifacts/); historical artifacts are not current source or valid test evidence |

Observed development branches (not guaranteed to be latest approved versions): feature/medieval-stealth-framework-1.7, feature/csm-m1-save-analyzer, feature/rimmt-v0.4-path-job-burst, medieval-real-draft-animals-v01, hd-spike-optimizer, feature/wd2-fow-visuals. Verify branch, handoff documents, actual source, latest commit and build before continuing. Do not infer absence from main alone.

## Starfield

- [Starfield Transmog Framework](https://github.com/luckierboria-coder/General-Projects/tree/main/Starfield-Transmog-Framework): game category, retained in original general repository with existing workflow. Not migrated; do not duplicate implementation.
- [Fleet Carrier Command](https://github.com/luckierboria-coder/General-Projects/tree/feature/starfield-fleet-carrier-command-m0/FleetCarrierCommand): General-Projects branch feature/starfield-fleet-carrier-command-m0; P0 source probes, M0 design and docs verified; no dedicated CI, compilation or game validation. Do not recreate after searching main only.
- Verify other game projects in actual repositories/branches before registering them; chat plans do not establish repository implementation.

## Future physical consolidation

Propose expanding this repository into Game-Projects (rename or creation pending), then classify by game. Do not move RimWorld directories now because many branches, historical links and build paths depend on them. Starfield migration must preserve history, licenses, CI, references and tests; validate target before retiring old paths. Unauthorized third-party code, decompilation results, original assemblies and assets must not enter public repositories. Audit contents/licenses of archive branches and artifacts separately; names do not establish publication rights.
