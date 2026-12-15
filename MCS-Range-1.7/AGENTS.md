# MCS: Range — Agent Instructions

## 中文

### 接手前必读
1. 仓库根目录 AGENTS.md。
2. 统一项目管理规范：https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md
3. 本目录 README.md、ROADMAP.md、PROGRESS.md 和 docs/M0-TECHNICAL-SPEC.md。
4. 近战姊妹模块：Medieval-Combat-Stances-1.7/README.md 与 SPEC/M0-SPEC.md。

### 项目身份与权威位置
- 项目体系：MCS（Medieval Combat Stances）。
- 近战模块：Medieval Combat Stances（MCS）。
- 远程模块：MCS: Range（本项目）。
- 仓库：luckierboria-coder/Rimworld-Project
- 项目目录：MCS-Range-1.7/
- 当前开发分支：agent/gpt62/mcs-range-20261215-m0
- 目标游戏：RimWorld 1.7
- 核心依赖：Combat Extended、Harmony
- 优先适配：Medieval Overhaul

### 不可违反的边界
- 不直接修改 main；通过 Agent 分支和 PR 合并。
- CE 继续负责弹道、命中、弹药、装填、穿甲、伤害及原生瞄准/射击模式。
- 不修改 CE 的 ShotSpread 来伪造精度；不接管 CE Aim Mode / Fire Mode。
- 不硬编码 MO 或第三方武器 Def 名称。
- 不重复实现 CE Tactical Actions 的蹲伏、卧倒、匍匐和掩体动作。
- 姿态只作用于远程战斗；不改变近战 MCS 的属性或事件。
- 疲劳规则与 MCS Melee 一致，但事件域分离：本 Mod 只统计姿态开启期间的远程攻击尝试和实际受到的远程命中；近战事件由近战模块处理。
- 疲劳按事件增加；时间恢复在姿态开启和关闭时都持续生效。禁止改回按维持姿态时间增长疲劳。
- 超过启动阈值时禁止开启/切换新姿态；当前姿态可继续维持；达到最大疲劳立即解除。
- 无切换冷却；切换姿态不增加疲劳；疲劳不直接削弱基础射击能力。
- 所有疲劳数值与每种姿态的事件倍率均须进入 Mod Settings。
- 不新增独立耐力或战斗体力条。
- MCS 近战模块不是运行时依赖；本 Mod 保持独立加载。
- 未经迁移方案批准，不修改 packageId、AssemblyName、命名空间、Scribe 类型名或已有 Scribe 键。
- 管理文档必须中英双语；代码标识符、路径和 API 名称保持原样。

### 构建与验证
- 使用 .github/workflows/build-mcs-range-rw17.yml。
- 使用共享 ci/rw17/RimWorld17.props，不另建平行游戏程序集引用环境。
- 编译不等于游戏内验证；分别记录 XML 检查、编译、自动测试、实际运行和用户验收。
- CE API 探针记录在 docs/M0-TECHNICAL-SPEC.md；上游参考分支不替代用户本机 CE 版本验证。

## English

### Required reading
1. Repository-root AGENTS.md.
2. Canonical project-management standard: https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md
3. This directory's README.md, ROADMAP.md, PROGRESS.md and docs/M0-TECHNICAL-SPEC.md.
4. The melee sibling module's Medieval-Combat-Stances-1.7/README.md and SPEC/M0-SPEC.md.

### Project identity and authoritative location
- Family: MCS (Medieval Combat Stances).
- Melee module: Medieval Combat Stances (MCS).
- Ranged module: MCS: Range (this project).
- Repository: luckierboria-coder/Rimworld-Project
- Project path: MCS-Range-1.7/
- Current development branch: agent/gpt62/mcs-range-20261215-m0
- Target game: RimWorld 1.7
- Core dependencies: Combat Extended and Harmony
- Priority compatibility target: Medieval Overhaul

### Non-negotiable boundaries
- Never edit main directly; use an Agent branch and merge through a PR.
- CE remains responsible for projectile simulation, hit resolution, ammunition, reloading, penetration, damage, and native aim/fire modes.
- Do not manipulate CE ShotSpread to fake accuracy or take over CE Aim Mode / Fire Mode.
- Do not hardcode MO or third-party weapon Def names.
- Do not duplicate CE Tactical Actions features such as crouching, going prone, crawling or cover actions.
- Stances affect ranged combat only; do not alter melee MCS stats or events.
- Fatigue follows the MCS Melee model but has a separate event domain: this mod counts ranged attack attempts and actual received ranged hits only while a ranged stance is active; melee events belong to the melee module.
- Fatigue is event-based. Time recovery continues both while a stance is active and while inactive. Never revert to fatigue accumulation based on stance duration.
- Above the activation threshold, new stance activation/switching is blocked; the current stance may continue. Reaching maximum fatigue immediately cancels it.
- No stance-switch cooldown; switching adds no fatigue; fatigue does not directly weaken baseline shooting.
- All fatigue values and per-stance event multipliers must be adjustable in Mod Settings.
- Do not add a separate stamina or combat-energy bar.
- The MCS melee module is not a runtime dependency; this mod remains independently loadable.
- Do not change packageId, AssemblyName, namespace, Scribe type names or existing Scribe keys without an approved migration plan.
- Management documents must be bilingual. Keep code identifiers, paths and API names unchanged.

### Build and validation
- Use .github/workflows/build-mcs-range-rw17.yml.
- Reuse ci/rw17/RimWorld17.props; do not create a parallel game-assembly reference environment.
- Compilation is not in-game validation. Track XML checks, compilation, automated tests, runtime verification and user acceptance separately.
- The CE API probe is recorded in docs/M0-TECHNICAL-SPEC.md; upstream reference source does not replace validation against the user's installed CE build.
