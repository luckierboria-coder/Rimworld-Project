# MSC 统一战斗体系架构 / MSC Unified Combat System Architecture

## 中文

### 1. 体系定义

MSC 是近战与远程战斗模块的统一产品体系。模块命名采用：

- **MSC: Melee** — 近战模块。
- **MSC: Range** — 远程模块。

本项目目录只实现 MSC: Melee。MSC: Range 是兄弟模块；在其权威源码位置、包 ID、目标功能和 API 尚未核验前，不在本目录创建伪实现，也不引用未确认的程序集或 Def。

### 2. 模块边界

| 领域 | MSC: Melee | MSC: Range |
|---|---|---|
| 近战姿态 | 负责 | 不修改 |
| 近战疲劳 | 当前 M0 负责 | 不修改 |
| 近战武器熟练度 | 负责 | 不修改 |
| 远程姿态/战术 | 不修改 | 负责 |
| 远程疲劳 | 不修改 | 由 Range 规格决定 |
| CE 近战 API | 负责适配 | 不直接接管 |
| 远程弹道/射击 API | 不接管 | 负责适配 |

### 3. 统一命名约定

- Mod 显示名称：`MSC: Melee` / `MSC: Range`。
- Package ID 前缀：`allen.msc.`；本模块为 `allen.msc.melee`。
- Assembly 命名：`MSC.Melee.dll` / `MSC.Range.dll`。
- Namespace：`MSC.Melee` / `MSC.Range`。
- Harmony ID：`allen.msc.melee` / `allen.msc.range`。
- 版本、文档结构、CI 命名、日志前缀和兼容策略保持一致。

### 4. 共享策略

- 两个模块独立安装；单独安装其中一个，不要求另一个存在。
- 当前不建立强制 MSC.Core。只有出现真实共享状态/算法，且两边规格明确批准后，才评估抽取可选共享程序集。
- 共享 API 必须明确版本、调用方向、缺失模块行为和存档兼容策略。
- 不通过互相 Patch 对方内部类型、修改对方 Def 或复制另一模块的私有实现来共享功能。
- 当前 Melee fatigue 是近战独立资源。不得仅因名称统一就自动与 Range 疲劳合并。
- 两模块不得重复计算同一攻击事件，也不得重复给同一 Pawn 施加相同属性修正。

### 5. 存档与兼容

- 当前模块使用独立 Scribe key 前缀 `mscMelee`，避免未来兄弟模块键冲突。
- 跨模块共享数据必须由明确的公共 API 管理；不得让两个 GameComponent 同时写同一字段。
- 两模块可以共享 UI 视觉规范，但各自设置页和功能状态保持独立。
- 模块间可选集成必须在未安装另一模块时安全降级。

## English

### 1. System definition

MSC is a unified product family for melee and ranged combat modules:

- **MSC: Melee** — the melee module.
- **MSC: Range** — the ranged module.

This project directory implements MSC: Melee only. MSC: Range is its sibling module. Until its authoritative source location, package ID, scope, and API are verified, do not create a placeholder implementation here or reference unverified assemblies or Defs.

### 2. Module boundaries

| Domain | MSC: Melee | MSC: Range |
|---|---|---|
| Melee stances | Owns | Must not modify |
| Melee fatigue | Owns in current M0 | Must not modify |
| Melee weapon mastery | Owns | Must not modify |
| Ranged stances/tactics | Must not modify | Owns |
| Ranged fatigue | Must not modify | Defined by Range specification |
| CE melee API | Owns integration | Does not take over |
| Ranged projectile/shooting API | Does not take over | Owns integration |

### 3. Unified naming conventions

- Mod display names: `MSC: Melee` / `MSC: Range`.
- Package ID prefix: `allen.msc.`; this module uses `allen.msc.melee`.
- Assembly names: `MSC.Melee.dll` / `MSC.Range.dll`.
- Namespaces: `MSC.Melee` / `MSC.Range`.
- Harmony IDs: `allen.msc.melee` / `allen.msc.range`.
- Versioning, documentation structure, CI naming, log prefixes, and compatibility policy should remain consistent.

### 4. Shared-system policy

- The two modules are independently installable; installing one must not require the other.
- No mandatory MSC.Core is introduced now. Consider an optional shared assembly only after a real shared state/algorithm exists and both specifications approve it.
- Shared APIs must define versions, call direction, behavior when the other module is absent, and save-compatibility rules.
- Do not share features by patching the other module's private types, modifying its Defs, or copying its private implementation.
- Current Melee fatigue is a melee-only resource. Do not merge it with Range fatigue merely because the product names share an umbrella.
- The modules must not double-count the same attack event or apply the same stat modifier twice to one Pawn.

### 5. Saves and compatibility

- This module uses the Scribe key prefix `mscMelee` to avoid collisions with future sibling modules.
- Cross-module shared data must be managed by an explicit shared API; two GameComponents must never write the same field.
- The modules may share UI visual conventions, but their settings pages and functional state remain independent.
- Optional cross-module integration must degrade safely when the sibling module is not installed.
