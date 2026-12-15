# Combat Stands: Ranged — Agent Instructions

## 中文

### 接手前必读

1. 仓库根目录 AGENTS.md。
2. 统一项目管理规范：https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md
3. 本目录 README.md、ROADMAP.md、PROGRESS.md 和 docs/M0-TECHNICAL-SPEC.md。

### 权威位置

- 仓库：luckierboria-coder/Rimworld-Project
- 项目目录：Combat-Stands-Ranged-1.7/
- 当前开发分支：agent/gpt62/combat-stands-ranged-20261215-m0
- 目标游戏：RimWorld 1.7
- 核心依赖：Combat Extended、Harmony
- 优先适配：Medieval Overhaul

### 不可违反的边界

- 不直接修改 main；每个 Agent 使用自己的分支，通过 PR 合并。
- 不复制或反编译 CE、MO、Combat Stands 或其他第三方 Mod 的受限代码。
- CE 的弹道、穿甲、命中、弹药、装填和伤害计算必须继续由 CE 负责。
- 不修改 CE 的 ShotSpread 来伪造射击精度；该值代表武器固有散布。
- 不把 CE 的 Aim Mode / Fire Mode 与本 Mod 的姿态系统合并。
- 不硬编码 MO 或第三方武器 Def 名称。
- 不为姿态系统重复实现 CE Tactical Actions 的蹲伏、卧倒、匍匐和掩体动作。
- 管理文档必须中英双语；代码标识符、路径和 API 名称保持原样。

### 构建与验证

- 使用仓库共享工作流 .github/workflows/build-combat-stands-ranged-1.7.yml。
- 使用共享 ci/rw17/RimWorld17.props，不要另建平行游戏程序集引用环境。
- 编译通过不等于游戏内验证。报告时必须区分编译、自动测试、实际运行和用户验收。
- CE API 参考探针记录在 M0 技术规格中；参考分支不是用户本机 CE 版本的替代验证。

## English

### Required reading before handoff

1. Repository-root AGENTS.md.
2. Canonical project management standard: https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md
3. This directory's README.md, ROADMAP.md, PROGRESS.md and docs/M0-TECHNICAL-SPEC.md.

### Authoritative location

- Repository: luckierboria-coder/Rimworld-Project
- Project path: Combat-Stands-Ranged-1.7/
- Current development branch: agent/gpt62/combat-stands-ranged-20261215-m0
- Target game: RimWorld 1.7
- Core dependencies: Combat Extended, Harmony
- Priority compatibility target: Medieval Overhaul

### Non-negotiable boundaries

- Never edit main directly. Each Agent uses its own branch and merges through a PR.
- Do not copy or decompile restricted code from CE, MO, Combat Stands or other third-party mods.
- CE must remain responsible for projectile simulation, armor penetration, hit resolution, ammunition, reloading and damage.
- Do not manipulate CE's ShotSpread to fake accuracy; it represents inherent weapon spread.
- Do not merge CE Aim Mode / Fire Mode with this mod's stance system.
- Do not hardcode MO or third-party weapon Def names.
- Do not duplicate CE Tactical Actions features such as crouching, going prone, crawling or cover actions.
- Management documents must be bilingual. Keep code identifiers, paths and API names unchanged.

### Build and validation

- Use the repository workflow .github/workflows/build-combat-stands-ranged-1.7.yml.
- Reuse ci/rw17/RimWorld17.props; do not create a parallel game-assembly reference environment.
- Compilation is not in-game validation. Reports must distinguish compilation, automated tests, runtime verification and user acceptance.
- The CE API probe is recorded in the M0 technical specification. Its reference branch does not replace validation against the user's installed CE build.
