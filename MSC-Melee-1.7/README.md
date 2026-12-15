# MSC: Melee

## 中文

**项目状态：M0 规格已冻结；姿态状态、疲劳核心、玩家 Gizmo、CE 近战事件 Hook 与首批姿态 StatPart 已通过 GitHub Actions 编译。尚未进行游戏内验证。**

MSC 是统一近战/远程战斗体系。**MSC: Melee** 与 **MSC: Range** 是同一体系下的两个独立模块：

- **MSC: Melee**：近战姿态、近战疲劳、近战武器熟练度。
- **MSC: Range**：远程战斗模块，作为同体系的兄弟模块规划；本目录不包含其实现。
- 两个模块共享命名、版本、文档与 API 设计约定，但保持独立安装；当前不建立硬依赖或强制公共核心。
- 近战疲劳目前只属于 MSC: Melee。是否与远程模块共享疲劳，留待 MSC: Range 规格确定。

### 当前已实现

- 人形 Pawn 近战状态 Scribe 存档。
- 五种姿态的技能解锁检查、开关/直接切换与玩家 Ability Gizmo。
- 事件疲劳数据接口、时间恢复、超阈值禁止开启/切换、满值解除。
- CE 近战攻击尝试、实际命中、反刺与盾牌反刺的疲劳 Hook。
- 防御、进攻、游击、反击、大师的首批 StatPart 属性修正。
- Counter/Skirmish 反刺概率与反刺伤害接入 CE 对应流程。
- 所有数值通过 Mod Settings 注册；武器分类适配系数待 11 类熟练度分类器接入。

### M0 后续工作

- 11 类武器熟练度、生成 Pawn 专精、实战成长与 Skills UI。
- 完整武器 DefName 分类与 MO/CE 映射。
- 五种姿态的武器适配系数、游击重型武器/护甲惩罚。
- NPC 动态姿态 AI、训练器库存/任务奖励与使用。
- Master 击倒/击杀疲劳恢复事件归属。
- 存档、性能和真实游戏验收。

### 依赖与兼容

- 必需：RimWorld 1.7、Harmony、Combat Extended。
- 优先适配：Medieval Overhaul。
- 姿态与熟练度只适用于人形 Pawn；姿态战斗属性只影响近战。
- 不修改或注入其他 Mod 的武器 Def。
- 不包含独立耐力系统。

### 构建与验证

- 源码工程：`Source/MSC.Melee.csproj`
- GitHub Actions：`MSC: Melee RimWorld 1.7 build`
- 当前 CI 验证的是编译；没有可安装发行包，也没有游戏内验证。

## English

**Status: M0 requirements are frozen. Pawn stance state, fatigue core, player Gizmos, CE melee-event hooks, and the first stance StatParts compile successfully in GitHub Actions. No in-game validation has been performed.**

MSC is a unified melee/ranged combat system. **MSC: Melee** and **MSC: Range** are two independent sibling modules:

- **MSC: Melee**: melee stances, melee fatigue, and melee weapon mastery.
- **MSC: Range**: the ranged-combat sibling planned under the same system; its implementation is not contained in this directory.
- Both modules share naming, versioning, documentation, and API conventions, but remain independently installable. No hard dependency or mandatory shared core is introduced.
- Fatigue currently belongs only to MSC: Melee. Whether Range shares a fatigue resource is deferred to the MSC: Range specification.

### Implemented so far

- Scribe-persisted humanlike Pawn melee state.
- Five stance skill-unlock checks, toggle/direct-switch control, and player Ability Gizmos.
- Event-fatigue state API, time recovery, activation/switch threshold, and cancellation at the cap.
- CE hooks for melee attack attempts, actual hits, ripostes, and shield-bash ripostes.
- Initial StatPart modifiers for Guard, Offense, Skirmish, Counter, and Master.
- Counter/Skirmish riposte chance and riposte damage integration with the corresponding CE paths.
- Numeric values registered in Mod Settings; weapon-fit coefficients await the 11-category classifier.

### Remaining M0 work

- Eleven weapon-mastery categories, generated-Pawn specialization, combat XP, and Skills UI.
- Complete weapon DefName classification and MO/CE mappings.
- Weapon-fit coefficients and Skirmish heavy-weapon/armor penalties.
- Dynamic NPC stance AI, trainer stock/quest rewards, and trainer use.
- Master down/kill fatigue-recovery event attribution.
- Save, performance, and actual in-game acceptance.

### Dependencies and compatibility

- Required: RimWorld 1.7, Harmony, Combat Extended.
- Priority compatibility: Medieval Overhaul.
- Stances and mastery apply only to humanlike Pawns; stance combat stats affect melee only.
- No edits or injections into other mods' weapon Defs.
- No separate stamina system.

### Build and validation

- Source project: `Source/MSC.Melee.csproj`
- GitHub Actions: `MSC: Melee RimWorld 1.7 build`
- Current CI verifies compilation only; there is no installable release package or in-game validation yet.
