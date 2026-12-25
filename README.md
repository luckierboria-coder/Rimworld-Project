# Rimworld-Project

**Agent 统一管理入口：** [统一项目管理规范](https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md) · [本仓库 AGENTS.md](AGENTS.md)。

个人 RimWorld 游戏项目。

**游戏运行时参考文件：** RimWorld 1.7.5025 的程序集清单与校验值保存在 [Private-Project](https://github.com/luckierboria-coder/Private-Project/tree/main/RimWorld-Reference-Assemblies)；原始 DLL 压缩包已备份至私有 ChatGPT Library，GitHub 二进制归档待支持上传通道后补入。

**Game runtime references:** the RimWorld 1.7.5025 assembly manifest and checksums are tracked in [Private-Project](https://github.com/luckierboria-coder/Private-Project/tree/main/RimWorld-Reference-Assemblies); the original DLL archive is backed up in the private ChatGPT Library, pending a supported binary-upload path to GitHub.

**游戏项目分类入口：[GAME-PROJECTS.md](GAME-PROJECTS.md)** — RimWorld 现有项目与 Starfield 跨仓库导航。保留现有目录和构建，未执行物理迁移。通用软件见 [General-Projects](https://github.com/luckierboria-coder/General-Projects)。

## Mod / 项目

- [Mrd Bedless Lovin — RimWorld 1.5 Backport](./Mrd-Bedless-Lovin-1.5-Backport/) — RimWorld 1.5 回移植，含英文/简中本地化、源码和本地构建脚本。
- [PUAH 1.5 Queue Hotfix V5.1](./PUAH-1.5-Queue-Hotfix/) — RimWorld 1.5 的 Pick Up And Haul 队列修复/预约保护，含归档源码、构建脚本和已编译 DLL。
- [Water Movement Realism Patch](https://github.com/luckierboria-coder/Rimworld-Project/tree/feature/water-movement-realism-1.7/WaterMovementRealismPatch/) — RimWorld 1.7.5025 + No More Waterwalking：深海不可通行、水中禁止近战；源码原型，尚未编译及游戏验证。
- [RimMT](./RimMT/) — RimWorld 1.5 兼容性优先的多线程/性能项目。main 包含 V0.4.6 开发状态源码快照；活动开发仍在 feature/rimmt-v0.4-path-job-burst / PR #2。
- [RimWorld 1.6.4871 / WTL 1.1.6 参考清单](./ReferenceSets/RimWorld-1.6.4871-WTL-1.1.6/) — 已核验文件指纹、程序集路径、上游源码、编译参考及许可/托管说明（二进制 ZIP 不在公开仓库）。
- [RimWorld 1.7.9789 / RimOPT 0.1.4 参考清单](./ReferenceSets/RimWorld-1.7.9789-RimOPT-0.1.4/) — 已核验 .NET 10 程序集 SHA-256 校验值及迁移清单；原版游戏 DLL 不托管于本公开仓库。

## 活动开发规则

- [Medieval Stealth Framework 开发路径](./开发路径.md) — 强制项目范围、架构、里程碑及 Agent 交接规则。任何潜行框架修改前先读取。

---

# Rimworld-Project

**Unified agent entry:** [Project management standard](https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md) · [Repository AGENTS.md](AGENTS.md).

Personal RimWorld game project.

**Game project index: [GAME-PROJECTS.md](GAME-PROJECTS.md)** — existing RimWorld projects and cross-repository Starfield navigation. Existing paths/builds remain; physical migration has not occurred. General software: [General-Projects](https://github.com/luckierboria-coder/General-Projects).

## Mods / Projects

- [Mrd Bedless Lovin — RimWorld 1.5 Backport](./Mrd-Bedless-Lovin-1.5-Backport/) — RimWorld 1.5 backport with English / Simplified Chinese localization, source code and local build script.
- [PUAH 1.5 Queue Hotfix V5.1](./PUAH-1.5-Queue-Hotfix/) — Pick Up And Haul queue repair / reservation guard for RimWorld 1.5, with archived source, build scripts and compiled DLL.
- [RimMT](./RimMT/) — RimWorld 1.5 compatibility-first multithreading/performance project. Main contains a source snapshot of the current V0.4.6 development state; active development remains on feature/rimmt-v0.4-path-job-burst / PR #2.
- [RimWorld 1.6.4871 / WTL 1.1.6 reference manifest](./ReferenceSets/RimWorld-1.6.4871-WTL-1.1.6/) — verified file fingerprints, assembly paths, upstream source, compile references and licensing/hosting instructions (binary ZIPs are not in the public repository).
- [RimWorld 1.7.9789 / RimOPT 0.1.4 reference manifest](./ReferenceSets/RimWorld-1.7.9789-RimOPT-0.1.4/) — verified .NET 10 assembly SHA-256 checksums and migration checklist; original game DLLs are not hosted in this public repository.

## Active development rules

- [Medieval Stealth Framework development path](./开发路径.md) — mandatory project scope, architecture, milestones and agent hand-off rules. Read this before making any stealth-framework changes.
