# 游戏项目索引 / Game Projects Index

本索引仅作导航；目录存在不代表已完成、编译通过或实机验收。项目状态以各目录双语文档、CI 和验证记录为准。

This index is navigation only. A directory's presence does not imply completion, successful compilation, or in-game acceptance. Refer to each project's bilingual documentation, CI, and validation records for status.

## RimWorld 1.7 项目 / RimWorld 1.7 Projects

### 保留的核心项目 / Retained core projects
- [Bioferrite4Pounder](Bioferrite4Pounder/) — TA 四磅炮活铁烧夷弹。
- [MedievalVehicle-RealDraftAnimals](MedievalVehicle-RealDraftAnimals/) — MVRDA；按 PR #87 增量更新，包含 `ManualDraftOrderHooks.cs`。
- [RVTS](RVTS/) — RimWorld Visual Texture Studio；按 PR #93 增量更新美术工作流与审核规范。
- [DBH-Animal-Portable-Water](DBH-Animal-Portable-Water/)
- [WD-MO-ProductionExpansion](WD-MO-ProductionExpansion/)
- [MOOWC](MOOWC/)
- [CSM](CSM/)

### 新整理的独立项目 / Newly organized standalone projects
| 项目 / Project | 内容 / Scope | 来源 / Source |
|---|---|---|
| [RimWorld/TrueLevelsExtensions](RimWorld/TrueLevelsExtensions/) | True Levels 人力升降梯与独立区域扫描优化 / Human-powered lift and isolated region-scan optimization | PR #100 |
| [WaterMovementRealismPatch](WaterMovementRealismPatch/) | WMRP 0.1.1 / Water movement realism patch 0.1.1 | PR #99 |
| [Medieval-Food-Preservation](Medieval-Food-Preservation/) | MO 中世纪食物保存 / Medieval food preservation for MO | PR #98 |
| [World-Settlement-Cleaner](World-Settlement-Cleaner/) | RimWorld 1.7 世界定居点清理 / World settlement cleaner for 1.7 | PR #96 |
| [Medieval-Stealth-Framework](Medieval-Stealth-Framework/) | MFSF 潜行框架与望远镜 / Stealth framework and telescope | PR #95 |
| [WD2-PackAnimalDelivery](WD2-PackAnimalDelivery/) | WD2 驮畜递送 0.1.3；取代 PR #89/#91 / Pack-animal delivery 0.1.3, supersedes PRs #89/#91 | PR #92 |
| [SaveMaps-Placement-Preview](SaveMaps-Placement-Preview/) | Save Maps 蓝图落点预览 / Blueprint placement preview | PR #90 |
| [MSC-1.7](MSC-1.7/) | MSC 统一战斗 Mod / Unified combat mod | PR #88; supersedes PRs #84/#86 |
| [RimWorld/AASBSuite](RimWorld/AASBSuite/) | AASB 三个补丁与 TL 转换器，本地测试通过，待游戏验证 / Three AASB patches and TL converter, local checks passed, game testing pending | [feature/aasb-suite-1.7](RimWorld/AASBSuite/HANDOFF.md) |

### 基础设施 / Infrastructure
- [`.github`](.github/) — CI workflows.
- [`.agents`](.agents/) — Agent skills and shared instructions.
- [`ci`](ci/) — Shared build configuration and CI support.
- [AGENTS.md](AGENTS.md) — Repository rules.
- [README.md](README.md) — Repository overview.
- [开发路径.md](开发路径.md) — Development navigation.
- [GAME-PROJECTS.md](GAME-PROJECTS.md) — This index.

本次清理移除用户指定的 39 个历史/旧版本目录及产物目录；不删除 Git 历史、分支或标签。  
This cleanup removes the 39 user-designated legacy/versioned directories and artifact folders; Git history, branches, and tags are not deleted.

## 管理与验证 / Management and validation
所有独立项目须维护中英文完整且语义等价的 `PROGRESS.md`。状态必须区分规划、实现未验证、编译通过、自动测试通过及实机验证；不得把 CI 编译等同于游戏内验收。

Every standalone project must maintain a complete, semantically equivalent Chinese/English `PROGRESS.md`. Distinguish planning, implemented-but-unverified, compiled, automated tests passed, and in-game verified; CI compilation is not in-game acceptance.

## 仓库整理记录 / Repository maintenance record

### 2026-12-29 — PR #102 merged

- 已从根目录移除指定的 39 个历史/旧版本及产物目录；Git 历史、分支和标签保留。
- 根目录现有 22 个入口：7 个保留核心项目、8 个新增项目（TrueLevelsExtensions 位于 `RimWorld/TrueLevelsExtensions/`）、3 个基础目录及 4 个根文件。
- RVTS 按 PR #93 更新；MVRDA 按 PR #87 更新，并确认包含 `Source/ManualDraftOrderHooks.cs`。
- 合并 PR：[ #102 ](https://github.com/luckierboria-coder/Rimworld-Project/pull/102)；合并提交：`3ad6293fb919b901b90900cd0ba428b570f1e6d7`。
- 合并提交未报告独立 commit status；本次仓库整理未运行构建或游戏内测试。

### 2026-12-29 — PR #102 merged (English)

- Removed the 39 specified legacy/versioned and artifact directories from the repository root; Git history, branches and tags were retained.
- The root now has 22 entries: seven retained core projects, eight newly organized projects (TrueLevelsExtensions is under `RimWorld/TrueLevelsExtensions/`), three infrastructure directories and four root files.
- RVTS was updated from PR #93; MVRDA was updated from PR #87 and verified to contain `Source/ManualDraftOrderHooks.cs`.
- Merged PR: [#102](https://github.com/luckierboria-coder/Rimworld-Project/pull/102); merge commit: `3ad6293fb919b901b90900cd0ba428b570f1e6d7`.
- GitHub reported no separate commit statuses for the merge commit. No builds or in-game tests were run as part of this repository cleanup.
