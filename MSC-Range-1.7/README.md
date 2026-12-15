# MSC: Range

## 中文

**项目状态：** M0 框架开发中；尚未发布，尚未完成游戏内验证。

MSC 是统一近战/远程战斗体系，包含两个独立模块：
- **MSC: Melee：** 近战姿态、近战事件疲劳与近战武器熟练度。
- **MSC: Range：** 本项目，负责远程战斗姿态与远程事件疲劳。

两个模块独立安装，不互相要求运行时依赖，也不强制引入公共核心。当前疲劳数值分别保存：Melee 统计近战事件，Range 统计远程事件；不会把两种事件混入同一条疲劳值。

### MSC: Range 的职责
- 目标：RimWorld 1.7；Combat Extended（CE）为必需依赖；Medieval Overhaul（MO）为优先适配目标。
- CE 负责弹道、命中、弹药、装填、穿甲、伤害和原生瞄准/射击模式。
- 本 Mod 负责远程姿态状态、Shooting 技能门槛、姿态互斥和远程事件疲劳。
- 通用适配弓、弩、投掷武器、火器及其他远程武器；不硬编码 MO 武器 Def 名称。
- CE Tactical Actions 可选共存；不重复实现蹲伏、卧倒、匍匐和掩体动作。

### 疲劳规则（与 MSC: Melee 同规则）
- 仅在远程姿态激活期间，发起一次远程攻击就增加疲劳，不论命中或落空。
- 仅在远程姿态激活期间，Pawn 实际受到一次远程命中才增加受击疲劳。
- 远程攻击疲劳与远程受击疲劳分别有基础增量；各姿态有独立倍率。
- 疲劳每 Tick 持续恢复，即使姿态仍处于激活状态也会恢复。
- 疲劳超过启动阈值时，禁止开启新姿态或切换姿态；当前姿态可以继续维持。
- 疲劳达到最大值时立即解除当前姿态。
- 无姿态切换冷却；切换本身不增加疲劳。
- 疲劳只限制姿态系统，不直接降低 Pawn 的基础射击能力。
- 不新增独立耐力或战斗体力条；所有数值可在 Mod Settings 调整。

### 默认疲劳参数

| 参数 | 初始值 |
|---|---:|
| 最大疲劳 | 100 |
| 启动阈值 | 75 |
| 每次发起远程攻击 | 1 |
| 每次实际受到远程命中 | 1 |
| 每秒恢复 | 0.5 |
| 每姿态事件倍率 | 1.0x |

这些默认值与 MSC: Melee 的疲劳设置对齐。Range 只统计远程事件，并独立保存远程疲劳。

### 技术身份
- Package ID：allen.msc.range
- Assembly：MSC.Range.dll
- Namespace：MSC.Range
- Harmony ID：allen.msc.range

## English

**Project status:** M0 framework in development; not released and not yet validated in-game.

MSC is a unified melee/ranged combat system with two independent modules:
- **MSC: Melee:** melee stances, melee-event fatigue and melee weapon mastery.
- **MSC: Range:** this project, responsible for ranged-combat stances and ranged-event fatigue.

The modules are independently installable and do not require one another at runtime; no mandatory shared core is introduced. Fatigue values are currently stored separately: Melee counts melee events, while Range counts ranged events. The two event domains do not feed one shared fatigue value.

### MSC: Range responsibilities
- Target: RimWorld 1.7; Combat Extended (CE) is required; Medieval Overhaul (MO) is the priority compatibility target.
- CE owns projectile simulation, hit resolution, ammunition, reloading, penetration, damage, and native aim/fire modes.
- This mod owns ranged stance state, Shooting-skill requirements, stance exclusivity and ranged-event fatigue.
- Generic support is intended for bows, crossbows, thrown weapons, firearms and other ranged weapons; MO weapon Def names are not hardcoded.
- CE Tactical Actions is an optional coexistence target. This mod does not duplicate crouching, prone, crawling or cover actions.

### Fatigue rules (same model as MSC: Melee)
- While a ranged stance is active, each initiated ranged attack adds fatigue whether it hits or misses.
- While a ranged stance is active, each actual received ranged hit adds received-hit fatigue.
- Ranged attack fatigue and received-ranged-hit fatigue have separate base increments; each stance has its own multiplier.
- Fatigue recovers every tick, including while a stance remains active.
- Above the activation threshold, a Pawn cannot start a new stance or switch stances; the current stance may remain active.
- Reaching maximum fatigue immediately cancels the current stance.
- No stance-switch cooldown; switching itself adds no fatigue.
- Fatigue gates only the stance system and does not directly reduce baseline shooting ability.
- No separate stamina or combat-energy bar; all numeric values are adjustable in Mod Settings.

### Default fatigue parameters

| Setting | Initial value |
|---|---:|
| Maximum fatigue | 100 |
| Activation threshold | 75 |
| Per initiated ranged attack | 1 |
| Per actual received ranged hit | 1 |
| Recovery per second | 0.5 |
| Per-stance event multiplier | 1.0x |

These defaults align with MSC: Melee fatigue settings. Range counts ranged events only and persists its ranged-fatigue value independently.

### Technical identity
- Package ID: allen.msc.range
- Assembly: MSC.Range.dll
- Namespace: MSC.Range
- Harmony ID: allen.msc.range
