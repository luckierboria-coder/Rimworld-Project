# M0 技术规格 / M0 Technical Specification

## 1. 项目边界 / Project boundaries

### 中文
- 目标：RimWorld 1.7；核心环境 CE + MO。
- CE 与 Harmony 为必需依赖；MO 为优先适配但非硬依赖。
- CE Tactical Actions 可选共存；本 Mod 不实现其蹲伏、卧倒、匍匐或掩体动作。
- 本项目是 MSC 统一近战/远程战斗体系的远程模块；近战模块为 MSC: Melee。
- 两个模块独立加载，不互为硬依赖，不强制 MSC Core。
- 疲劳规则一致，但近战与远程事件域分离，Pawn 疲劳值分别保存。
- M0 建立姿态、存档和疲劳框架；CE 真实事件 Hook 与实际射击效果在后续阶段接入。

## 2. 运行时职责 / Runtime ownership

| 系统 | 职责 |
| --- | --- |
| Combat Extended | 弹道、命中、弹药、装填、穿甲、伤害及原生瞄准/射击模式 |
| MSC: Melee | 近战姿态、近战攻击/受击疲劳、近战武器熟练度 |
| MSC: Range | 远程姿态、Shooting 技能门槛、远程攻击/受击疲劳 |
| Medieval Overhaul | 武器内容；不硬编码武器 DefName |
| CE Tactical Actions | 可选的战术移动/姿态动作 |

## 3. 疲劳系统：复用 MSC 事件模型 / Fatigue system: reuse MSC event model

### 中文
本 Mod 对照 MSC-Melee-1.7/SPEC/M0-SPEC.md、MSC-Melee-1.7/Source/MeleeSettingsCatalog.cs 与 MSC-Melee-1.7/docs/MSC-SYSTEM-ARCHITECTURE.md 实现相同的疲劳规则，但只处理远程事件。不会新增战斗体力资源，也不依赖 MSC: Melee 程序集。

- 每个 Pawn 在本模块中拥有独立的远程疲劳值；不与近战疲劳共用数值。
- 只有在远程姿态激活期间，发起一次远程攻击才增加疲劳；命中与落空均计入。
- 只有在远程姿态激活期间，Pawn 实际受到一次远程命中才增加受击疲劳。
- 远程攻击和远程受击使用独立基础增量；每种姿态对两类事件应用同一个可配置倍率。
- 近战攻击、近战受击、成功闪避/招架等不计入本模块的远程疲劳。
- 疲劳每 Tick 持续恢复，姿态激活期间也恢复；不维持姿态时同样恢复。
- 疲劳超过启动阈值时，禁止开启新姿态或切换到另一姿态；当前姿态可以继续维持。
- 疲劳达到最大值时立即解除当前姿态。
- 不设置姿态切换冷却；切换姿态本身不增加疲劳。
- 疲劳只限制姿态系统，不直接削弱 Pawn 的基础射击能力或修改 CE 底层计算。
- 所有疲劳事件增量、恢复速率、阈值、最大值及每姿态倍率均可在 Mod Settings 调整。
- 只遍历 MSC: Range 自己登记的 Pawn 状态，不扫描全地图 Pawn。

**与 MSC: Melee 对齐的默认值：**

| 参数 | 初始值 | 范围 |
| --- | ---: | ---: |
| 最大疲劳 | 100 | 1–1000 |
| 启动阈值 | 75 | 0–最大疲劳 |
| 每次发起远程攻击 | 1 | 0–100 |
| 每次实际受到远程命中 | 1 | 0–100 |
| 每秒恢复 | 0.5 | 0–100 |
| 每姿态事件倍率 | 1.0x | 0–10x |

Range 的默认每姿态倍率均为 1.0x；Melee 中游击/反击的倍率配置不自动套用到远程姿态。

### English
This module follows the fatigue rules in MSC-Melee-1.7/SPEC/M0-SPEC.md, MSC-Melee-1.7/Source/MeleeSettingsCatalog.cs and MSC-Melee-1.7/docs/MSC-SYSTEM-ARCHITECTURE.md, but handles ranged events only. It adds no combat-stamina resource and does not depend on the MSC: Melee assembly.

- Each Pawn has a separate ranged-fatigue value in this module; it is not shared with melee fatigue.
- Only while a ranged stance is active, each initiated ranged attack adds fatigue; both hits and misses count.
- Only while a ranged stance is active, each actual received ranged hit adds received-hit fatigue.
- Ranged-attack and received-ranged-hit events have separate base increments; each stance applies one configurable multiplier to both event types.
- Melee attacks, melee hits, successful dodge/parry and other melee events do not count toward this module's ranged fatigue.
- Fatigue recovers every tick while a stance is active and while no stance is active.
- Above the activation threshold, a Pawn cannot start a new stance or switch to another; the current stance may continue.
- Reaching maximum fatigue immediately cancels the active stance.
- No stance-switch cooldown; switching itself adds no fatigue.
- Fatigue only gates the stance system. It does not directly weaken baseline shooting or alter CE's underlying calculations.
- All event increments, recovery rate, threshold, maximum and per-stance multipliers are adjustable in Mod Settings.
- Only MSC: Range-registered Pawn states are iterated; there is no full-map Pawn scan.

**Defaults aligned with MSC: Melee:**

| Setting | Initial value | Range |
| --- | ---: | ---: |
| Maximum fatigue | 100 | 1–1000 |
| Activation threshold | 75 | 0–maximum |
| Per initiated ranged attack | 1 | 0–100 |
| Per actual received ranged hit | 1 | 0–100 |
| Recovery per second | 0.5 | 0–100 |
| Per-stance event multiplier | 1.0x | 0–10x |

Range per-stance multipliers default to 1.0x. Melee's Skirmish/Counter multipliers are not automatically applied to ranged stances.

## 4. 姿态状态模型 / Stance state model

### 中文
- RangeStanceDef：姿态定义，包含 Shooting 技能门槛和默认疲劳事件倍率。
- RangeStanceState：每个 Pawn 的当前姿态 DefName、远程疲劳值。
- RangeGameComponent：统一保存 Pawn 状态，使用 Scribe 持久化；只遍历本模块已登记的状态。
- Scribe key 前缀为 mscRange，避免与 MSC: Melee 的 mscMelee 状态冲突。
- 一个 Pawn 同时只能维持一种远程姿态；新姿态替换旧姿态。
- AddRangedAttackFatigue：远程姿态开启期间每发起一次远程攻击调用一次，命中/落空都调用。
- AddReceivedRangedHitFatigue：远程姿态开启期间每实际受到一次远程命中调用一次。
- 上述事件入口已建立；CE Hook 尚未接入。
- Shooting 技能决定是否满足解锁门槛；不引入独立远程武器熟练度。
- 玩家主动选择姿态；NPC 自主选择留待后续阶段。

### English
- RangeStanceDef contains the Shooting-skill requirement and default fatigue-event multiplier.
- RangeStanceState stores each Pawn's active stance DefName and ranged-fatigue value.
- RangeGameComponent stores and persists Pawn state through Scribe; it iterates only states registered by this module.
- The Scribe key prefix is mscRange to avoid collisions with MSC: Melee's mscMelee state.
- A Pawn can maintain only one ranged stance at a time; selecting another replaces the previous stance.
- AddRangedAttackFatigue is called once for each initiated ranged attack while a stance is active, whether it hits or misses.
- AddReceivedRangedHitFatigue is called once for each actual received ranged hit while a stance is active.
- These event entry points exist; CE hooks are not connected yet.
- Shooting skill controls unlocks; no independent ranged-weapon mastery is introduced.
- Players select stances manually; autonomous NPC selection is deferred.

## 5. CE API probe / CE 接口探针

### 中文
探针来源：Combat Extended 官方公开仓库，分支 1.7-Test，commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096。

已核对的源码位置：
- Source/CombatExtended/CombatExtended/Verbs/Verb_LaunchProjectileCE.cs：Pawn 侧 AimingAccuracy、SightsEfficiency、SwayAmplitude。
- Source/CombatExtended/CombatExtended/Verbs/Verb_ShootCE.cs：瞄准射击时通过 AimingAccuracy 参与武器晃动计算。
- Source/CombatExtended/CombatExtended/Comps/CompFireModes.cs：CE 自己管理 CurrentAimMode 与 CurrentFireMode。
- Defs/Stats/Stats_Weapons_Ranged.xml：ShotSpread 是武器固有散布；SwayFactor 是武器侧参数。

M1 优先验证 Pawn 侧 AimingAccuracy 的 StatPart 接入方式，用于姿态对瞄准稳定性的修正。不得修改弹道、穿甲、伤害或 ShotSpread；不得接管 CE Aim Mode / Fire Mode。

**限制：** 上述是公开上游源码探针，不是对用户本机 CE DLL 或实际游戏运行的验证。实施前仍需对照用户实际 CE 版本确认方法签名和加载顺序。

### English
Probe source: the official public Combat Extended repository, branch 1.7-Test, commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096.

Reviewed source locations:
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
- Unconfigured third-party weapons must safely fall back without changing CE behavior.
- MO-specific configuration must live in optional patches and be based on actual loaded MO Defs.

## 7. M0 验收 / M0 acceptance

### 中文
1. RimWorld 1.7 / .NET 10 项目可由仓库 CI 编译。
2. 姿态 Def 可被 DefDatabase 读取。
3. Pawn 状态能通过 Scribe 保存和恢复。
4. 一个 Pawn 同时只能有一个激活远程姿态。
5. 射击技能不足时不能激活对应姿态。
6. 姿态开启期间远程攻击尝试（命中/落空）增加疲劳；实际远程受击增加疲劳。
7. 疲劳每 Tick 持续恢复，姿态开启期间也恢复。
8. 超过阈值阻止新姿态/切换；当前姿态保持；达到最大值立即解除。
9. 无冷却；切换不增加疲劳；基础射击属性不受疲劳直接削弱。
10. 所有疲劳数值和每姿态倍率均可在 Mod Settings 调整。
11. CE Hook 尚未接入时，不得声称实际远程事件疲劳已经通过游戏验证。
12. 通过编译不代表游戏内验收；需另行记录真实运行测试。

### English
1. The RimWorld 1.7 / .NET 10 project builds through repository CI.
2. Stance Defs are readable through DefDatabase.
3. Pawn state survives Scribe save/load.
4. A Pawn can have only one active ranged stance.
5. A Pawn below the required Shooting skill cannot activate the stance.
6. While a stance is active, ranged attack attempts (hit or miss) add fatigue and actual received ranged hits add fatigue.
7. Fatigue recovers every tick, including while the stance is active.
8. Above the threshold, new stance activation/switching is blocked; the current stance remains; reaching maximum immediately cancels it.
9. No cooldown; switching adds no fatigue; baseline shooting stats are not directly weakened.
10. All fatigue values and per-stance multipliers are adjustable in Mod Settings.
11. Until CE hooks are connected, do not claim that ranged-event fatigue has been validated in-game.
12. Compilation is not in-game acceptance; runtime testing must be recorded separately.
