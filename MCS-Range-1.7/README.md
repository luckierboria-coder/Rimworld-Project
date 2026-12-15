# MCS: Range

## 中文

**项目状态：** M0 框架开发中；尚未发布，尚未完成游戏内验证。

MCS（Medieval Combat Stances）是一套分模块的战斗姿态体系：
- **MCS Melee：** 现有 Medieval Combat Stances 近战模块，管理近战姿态、近战事件疲劳与武器熟练度。
- **MCS: Range：** 本项目，管理远程战斗姿态与远程事件疲劳。

两个模块是独立 RimWorld Mod，不互相要求运行时依赖。它们遵循相同的疲劳规则，但疲劳事件域分离：近战模块处理近战攻击/受击，Range 模块处理远程攻击/受击。安装两个模块不会把近战事件错误计入远程疲劳，反之亦然。

### MCS: Range 的职责
- 目标：RimWorld 1.7；Combat Extended（CE）为必需依赖；Medieval Overhaul（MO）为优先适配目标。
- CE 负责弹道、命中、弹药、装填、穿甲、伤害和原生瞄准/射击模式。
- 本 Mod 负责远程姿态状态、Shooting 技能解锁、姿态互斥和远程事件疲劳。
- 通用适配弓、弩、投掷武器、火器及其他远程武器；不硬编码 MO 武器 Def 名称。
- CE Tactical Actions 可选共存；不重复实现蹲伏、卧倒、匍匐和掩体动作。

### 疲劳规则（与 MCS Melee 对齐）
- 仅在远程姿态激活期间，发起一次远程攻击就增加疲劳，不论命中或落空。
- 仅在远程姿态激活期间，Pawn 实际受到一次远程命中才增加受击疲劳。
- 远程攻击疲劳与远程受击疲劳分别有基础增量；各姿态有独立倍率。
- 疲劳随时间持续恢复，即使姿态仍处于激活状态也会恢复。
- 疲劳超过启动阈值时，禁止开启新姿态或切换姿态；当前姿态可以继续维持。
- 疲劳达到最大值时立即解除当前姿态。
- 无姿态切换冷却；切换本身不增加疲劳。
- 疲劳只限制姿态系统，不直接降低 Pawn 的基础射击能力。
- 不新增独立耐力或战斗体力条；所有数值可在 Mod Settings 调整。

### 内部兼容性
为保持早期开发存档和设置连续性，虽然显示名称改为 MCS: Range，内部 packageId、AssemblyName、命名空间、Scribe 类型名和存档键暂时保持原值：
- packageId：Allen.CombatStandsRanged
- AssemblyName：CombatStandsRanged
- RootNamespace：Allen.CombatStandsRanged

这不构成对旧项目名称的用户界面保留；游戏内显示名称和设置分类均使用 MCS: Range。

## English

**Project status:** M0 framework in development; not released and not yet validated in-game.

MCS (Medieval Combat Stances) is a modular combat-stance family:
- **MCS Melee:** the existing Medieval Combat Stances melee module, responsible for melee stances, melee-event fatigue and weapon mastery.
- **MCS: Range:** this project, responsible for ranged-combat stances and ranged-event fatigue.

The two modules are independent RimWorld mods and do not require one another at runtime. They follow the same fatigue rules but keep separate event domains: the melee module handles melee attacks/hits, while Range handles ranged attacks/hits. Installing both does not incorrectly count melee events as ranged fatigue or vice versa.

### MCS: Range responsibilities
- Target: RimWorld 1.7; Combat Extended (CE) is required; Medieval Overhaul (MO) is the priority compatibility target.
- CE owns projectile simulation, hit resolution, ammunition, reloading, penetration, damage, and native aim/fire modes.
- This mod owns ranged stance state, Shooting-skill unlocks, stance exclusivity and ranged-event fatigue.
- Generic support is intended for bows, crossbows, thrown weapons, firearms and other ranged weapons; MO weapon Def names are not hardcoded.
- CE Tactical Actions is an optional coexistence target. This mod does not duplicate crouching, prone, crawling or cover actions.

### Fatigue rules (aligned with MCS Melee)
- While a ranged stance is active, each initiated ranged attack adds fatigue whether it hits or misses.
- While a ranged stance is active, each actual received ranged hit adds received-hit fatigue.
- Ranged attack fatigue and received-ranged-hit fatigue have separate base increments; each stance has its own multiplier.
- Fatigue recovers continuously over time, including while a stance remains active.
- Above the activation threshold, a Pawn cannot start a new stance or switch stances; the current stance may remain active.
- Reaching maximum fatigue immediately cancels the current stance.
- No stance-switch cooldown; switching itself adds no fatigue.
- Fatigue gates only the stance system and does not directly reduce baseline shooting ability.
- No separate stamina or combat-energy bar; all numeric values are adjustable in Mod Settings.

### Internal compatibility
To preserve continuity for early development saves and settings, the visible name changes to MCS: Range while the internal packageId, AssemblyName, namespace, Scribe type names and save keys remain unchanged for now:
- packageId: Allen.CombatStandsRanged
- AssemblyName: CombatStandsRanged
- RootNamespace: Allen.CombatStandsRanged

This does not preserve the old project name in the user interface; the in-game display name and settings category both use MCS: Range.
