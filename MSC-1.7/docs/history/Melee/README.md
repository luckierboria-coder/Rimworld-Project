# MSC: Melee

## 中文

**状态：M0 规格已冻结；近战姿态、疲劳、CE 接入、11 类武器熟练度、MO 分类映射和熟练度 UI 已通过 GitHub Actions 编译。尚未进行游戏内验证。**

MSC 是统一近战/远程战斗体系，包含两个兄弟模块：
- **MSC: Melee**：近战姿态、近战疲劳、近战武器熟练度。
- **MSC: Range**：远程战斗。必须复用 MSC 疲劳框架，不另造独立的“战斗体力”系统。

### 统一疲劳框架

用户已明确要求 MSC: Range 直接使用 MSC: Melee 的疲劳系统。

当前工作模型（尚非最终冻结）：近战与远程分别记录疲劳值，但共用事件驱动、恢复、阈值和配置机制；远程攻击尝试与实际受到的远程命中使用相同疲劳事件规则。

尚未冻结：
- 单一共享疲劳池，还是近战/远程独立疲劳通道。
- 公共逻辑采用 MSC.Core，还是共享 API。
- 两个模块的安装依赖关系。

在这些决策冻结前，不得为 Range 复制一套独立疲劳实现，也不得假定两个模块必须独立安装。

### 当前已实现

- 人形 Pawn 状态 Scribe 存档；只有活跃姿态/疲劳 Pawn 进入每 Tick 列表。
- 五种姿态、技能解锁、玩家 Ability Gizmo、开关和直接切换。
- 事件疲劳、时间恢复、启动阈值、满值解除。
- CE 近战攻击尝试、实际命中、反刺和盾牌反刺 Hook。
- 五种姿态 StatPart；Counter/Skirmish 反刺概率和伤害修正；Master 击倒/击杀事件恢复归属。
- 11 类武器熟练度、1–10 级、命中/落空/招架经验、Scribe 存档。
- 生成 Pawn 主修类别与初始熟练度；优先使用生成时装备的近战武器类别。
- 原版与 Medieval Overhaul 1.7 武器 DefName 分类；未知近战武器归 Other，徒手独立归 Unarmed。
- 熟练度影响近战命中、攻击冷却和可招架武器的招架能力；不直接增加伤害或穿甲。
- Pawn Character 页面熟练度摘要、装备武器 Inspect 信息、Gizmo 熟练度提示。
- 武器适配系数、游击重型武器/护甲惩罚。

### M0 后续工作

- 所有非玩家阵营 NPC 动态姿态 AI。
- 五种一次性训练器、稀有商人库存与任务奖励。
- 特殊 Hediff/第三方反刺路径审计。
- 完整存档兼容、性能回归和真实游戏验收。
- MSC: Range 疲劳共享接口与模块实现。

### 依赖与验证

- 必需：RimWorld 1.7、Harmony、Combat Extended。
- 优先适配：Medieval Overhaul。
- 源码工程：Source/MSC.Melee.csproj
- 最新 CI：run #52 成功。
- CI 仅证明源码可编译；当前没有可安装发行包，也没有游戏内验证。

## English

**Status: M0 is frozen. Stances, fatigue, CE integration, 11-category weapon mastery, MO mappings, and mastery UI compile successfully in GitHub Actions. No in-game validation has been performed.**

MSC is one unified melee/ranged combat system with two sibling modules:
- **MSC: Melee**: melee stances, melee fatigue, and melee weapon mastery.
- **MSC: Range**: ranged combat. It must reuse the MSC fatigue framework instead of introducing a separate battle-stamina system.

The user explicitly requested that MSC: Range reuse the fatigue system from MSC: Melee.

Current working model, not finally frozen: melee and ranged fatigue are tracked separately while sharing event-driven rules, recovery, thresholds, and configuration.

Still unresolved:
- One shared fatigue pool versus separate melee/ranged channels.
- MSC.Core versus a shared API for common logic.
- The modules' installation/dependency relationship.

Do not create a second fatigue implementation for Range or assume the modules must be independently installable before these decisions are frozen.

### Implemented

- Scribe-persisted humanlike Pawn state; only Pawns with active stance/fatigue enter the per-tick list.
- Five stances, skill unlocks, player Ability Gizmos, toggling, and direct switching.
- Event fatigue, time recovery, activation threshold, and cancellation at the cap.
- CE hooks for melee attack attempts, connected hits, ripostes, and shield-bash ripostes.
- Five stance StatParts; Counter/Skirmish riposte chance and damage; Master down/kill event attribution.
- Eleven-category weapon mastery, levels 1–10, hit/miss/parry XP, and Scribe persistence.
- Generated-Pawn primary specialization, prioritizing the generated starting melee weapon.
- Vanilla and Medieval Overhaul 1.7 DefName mappings; unknown melee weapons fall back to Other, Unarmed is separate.
- Mastery affects melee hit chance, attack cooldown, and parry for mapped parry-capable weapons; it does not directly increase damage or armor penetration.
- Pawn Character mastery summary, equipped-weapon Inspect information, and Gizmo mastery tooltip.
- Weapon-fit coefficients and Skirmish heavy-weapon/armor penalties.

### Remaining M0 work

- Dynamic stance AI for all non-player factions.
- Five one-use trainers, rare-trader stock, and quest rewards.
- Special Hediff/third-party riposte-path audit.
- Full save compatibility, performance regression, and actual in-game acceptance.
- MSC: Range fatigue-sharing API and module implementation.

Required: RimWorld 1.7, Harmony, Combat Extended. Priority compatibility: Medieval Overhaul. Latest CI run #52 succeeded, but compilation is not in-game validation and no installable release package exists yet.
