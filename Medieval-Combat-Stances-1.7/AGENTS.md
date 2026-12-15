# MCS 项目 Agent 指南

## 中文

开始任何工作前，先阅读仓库根目录 AGENTS.md、统一项目管理规范，以及本目录的 README.md、SPEC/M0-SPEC.md、ROADMAP.md 和 PROGRESS.md。

### 冻结边界

- M0 的用户批准规格以 SPEC/M0-SPEC.md 为唯一准据。代码实现与规格不一致时，记录差异，不得擅自改变规格。
- 只适用于人形 Pawn；姿态效果只影响近战。
- CE 是必需依赖；MO 是优先兼容目标。
- 不实现独立耐力系统。
- 所有数值参数必须可通过游戏内 Mod Settings 调整。
- 武器分类只写入 MCS 自己的 XML/Defs；严禁 Patch、覆盖或注入原版、CE、MO 或其他 Mod 的武器 Def。
- 武器熟练度与姿态解锁/姿态使用完全解耦。
- 玩家殖民者手动控制姿态；非玩家 Pawn 使用可关闭的动态 AI。
- AI 与疲劳逻辑必须以低性能开销为硬性验收要求。

### 技术边界

- 优先调用 CE 现有 StatDef、近战 Verb 与 ParryTracker 机制。
- 只有源码审计证明无法通过 CE 现有机制实现时，才增加最小范围 Harmony Patch。
- 不重复实现 CE 的伤害、护甲、招架、闪避、暴击或反击系统。
- 不对 Pawn 执行每 Tick 的姿态 AI 全量扫描；使用事件、缓存和低频评估。
- 存档数据必须使用 RimWorld Scribe 正确保存，并测试旧存档加入。
- 不把原版游戏 DLL、CE 二进制、未授权第三方源码或第三方 PNG 贴图提交到公开仓库。
- Combat Stands 图标仅在确认授权后才能进入公开发行包；开发阶段使用占位图标。
- 涉及二进制反编译时，必须遵守根 AGENTS.md 的 REA 统一入口规定；不要直接绕过 REA 使用独立反编译器。

### 验证标准

区分 XML/静态检查、编译通过、自动化测试、真实游戏运行和用户验收。编译成功不能表述为游戏内验证通过。每个里程碑更新 PROGRESS.md，并在自己的 Agent 分支提交，通过 PR 合入。

## English

Read the repository-root AGENTS.md, the canonical project-management standard, and this directory's README.md, SPEC/M0-SPEC.md, ROADMAP.md, and PROGRESS.md before working.

### Frozen boundaries

- The user-approved requirements in SPEC/M0-SPEC.md are authoritative for M0. Record implementation conflicts; do not silently change the specification.
- Humanlike pawns only; stance effects are melee-only.
- CE is required; MO is the priority compatibility target.
- Do not implement a separate stamina system.
- Every numeric parameter must be adjustable through in-game Mod Settings.
- Weapon classification belongs only in MCS-owned XML/Defs. Never patch, overwrite, or inject into vanilla, CE, MO, or other mods' weapon Defs.
- Weapon mastery is fully independent from stance unlocks and stance use.
- Player colonists control stances manually; non-player pawns use dynamic AI that can be disabled.
- Low performance overhead is a hard acceptance requirement for AI and fatigue logic.

### Technical boundaries

- Prefer existing CE StatDefs, melee verbs, and ParryTracker mechanisms.
- Add narrowly scoped Harmony patches only when source audit proves CE's existing mechanisms cannot provide the required behavior.
- Do not reimplement CE damage, armor, parry, dodge, critical-hit, or riposte systems.
- Never run full-map, every-tick stance AI scans. Use events, caches, and low-frequency evaluation.
- Persist save data correctly through RimWorld Scribe and test adding the mod to existing saves.
- Do not commit original game DLLs, CE binaries, unauthorized third-party source, or third-party PNG assets to the public repository.
- Combat Stands icons may enter a public release only after permission is confirmed; use placeholders during development.
- Any binary decompilation must follow the REA entry mandated by the repository-root AGENTS.md. Do not bypass REA with a standalone decompiler.

### Validation

Distinguish XML/static checks, successful compilation, automated tests, actual in-game runtime, and user acceptance. Compilation is not runtime validation. Update PROGRESS.md at each milestone, commit on the Agent's own branch, and merge through a PR.
