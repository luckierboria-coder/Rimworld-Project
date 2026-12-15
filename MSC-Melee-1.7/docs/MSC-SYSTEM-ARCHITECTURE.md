# MSC 统一战斗体系架构 / MSC Unified Combat System Architecture

## 中文

### 1. 体系定义

MSC 是近战与远程战斗模块的统一产品体系：
- **MSC: Melee** — 近战模块。
- **MSC: Range** — 远程模块。

本目录只实现 MSC: Melee。MSC: Range 是兄弟模块；在其权威源码位置、包 ID 和 API 核验前，不在本目录创建伪实现，也不引用未确认的程序集或 Def。

### 2. 模块边界

| 领域 | MSC: Melee | MSC: Range |
|---|---|---|
| 近战姿态 | 负责 | 不修改 |
| 近战武器熟练度 | 负责 | 不修改 |
| 近战攻击/受击事件 | 负责 | 不接管 |
| 远程姿态/战术 | 不修改 | 负责 |
| 远程攻击/受击事件 | 不接管 | 负责 |
| 疲劳框架 | 当前近战实现 | 必须复用 MSC 疲劳框架 |
| CE 近战 API | 负责适配 | 不直接接管 |
| 远程弹道/射击 API | 不接管 | 负责适配 |

### 3. 统一命名约定

- Mod 显示名称：MSC: Melee / MSC: Range。
- Package ID 前缀：allen.msc.；本模块为 allen.msc.melee。
- Assembly 命名：MSC.Melee.dll / MSC.Range.dll。
- Namespace：MSC.Melee / MSC.Range。
- Harmony ID：allen.msc.melee / allen.msc.range。
- 版本、文档结构、CI 命名、日志前缀和兼容策略保持一致。

### 4. 统一疲劳系统

用户明确要求 MSC: Range 直接使用 MSC: Melee 的疲劳系统，不另造独立“战斗体力”系统。

当前工作模型（尚未最终冻结）：
- 近战与远程分别记录疲劳值。
- 两个疲劳通道共用事件驱动、恢复、阈值和配置机制。
- 远程通道的先前工作规则：每次远程攻击尝试增加疲劳；实际受到远程命中增加疲劳；单纯维持不增加；持续恢复；目标恢复速率 0.5/s、启动阈值 75、最大值 100。具体数值由设置控制。
- 近战通道由本模块实现；Range 必须复用同一疲劳框架。

尚未冻结：
- 单一共享疲劳池，还是两个独立疲劳通道。
- 公共逻辑采用独立 MSC.Core，还是共享 API。
- 两个模块的安装依赖关系。

在这些决策冻结前，不得为 Range 复制一套独立疲劳实现，也不得假定两个模块必须独立安装。

### 5. 共享策略

- 两模块共享疲劳机制、配置约定和 API 设计；不重复计算同一攻击事件，也不重复施加相同属性修正。
- 是否抽取 MSC.Core，须以真实共享状态/算法和最终冻结的模块依赖为依据。
- 共享 API 必须明确版本、调用方向、缺失模块行为和存档兼容策略。
- 不通过互相 Patch 对方私有类型、修改对方 Def 或复制另一模块的私有实现来共享功能。
- 两模块可共享 UI 视觉规范；各自模块的姿态、熟练度和功能状态仍由各自模块管理。

### 6. 存档与兼容

- 当前 Melee 模块使用 Scribe key 前缀 mscMelee。
- 跨模块共享数据必须由明确的公共 API 管理；不得让两个 GameComponent 同时写同一字段。
- 共享疲劳数据结构必须明确版本迁移和旧存档加入行为。
- 模块间可选集成必须在缺少对应模块时安全降级。

## English

### 1. System definition

MSC is a unified product family for melee and ranged combat:
- **MSC: Melee** — the melee module.
- **MSC: Range** — the ranged module.

This directory implements MSC: Melee only. MSC: Range is its sibling module. Until its authoritative source location, package ID, and API are verified, do not create a placeholder implementation here or reference unverified assemblies or Defs.

### 2. Module boundaries

| Domain | MSC: Melee | MSC: Range |
|---|---|---|
| Melee stances | Owns | Must not modify |
| Melee weapon mastery | Owns | Must not modify |
| Melee attack/received-hit events | Owns | Does not take over |
| Ranged stances/tactics | Must not modify | Owns |
| Ranged attack/received-hit events | Does not take over | Owns |
| Fatigue framework | Current melee implementation | Must reuse the MSC fatigue framework |
| CE melee API | Owns integration | Does not take over |
| Ranged projectile/shooting API | Does not take over | Owns integration |

### 3. Unified naming conventions

- Mod display names: MSC: Melee / MSC: Range.
- Package ID prefix: allen.msc.; this module uses allen.msc.melee.
- Assembly names: MSC.Melee.dll / MSC.Range.dll.
- Namespaces: MSC.Melee / MSC.Range.
- Harmony IDs: allen.msc.melee / allen.msc.range.
- Versioning, documentation structure, CI naming, log prefixes, and compatibility policy should remain consistent.

### 4. Unified fatigue system

The user explicitly requires MSC: Range to reuse the fatigue system from MSC: Melee, not introduce a separate battle-stamina system.

Current working model, not finally frozen:
- Melee and ranged fatigue are tracked separately.
- Both channels share event-driven rules, recovery, thresholds, and configuration.
- The prior ranged-channel working rules add fatigue on each initiated ranged attack and each actual received ranged hit; merely maintaining a stance does not add fatigue; fatigue recovers continuously; target recovery is 0.5/s, activation threshold 75, and maximum 100. Numeric values remain configurable.
- Melee is implemented in this module; Range must reuse the same fatigue framework.

Still unresolved:
- One shared fatigue pool versus two separate channels.
- MSC.Core versus a shared API for common logic.
- The modules' installation/dependency relationship.

Do not create a second fatigue implementation for Range or assume the modules must be independently installable before these decisions are frozen.

### 5. Shared-system policy

- Both modules share fatigue mechanics, configuration conventions, and API design. They must not double-count an attack event or apply the same stat modifier twice.
- Extract MSC.Core only if real shared state/algorithms and the final module dependency model justify it.
- Shared APIs must define versions, call direction, behavior when a module is absent, and save-compatibility rules.
- Do not share features by patching the other module's private types, modifying its Defs, or copying its private implementation.
- The modules may share UI conventions; each module owns its own stances, mastery, and functional state.

### 6. Saves and compatibility

- The current Melee module uses the Scribe key prefix mscMelee.
- Cross-module shared data must be managed by an explicit public API; two GameComponents must never write the same field.
- Shared fatigue data requires an explicit version-migration and old-save policy.
- Optional cross-module integration must degrade safely when the corresponding module is absent.
