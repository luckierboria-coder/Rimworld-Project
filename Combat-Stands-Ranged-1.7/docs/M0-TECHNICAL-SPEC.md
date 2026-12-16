# 2026-12-16 approved amendment / 已批准修订
[MSC shared combat stamina](../../MSC-Core-1.7/README.md) supersedes the entire former fatigue section and conflicting state/acceptance clauses below. MSC: Range uses MSC.Core as a required dependency, no local fatigue value or time-based fatigue gain. Valid ranged attack attempts and actual ranged hits debit the same pool used by Melee. Ranged CE hook binding is still pending. Range event cost defaults (1 each) are developer-selected and configurable.
统一战斗耐力规格优先于以下历史条款；不再使用独立疲劳池及维持姿态时增长机制。

# M0 技术规格 / M0 Technical Specification

## 1. 项目边界 / Project boundaries

### 中文

- 目标：RimWorld 1.7；核心环境 CE + MO。
- CE 为必需依赖；MO 为优先适配但非硬依赖。
- Harmony 为必需依赖。
- CE Tactical Actions 可选共存；本 Mod 不实现其蹲伏、卧倒、匍匐或掩体动作。
- 不依赖 Combat Stands 原 Mod 的代码；只借鉴姿态成长、互斥和疲劳理念。
- M0 只实现框架，不改变实际射击结果。

## 2. 运行时职责 / Runtime ownership

| 系统 | 职责 |
| --- | --- |
| Combat Extended | 弹道、命中、弹药、装填、穿甲、伤害及原生瞄准/射击模式 |
| Combat Stands: Ranged | 姿态状态、技能解锁、互斥、MCS 同款疲劳规则 |
| Medieval Overhaul | 武器内容；不硬编码武器 DefName |
| CE Tactical Actions | 可选的战术移动/姿态动作 |

## 3. 疲劳系统：复用 MCS 规则 / Fatigue system: reuse MCS rules

### 中文

本 Mod 直接采用隔壁 MCS 已确定的疲劳规则，不另造“战斗体力”资源，也不依赖 MCS Mod 在运行时提供程序集。

- 每个 Pawn 独立拥有 0–100 疲劳值。
- 只要维持任意一种姿态，疲劳就随时间增长。
- 每种姿态有独立的疲劳增长倍率；默认倍率为 1.0，可在 Mod Settings 中逐项调整。
- 不维持任何姿态时，疲劳随时间恢复。
- 疲劳达到/超过阻断阈值时，禁止启动或切换到新的姿态。
- 不设置姿态切换冷却；低于阻断阈值且满足其他条件时可立即切换。
- 暂按 MCS 讨论中的方案 A：疲劳达到上限时自动解除当前姿态。该规则仍标记为暂定，后续可按用户决定调整。
- 疲劳只限制姿态系统，不直接削弱 Pawn 的基础射击能力、近战能力或 CE 的底层计算。
- 所有数值都可在 Mod Settings 调整：基础增长速率、恢复速率、阻断阈值、疲劳上限，以及每种姿态的增长倍率。
- 采用惰性时间结算，按游戏 Tick 差值换算游戏小时；不对全地图 Pawn 逐 Tick 扫描。

**当前暂定默认值（非 MCS 已确认原始数值）：**

| 参数 | 初始值 |
| --- | ---: |
| 疲劳增长 | 5 点 / 游戏小时 |
| 无姿态时恢复 | 10 点 / 游戏小时 |
| 新姿态阻断阈值 | 75 |
| 疲劳上限 | 100 |
| 每姿态增长倍率 | 1.0x |

由于当前可检索的 MCS 项目资料没有提供其数值默认值，这些只是本 Mod 的可调初始值，不宣称与 MCS 的原始数值完全一致。

### English

This mod adopts the established MCS fatigue rules. It does not create a separate stamina resource and does not require the MCS mod assembly at runtime.

- Each Pawn has an independent fatigue value from 0 to 100.
- Maintaining any stance increases fatigue over time.
- Each stance has its own fatigue accumulation multiplier, adjustable individually in Mod Settings; the initial default is 1.0x.
- Fatigue recovers over time whenever no stance is maintained.
- At or above the activation-block threshold, a Pawn cannot activate or switch to a new stance.
- There is no stance-switch cooldown. A Pawn may switch immediately whenever fatigue is below the threshold and other conditions are met.
- Provisional MCS option A: reaching the fatigue cap automatically cancels the active stance. This remains provisional and can be changed later at the user's direction.
- Fatigue only constrains the stance system. It does not directly weaken baseline shooting, melee ability or CE's underlying calculations.
- All numeric values are adjustable in Mod Settings: base accumulation rate, recovery rate, activation-block threshold, fatigue cap and each stance's accumulation multiplier.
- Time is accounted lazily from game-tick deltas converted to in-game hours; no per-tick scan of all map Pawns is performed.

**Current provisional defaults (not verified as MCS's original numeric defaults):**

| Setting | Initial value |
| --- | ---: |
| Fatigue gain | 5 points / in-game hour |
| Recovery while no stance is active | 10 points / in-game hour |
| New-stance activation block threshold | 75 |
| Fatigue cap | 100 |
| Per-stance accumulation multiplier | 1.0x |

The MCS numeric defaults were not present in the retrievable project material. These are adjustable initial values for this mod and are not claimed to be exact copies of MCS's original numbers.

## 4. 姿态状态模型 / Stance state model

### 中文

- RangedStanceDef：姿态定义，包含 Shooting 技能门槛和默认疲劳倍率。
- RangedStanceState：每个 Pawn 的当前姿态 DefName、疲劳值和最后更新时间。
- GameComponent_RangedStanceRegistry：统一保存 Pawn 状态，使用 Scribe 持久化。
- 一个 Pawn 同时只能维持一种姿态；新姿态替换旧姿态。
- Shooting 技能决定是否满足解锁门槛；不引入独立武器熟练度。
- 玩家主动选择姿态；NPC 自主选择留待后续阶段。

### English

- RangedStanceDef contains the Shooting-skill requirement and default fatigue multiplier.
- RangedStanceState stores each Pawn's active stance DefName, fatigue and last-update tick.
- GameComponent_RangedStanceRegistry stores Pawn states and persists them through Scribe.
- A Pawn can maintain only one stance at a time; selecting another stance replaces the previous one.
- Shooting skill controls unlocks; no separate weapon-proficiency system is introduced.
- Players select stances manually; autonomous NPC selection is deferred to a later phase.

## 5. CE API probe / CE 接口探针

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

**Limitation:** This is a probe of public upstream source, not validation against the user's local CE DLL or actual game runtime. Before implementation, confirm method signatures and load order against the user's installed CE build.

## 6. MO compatibility / MO 兼容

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

## 7. M0 验收 / M0 acceptance

### 中文

1. RimWorld 1.7 / .NET 10 项目可由仓库 CI 编译。
2. 姿态 Def 可被 DefDatabase 读取。
3. Pawn 状态能通过 Scribe 保存和恢复。
4. 一个 Pawn 同时只能有一个激活姿态。
5. 射击技能不足时不能激活对应姿态。
6. 疲劳在维持姿态时增长、无姿态时恢复。
7. 阈值阻止新姿态；无冷却；达到上限自动解除姿态（暂定）。
8. 所有疲劳数值及各姿态倍率均可在 Mod Settings 调整。
9. 无姿态激活时，不改变 CE 射击计算。
10. 通过编译不代表游戏内验收；需另行记录真实运行测试。

### English

1. The RimWorld 1.7 / .NET 10 project builds through repository CI.
2. Stance Defs are readable through DefDatabase.
3. Pawn state survives Scribe save/load.
4. A Pawn can have only one active stance.
5. A Pawn below the required Shooting level cannot activate the stance.
6. Fatigue rises while maintaining a stance and recovers while no stance is active.
7. The threshold blocks new stances; there is no cooldown; reaching the cap cancels the active stance (provisional).
8. All fatigue values and per-stance multipliers are adjustable in Mod Settings.
9. With no stance active, CE shooting calculations remain unchanged.
10. Compilation is not in-game acceptance; runtime testing must be recorded separately.
