# M0 技术规格 / M0 Technical Specification

## 1. 项目边界 / Project boundaries

### 中文

- 目标：RimWorld 1.7；核心环境 CE + MO。
- CE 为必需依赖；MO 为优先适配但非硬依赖。
- Harmony 为必需依赖。
- CE Tactical Actions 可选共存；本 Mod 不实现其蹲伏、卧倒、匍匐或掩体动作。
- 不依赖 Combat Stands 原 Mod 的代码；只借鉴姿态成长、互斥和疲劳理念。
- M0 只实现框架，不改变实际射击结果。

### English

- Target: RimWorld 1.7; primary environment CE + MO.
- CE is required; MO is a priority compatibility target but not a hard dependency.
- Harmony is required.
- CE Tactical Actions is an optional coexistence target. This mod does not implement its crouching, prone, crawling or cover actions.
- No code dependency on the original Combat Stands mod; only its stance progression, exclusivity and fatigue concepts are adopted.
- M0 implements the framework only and does not change actual shooting outcomes.

## 2. Runtime ownership / 运行时职责

| System | Responsibility |
| --- | --- |
| Combat Extended | Projectile simulation, hit resolution, ammunition, reload, penetration, damage, native aim/fire modes |
| Combat Stands: Ranged | Stance selection/state, skill unlock, mutual exclusion, fatigue |
| Medieval Overhaul | Weapon content; no hardcoded weapon names |
| CE Tactical Actions | Optional tactical movement/posture actions |

## 3. M0 state model / M0 状态模型

### 中文

- RangedStanceDef：数据驱动的姿态定义，包含射击技能门槛、疲劳增长速率和恢复速率。
- RangedStanceState：每个 Pawn 的当前姿态 DefName、疲劳值、恢复速率和最后更新时间。
- GameComponent_RangedStanceRegistry：统一保存 Pawn 状态，使用 Scribe 持久化。
- 一个 Pawn 只有一个 ActiveStanceDefName，切换姿态即替换旧姿态，天然保证互斥。
- 射击技能决定是否满足解锁门槛；M0 不引入独立武器熟练度。
- 疲劳范围为 0–100。姿态激活时按 Def 配置增长；退出后按保存的恢复速率下降。
- 使用惰性时间结算：Pawn 状态被读取或修改时，根据 TicksGame - LastUpdatedTick 结算疲劳，不对全地图 Pawn 做逐 Tick 扫描。
- M0 暂无姿态 Def、玩家 Gizmo、射击属性修正或 NPC 决策；这些在后续阶段实现。

### English

- RangedStanceDef: data-driven stance definition containing the Shooting-skill threshold, fatigue accumulation rate and recovery rate.
- RangedStanceState: per-Pawn active stance DefName, fatigue, recovery rate and last-update tick.
- GameComponent_RangedStanceRegistry: central Pawn-state registry persisted through Scribe.
- A Pawn stores only one ActiveStanceDefName; selecting another stance replaces the previous one and guarantees exclusivity.
- Shooting skill gates unlocks; independent weapon proficiency is not introduced in M0.
- Fatigue ranges from 0–100. It accumulates at the active Def's configured rate and recovers at the stored recovery rate after the stance is cleared.
- Time is accounted lazily: fatigue is calculated from TicksGame - LastUpdatedTick when a Pawn state is read or changed. No per-tick scan of every Pawn on the map is required.
- M0 has no stance Defs, player Gizmos, shooting-stat modifiers or NPC decisions yet; those are later-phase work.

## 4. CE API probe / CE 接口探针

### 中文

探针来源：Combat Extended 官方公开仓库，分支 1.7-Test，commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096。

已核对的源码位置：

- Source/CombatExtended/CombatExtended/Verbs/Verb_LaunchProjectileCE.cs：Pawn 侧 AimingAccuracy、SightsEfficiency、SwayAmplitude。
- Source/CombatExtended/CombatExtended/Verbs/Verb_ShootCE.cs：瞄准射击时通过 AimingAccuracy 参与武器晃动计算。
- Source/CombatExtended/CombatExtended/Comps/CompFireModes.cs：CE 自己管理 CurrentAimMode 与 CurrentFireMode。
- Defs/Stats/Stats_Weapons_Ranged.xml：ShotSpread 是武器固有散布；SwayFactor 是武器侧参数。

M1 优先验证 Pawn 侧 AimingAccuracy 的 StatPart 接入方式，用于姿态对瞄准稳定性的修正。不得修改弹道、穿甲、伤害或 ShotSpread；不得擅自接管 CE Aim Mode / Fire Mode。

**限制：** 上述是公开上游源码探针，不是对用户本机 CE DLL 或实际游戏运行的验证。实施前仍需对照用户实际 CE 版本确认方法签名和加载顺序。

### English

Probe source: the official public Combat Extended repository, branch 1.7-Test, commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096.

Source locations reviewed:

- Source/CombatExtended/CombatExtended/Verbs/Verb_LaunchProjectileCE.cs: Pawn-side AimingAccuracy, SightsEfficiency and SwayAmplitude.
- Source/CombatExtended/CombatExtended/Verbs/Verb_ShootCE.cs: aimed-shot weapon sway uses AimingAccuracy.
- Source/CombatExtended/CombatExtended/Comps/CompFireModes.cs: CE owns CurrentAimMode and CurrentFireMode.
- Defs/Stats/Stats_Weapons_Ranged.xml: ShotSpread represents inherent weapon spread; SwayFactor is a weapon-side parameter.

M1 should first validate a StatPart integration on Pawn-side AimingAccuracy to modify stance-based aiming stability. Do not alter projectile simulation, penetration, damage or ShotSpread; do not take over CE Aim Mode / Fire Mode.

**Limitation:** This is a probe of public upstream source, not validation against the user's local CE DLL or actual game runtime. Before implementation, confirm method signatures and load order against the user's installed CE version.

## 5. MO compatibility / MO 兼容

### 中文

- MO 不作为必需依赖。
- 不按 MO 武器 DefName 写死逻辑。
- 优先通过通用远程武器判定与可选 ModExtension 配置适配弓、弩、投掷武器和早期火器。
- 没有配置的第三方远程武器应安全回退，不影响 CE 原有行为。
- MO 专属配置必须放在可选补丁中，并以实际加载的 MO Def 为依据。

### English

- MO is not a required dependency.
- Do not hardcode MO weapon DefNames.
- Prefer generic ranged-weapon detection and optional ModExtension profiles for bows, crossbows, thrown weapons and early firearms.
- Unconfigured third-party ranged weapons must safely fall back without changing CE behavior.
- MO-specific configuration must live in optional patches and be based on actual loaded MO Defs.

## 6. M0 acceptance / M0 验收

### 中文

1. RimWorld 1.7 / .NET 10 项目可由仓库 CI 编译。
2. 姿态 Def 可被 DefDatabase 读取。
3. Pawn 状态能通过 Scribe 保存和恢复。
4. 一个 Pawn 同时只能有一个激活姿态。
5. 射击技能不足时不能激活对应姿态。
6. 疲劳可惰性增长和恢复，且不需要逐 Tick 扫描全地图 Pawn。
7. 没有姿态激活时，不改变 CE 射击计算。
8. 通过编译不代表游戏内验收；需另行记录真实运行测试。

### English

1. The RimWorld 1.7 / .NET 10 project builds through repository CI.
2. Stance Defs are readable through DefDatabase.
3. Pawn state survives Scribe save/load.
4. A Pawn can have only one active stance.
5. A Pawn below the required Shooting level cannot activate the stance.
6. Fatigue accumulation and recovery are lazy and require no per-tick map-wide Pawn scan.
7. With no stance active, CE shooting calculations remain unchanged.
8. Compilation is not in-game acceptance; runtime testing must be recorded separately.
