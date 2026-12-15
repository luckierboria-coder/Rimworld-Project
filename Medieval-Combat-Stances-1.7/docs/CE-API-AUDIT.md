# CE 1.7 API 审计 / CE 1.7 API Audit

状态：初步源码审计；不是已安装游戏环境的运行验证。

## 中文

### 审计来源
- 仓库：CombatExtended-Continued/CombatExtended
- 分支：1.7-Test
- Commit：bcdd75dc9522d526ff3bd9ffef14906c3d19f096
- 主要文件：Source/CombatExtended/CombatExtended/Verbs/Verb_MeleeAttackCE.cs、Source/CombatExtended/CombatExtended/DefOfs/CE_StatDefOf.cs、Source/CombatExtended/CombatExtended/StatWorkers/StatWorker_MeleeStats.cs。

### 已确认
- Verb_MeleeAttackCE.TryCastShot 是 CE 近战攻击的主要流程，包含命中判定、闪避判定、招架判定、反击/反刺判定、暴击和伤害应用。
- CE_StatDefOf 提供 MeleeCritChance、MeleeDodgeChance、MeleeParryChance、MeleeCounterParryBonus 等 StatDef。
- CE 的反击/反刺流程由招架成功后的暴击判定触发，并由 DoParry 执行。
- CanDoParry 会检查 Pawn 状态与 CE ParryTracker；MCS 不应另造一套招架计数器。
- CE 的近战武器属性还包括 MeleePenetrationFactor、MeleeCounterParryBonus、MeleeDamage 等。

### 尚未确认
- CE 1.7 当前目标版本的准确命中率 StatDef 与调用链。
- 攻击速度/冷却应修改的 Pawn 或 Weapon StatDef，以及对 CE AdjustedCooldownTicks 的实际影响。
- 大师姿态击倒/击杀事件的可靠归属方式，必须避免把环境伤害或他人造成的事件算到当前 Pawn。
- CE 1.7 的实际发行版本、用户安装版本与该分支 commit 的差异。
- 熟练度对命中、冷却、招架的最佳接入点；需避免对 CE StatPart 重复叠加。
- 真实 CE 运行时、MO 武器 DefName 和存档行为。

### 初步实现原则
- 优先以 CE StatDef 和 Verb_MeleeAttackCE 的可验证扩展点实现。
- 攻击疲劳应在有效的近战攻击尝试时计一次；不要将 FullBodyBusy 等未真正发起攻击的调用计入。
- 受击疲劳只在实际近战命中后计入；成功闪避/招架不计入。
- 远程 Verb 不接入 MCS 疲劳与姿态属性。
- 任何 Harmony Patch 都必须有目标版本签名检查、失败安全和日志限流。

## English

Status: preliminary source audit only; not runtime validation against an installed game.

### Audit sources
- Repository: CombatExtended-Continued/CombatExtended
- Branch: 1.7-Test
- Commit: bcdd75dc9522d526ff3bd9ffef14906c3d19f096
- Main files: Source/CombatExtended/CombatExtended/Verbs/Verb_MeleeAttackCE.cs, Source/CombatExtended/CombatExtended/DefOfs/CE_StatDefOf.cs, and Source/CombatExtended/CombatExtended/StatWorkers/StatWorker_MeleeStats.cs.

### Confirmed
- Verb_MeleeAttackCE.TryCastShot is CE's primary melee-attack flow and contains hit, dodge, parry, riposte, critical-hit, and damage-application logic.
- CE_StatDefOf exposes StatDefs such as MeleeCritChance, MeleeDodgeChance, MeleeParryChance, and MeleeCounterParryBonus.
- CE riposte is triggered by a critical roll after a successful parry and executed by DoParry.
- CanDoParry checks Pawn state and CE's ParryTracker; MCS must not create a second parry counter.
- CE melee-weapon stats also include MeleePenetrationFactor, MeleeCounterParryBonus, and MeleeDamage.

### Not yet verified
- The exact hit-chance StatDef and call path in the target CE 1.7 build.
- The Pawn/weapon StatDef for attack speed/cooldown and its actual effect on CE AdjustedCooldownTicks.
- A reliable attribution path for Master down/kill events that excludes environmental damage and actions by other Pawns.
- Differences between the CE 1.7 release, the user's installed version, and the audited branch commit.
- Best integration points for mastery hit/cooldown/parry effects without duplicate CE StatPart stacking.
- Actual CE runtime, MO weapon DefNames, and save behavior.

### Preliminary implementation rules
- Prefer verified CE StatDefs and extensibility points in Verb_MeleeAttackCE.
- Count attack fatigue once for a valid melee attack attempt; do not count calls that exit because of FullBodyBusy or similar preconditions.
- Count received-hit fatigue only after an actual melee hit; successful dodge/parry must not count.
- Do not connect ranged verbs to MCS fatigue or stance stats.
- Every Harmony patch must have target-version signature checks, fail-safe behavior, and rate-limited logging.
