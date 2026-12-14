# Rimworld-Project

**Agent 统一管理入口：** [统一项目管理规范](https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md) · [本仓库 AGENTS.md](AGENTS.md)。
Personal Rimworld Game Project

**游戏项目分类入口：[GAME-PROJECTS.md](GAME-PROJECTS.md)** — RimWorld 现有项目与 Starfield 跨仓库导航。保留现有目录和构建，未执行物理迁移。通用软件见 [General-Projects](https://github.com/luckierboria-coder/General-Projects)。

## Mods / Projects

- [Mrd Bedless Lovin — RimWorld 1.5 Backport](./Mrd-Bedless-Lovin-1.5-Backport/) — RimWorld 1.5 backport with English / Simplified Chinese localization, source code and local build script.
- [PUAH 1.5 Queue Hotfix V5.1](./PUAH-1.5-Queue-Hotfix/) — Pick Up And Haul queue repair / reservation guard for RimWorld 1.5, with archived source, build scripts and compiled DLL.
- [RimMT](./RimMT/) — RimWorld 1.5 compatibility-first multithreading/performance project. Main contains a source snapshot of the current V0.4.6 development state; active development remains on `feature/rimmt-v0.4-path-job-burst` / PR #2.
- [RimWorld 1.6.4871 / WTL 1.1.6 reference manifest](./ReferenceSets/RimWorld-1.6.4871-WTL-1.1.6/) — verified file fingerprints, assembly paths, upstream source, compile references and licensing/hosting instructions (binary ZIPs are not in the public repository).
- [RimWorld 1.7.9789 / RimOPT 0.1.4 reference manifest](./ReferenceSets/RimWorld-1.7.9789-RimOPT-0.1.4/) — verified .NET 10 assembly SHA-256 checksums and migration checklist; original game DLLs are **not** hosted in this public repository.

## Active development rules

- [Medieval Stealth Framework development path](./开发路径.md) — mandatory project scope, architecture, milestones and agent hand-off rules. Read this before making any stealth-framework changes.
