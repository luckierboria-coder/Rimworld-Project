# Rimworld-Project

**Agent 统一管理入口：** [统一项目管理规范](https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md) · [本仓库 AGENTS.md](AGENTS.md)。

个人 RimWorld 游戏项目。

**游戏项目分类入口：[GAME-PROJECTS.md](GAME-PROJECTS.md)** — RimWorld 现有项目与 Starfield 跨仓库导航。保留现有目录和构建，未执行物理迁移。通用软件见 [General-Projects](https://github.com/luckierboria-coder/General-Projects)。

## Mod / 项目

- [MSC: Melee](./MSC-Melee-1.7/) — MSC 统一战斗体系中的近战模块；RimWorld 1.7 + CE，M0 核心状态、疲劳与首批姿态属性已通过 CI 编译。
- [Mrd Bedless Lovin — RimWorld 1.5 Backport](./Mrd-Bedless-Lovin-1.5-Backport/) — RimWorld 1.5 回移植，含英文/简中本地化、源码和本地构建脚本。
- [PUAH 1.5 Queue Hotfix V5.1](./PUAH-1.5-Queue-Hotfix/) — RimWorld 1.5 的 Pick Up And Haul 队列修复/预约保护，含归档源码、构建脚本和已编译 DLL。
- [RimMT](./RimMT/) — RimWorld 1.5 兼容性优先的多线程/性能项目。
- [RimWorld 1.7.9789 / RimOPT 0.1.4 参考清单](./ReferenceSets/RimWorld-1.7.9789-RimOPT-0.1.4/) — 已核验 .NET 10 程序集 SHA-256 校验值及迁移清单；原版游戏 DLL 不托管于本公开仓库。

## Mods / Projects

- [MSC: Melee](./MSC-Melee-1.7/) — the melee module in the unified MSC combat system; RimWorld 1.7 + CE, M0 state/fatigue core and initial stance stat modifiers compile in CI.
- [Mrd Bedless Lovin — RimWorld 1.5 Backport](./Mrd-Bedless-Lovin-1.5-Backport/) — RimWorld 1.5 backport with English / Simplified Chinese localization, source code and local build script.
- [PUAH 1.5 Queue Hotfix V5.1](./PUAH-1.5-Queue-Hotfix/) — Pick Up And Haul queue repair / reservation guard for RimWorld 1.5.
- [RimMT](./RimMT/) — RimWorld 1.5 compatibility-first multithreading/performance project.
- [RimWorld 1.7.9789 / RimOPT 0.1.4 reference manifest](./ReferenceSets/RimWorld-1.7.9789-RimOPT-0.1.4/) — verified .NET 10 assembly SHA-256 checksums and migration checklist; original game DLLs are not hosted here.

## 活动开发规则

- [Medieval Stealth Framework 开发路径](./开发路径.md) — 强制项目范围、架构、里程碑及 Agent 交接规则。任何潜行框架修改前先读取。
