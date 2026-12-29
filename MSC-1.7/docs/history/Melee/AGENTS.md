# MSC: Melee 项目 Agent 指南

## 中文

开始工作前，先阅读仓库根目录 AGENTS.md、统一项目管理规范，以及本目录 README.md、SPEC/M0-SPEC.md、ROADMAP.md、PROGRESS.md 和 docs/MSC-SYSTEM-ARCHITECTURE.md。

### MSC 统一体系

- 本 Mod 正式名称为 **MSC: Melee**，是 MSC 统一战斗体系中的近战模块。
- **MSC: Range** 是同一体系的远程兄弟模块；两个模块使用一致的命名、版本、文档、兼容与扩展约定。
- 当前只实现 MSC: Melee。不得虚构或依赖尚未核验的 MSC: Range 代码、包 ID 或 API。
- 两个模块保持独立安装；除非用户批准且出现真实共享需求，不建立硬依赖或强制 MSC Core。
- 近战模块不得修改远程战斗属性；远程模块不得修改近战模块的状态、Def 或设置。
- 共享接口优先通过明确、版本化的 API 实现；禁止通过相互 Harmony 耦合或改写对方 Def 实现集成。
- 当前疲劳系统严格属于近战 M0；是否与 Range 共用疲劳资源，必须由 Range 规格另行确定。

### 冻结边界

- M0 用户批准规格以 SPEC/M0-SPEC.md 为唯一准据；代码与规格不一致时记录差异，不得擅自改变规格。
- 只适用于人形 Pawn；姿态效果只影响近战。
- Combat Extended 是必需依赖；Medieval Overhaul 是优先兼容目标。
- 不实现独立耐力系统。
- 所有数值参数必须可通过游戏内 Mod Settings 调整。
- 武器分类只写入 MSC: Melee 自己的 XML/Defs；严禁 Patch、覆盖或注入原版、CE、MO 或其他 Mod 的武器 Def。
- 武器熟练度与姿态解锁/姿态使用完全解耦。
- 玩家殖民者手动控制姿态；非玩家 Pawn 使用可关闭的动态 AI。
- AI 与疲劳逻辑必须以低性能开销为硬性验收要求。

### 技术边界

- 优先调用 CE 现有 StatDef、近战 Verb 与 ParryTracker 机制。
- 只有源码审计证明无法通过 CE 现有机制实现时，才增加最小范围 Harmony Patch。
- 不重复实现 CE 的伤害、护甲、招架、闪避、暴击或反击系统。
- 不对 Pawn 执行每 Tick 全地图扫描；只遍历 MSC 自己已登记的活动状态。
- 存档数据必须使用 RimWorld Scribe 正确保存，并测试旧存档加入。
- 不把原版游戏 DLL、CE 二进制、未授权第三方源码或第三方 PNG 贴图提交到公开仓库。
- Combat Stands 图标仅在确认授权后才能进入公开发行包；开发阶段使用原版临时图标。
- 涉及二进制反编译时，必须遵守根 AGENTS.md 的 REA 统一入口规定。

### 验证标准

区分 XML/静态检查、编译通过、自动化测试、真实游戏运行和用户验收。编译成功不能表述为游戏内验证通过。每个里程碑更新 PROGRESS.md，并在自己的 Agent 分支提交，通过 PR 合入。

## English

Before working, read the repository-root AGENTS.md, the canonical project-management standard, and this directory's README.md, SPEC/M0-SPEC.md, ROADMAP.md, PROGRESS.md, and docs/MSC-SYSTEM-ARCHITECTURE.md.

### Unified MSC system

- The official mod name is **MSC: Melee**, the melee module in the unified MSC combat system.
- **MSC: Range** is the ranged sibling module. Both modules follow consistent naming, versioning, documentation, compatibility, and extension conventions.
- Only MSC: Melee is implemented here. Do not invent or depend on unverified MSC: Range code, package IDs, or APIs.
- The modules remain independently installable. Do not create a hard dependency or mandatory MSC Core unless the user approves it and a real shared requirement exists.
- The melee module must not modify ranged-combat stats; the ranged module must not modify melee-module state, Defs, or settings.
- Shared interfaces should use explicit, versioned APIs. Do not integrate through mutual Harmony coupling or by rewriting the other module's Defs.
- Fatigue in the current melee M0 scope belongs strictly to melee. Whether Range shares a fatigue resource must be decided by its own specification.

### Frozen boundaries

- The user-approved M0 scope in SPEC/M0-SPEC.md is authoritative. Record implementation conflicts; do not silently change the specification.
- Humanlike Pawns only; stance effects are melee-only.
- Combat Extended is required; Medieval Overhaul is the priority compatibility target.
- Do not implement a separate stamina system.
- Every numeric parameter must be adjustable through in-game Mod Settings.
- Weapon classification belongs only in MSC: Melee-owned XML/Defs. Never patch, overwrite, or inject into vanilla, CE, MO, or other mods' weapon Defs.
- Weapon mastery is fully independent from stance unlocks and stance use.
- Player colonists control stances manually; non-player Pawns use dynamic stance AI that can be disabled.
- Low performance overhead is a hard acceptance requirement for AI and fatigue logic.

### Technical boundaries

- Prefer existing CE StatDefs, melee verbs, and ParryTracker mechanisms.
- Add narrowly scoped Harmony patches only when source audit proves CE's existing mechanisms cannot provide the required behavior.
- Do not reimplement CE damage, armor, parry, dodge, critical-hit, or riposte systems.
- Never scan every Pawn on every tick; iterate only MSC-registered active states.
- Persist save data correctly through RimWorld Scribe and test adding the mod to existing saves.
- Do not commit original game DLLs, CE binaries, unauthorized third-party source, or third-party PNG assets to the public repository.
- Combat Stands icons may enter a public release only after permission is confirmed; use vanilla placeholder icons during development.
- Any binary decompilation must follow the REA entry mandated by the repository-root AGENTS.md.

### Validation

Distinguish XML/static checks, successful compilation, automated tests, actual in-game runtime, and user acceptance. Compilation is not runtime validation. Update PROGRESS.md at each milestone, commit on the Agent's own branch, and merge through a PR.
