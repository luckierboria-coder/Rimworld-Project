# MSC: Range — Agent Instructions

## 中文

### 接手前必读
1. 仓库根目录 AGENTS.md。
2. 统一项目管理规范：https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md
3. 本目录 README.md、ROADMAP.md、PROGRESS.md 和 docs/M0-TECHNICAL-SPEC.md。
4. 近战姊妹模块：MSC-Melee-1.7/README.md、SPEC/M0-SPEC.md 与 docs/MSC-SYSTEM-ARCHITECTURE.md。

### 项目身份与权威位置
- 体系：MSC 统一近战/远程战斗体系。
- 近战模块：MSC: Melee（MSC-Melee-1.7/）。
- 远程模块：MSC: Range（本项目）。
- 仓库：luckierboria-coder/Rimworld-Project
- 项目目录：MSC-Range-1.7/
- 当前开发分支：agent/gpt62/msc-range-20261215-m0
- 目标游戏：RimWorld 1.7
- 核心依赖：Combat Extended、Harmony
- 优先适配：Medieval Overhaul
- Package ID：allen.msc.range
- Assembly：MSC.Range.dll
- Namespace：MSC.Range
- Harmony ID：allen.msc.range

### 不可违反的边界
- 不直接修改 main；通过 Agent 分支和 PR 合并。
- 两个模块独立安装，不要求对方存在；当前不建立强制 MSC Core。
- 近战模块管理近战姿态、近战疲劳与近战熟练度；本模块只管理远程姿态和远程事件疲劳。
- 疲劳规则遵循 MSC: Melee：姿态开启期间每次发起攻击（命中或落空）增加疲劳；实际受到命中增加受击疲劳；时间恢复持续生效，包括姿态激活期间。
- 本模块疲劳与近战疲劳分开计量，不因共享体系名称而自动合并。
- 超过启动阈值时禁止开启/切换新姿态；当前姿态可继续维持；达到最大疲劳立即解除。
- 无切换冷却；切换姿态不增加疲劳；疲劳不直接削弱基础射击能力。
- 所有疲劳数值与每种姿态的事件倍率均须进入 Mod Settings。
- 不新增独立耐力或战斗体力条。
- CE 继续负责弹道、命中、弹药、装填、穿甲、伤害及原生瞄准/射击模式。
- 不修改 CE ShotSpread；不接管 CE Aim Mode / Fire Mode。
- 不硬编码 MO 或第三方武器 Def 名称。
- 不重复实现 CE Tactical Actions 的蹲伏、卧倒、匍匐和掩体动作。
- 不修改 MSC: Melee 的内部类型、Def、存档字段或设置。
- 管理文档必须中英双语；代码标识符、路径和 API 名称保持原样。

### 构建与验证
- 使用 .github/workflows/build-msc-range-rw17.yml。
- 使用共享 ci/rw17/RimWorld17.props。
- 编译不等于游戏内验证；分别记录 XML 检查、编译、自动测试、实际运行和用户验收。
- CE API 探针记录在 docs/M0-TECHNICAL-SPEC.md；上游参考分支不替代用户本机 CE 版本验证。

## English

### Required reading
1. Repository-root AGENTS.md.
2. Canonical project-management standard: https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md
3. This directory's README.md, ROADMAP.md, PROGRESS.md and docs/M0-TECHNICAL-SPEC.md.
4. The melee sibling's MSC-Melee-1.7/README.md, SPEC/M0-SPEC.md and docs/MSC-SYSTEM-ARCHITECTURE.md.

### Project identity and authoritative location
- System: MSC unified melee/ranged combat system.
- Melee module: MSC: Melee (MSC-Melee-1.7/).
- Ranged module: MSC: Range (this project).
- Repository: luckierboria-coder/Rimworld-Project
- Project path: MSC-Range-1.7/
- Current development branch: agent/gpt62/msc-range-20261215-m0
- Target game: RimWorld 1.7
- Core dependencies: Combat Extended and Harmony
- Priority compatibility target: Medieval Overhaul
- Package ID: allen.msc.range
- Assembly: MSC.Range.dll
- Namespace: MSC.Range
- Harmony ID: allen.msc.range

### Non-negotiable boundaries
- Never edit main directly; use an Agent branch and merge through a PR.
- The modules are independently installable and must not require one another; no mandatory MSC Core is introduced now.
- The melee module owns melee stances, melee fatigue and melee mastery; this module owns ranged stances and ranged-event fatigue only.
- Fatigue follows MSC: Melee: while a stance is active, each initiated attack (hit or miss) adds fatigue; an actual received hit adds received-hit fatigue; time-based recovery continues, including while a stance is active.
- This module's fatigue is measured separately from melee fatigue; do not merge the values merely because the modules share a system name.
- Above the activation threshold, new stance activation/switching is blocked; the current stance may continue. Reaching maximum fatigue immediately cancels it.
- No stance-switch cooldown; switching adds no fatigue; fatigue does not directly weaken baseline shooting.
- All fatigue values and per-stance event multipliers must be adjustable in Mod Settings.
- Do not add a separate stamina or combat-energy bar.
- CE remains responsible for projectile simulation, hit resolution, ammunition, reloading, penetration, damage, and native aim/fire modes.
- Do not manipulate CE ShotSpread or take over CE Aim Mode / Fire Mode.
- Do not hardcode MO or third-party weapon Def names.
- Do not duplicate CE Tactical Actions features such as crouching, going prone, crawling or cover actions.
- Do not modify MSC: Melee internal types, Defs, save fields or settings.
- Management documents must be bilingual. Keep code identifiers, paths and API names unchanged.

### Build and validation
- Use .github/workflows/build-msc-range-rw17.yml.
- Reuse ci/rw17/RimWorld17.props.
- Compilation is not in-game validation. Track XML checks, compilation, automated tests, runtime verification and user acceptance separately.
- The CE API probe is recorded in docs/M0-TECHNICAL-SPEC.md; upstream reference source does not replace validation against the user's installed CE build.
