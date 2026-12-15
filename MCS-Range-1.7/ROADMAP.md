# MCS: Range 路线图 / Roadmap

## 中文

| 阶段 | 内容 | 状态 |
| --- | --- | --- |
| M0 | 独立框架、姿态定义、Pawn 状态存档、技能门槛、互斥、MCS 事件疲劳规则及 Mod Settings | 进行中 |
| M1 | 玩家姿态 Gizmo；首个可用姿态；接入 CE 远程攻击/受击事件与 Pawn 侧瞄准属性 | 未开始 |
| M2 | 第二种姿态；验证瞄准准备时间等 CE 接口，不覆盖 CE 原生瞄准模式 | 未开始 |
| M3 | 疲劳 UI、数值平衡、封顶行为和性能验证 | 未开始 |
| M4 | MO 弓、弩、投掷武器、早期火器及第三方武器通用适配 | 未开始 |
| M5 | NPC 自主姿态选择和战术决策 | 未开始 |
| M6 | 与 CE Tactical Actions 共存测试、平衡和性能验证 | 未开始 |

### 冻结原则
- 本 Mod 是 MCS 战斗姿态体系的远程模块；现有 Medieval Combat Stances 是近战模块。
- 两个模块独立加载，不互为硬依赖；疲劳规则一致，事件域分离。
- 玩家主动选择姿态；NPC 自主选择留待后续阶段。
- 一个 Pawn 同时只能维持一种远程姿态。
- Shooting 技能负责解锁；不引入独立远程武器熟练度。
- 通用姿态优先，不按 MO 武器名称硬编码。
- CE 保留底层弹道、命中、弹药、装填、穿甲、伤害和原生瞄准/射击模式。
- 疲劳按远程事件累积：姿态开启期间发起远程攻击（命中/落空均计）和实际受到远程命中时增加。
- 疲劳持续按时间恢复，姿态开启期间也恢复；超过阈值禁止新姿态，达到最大值立即解除当前姿态。
- 无姿态切换冷却，切换不额外增加疲劳；疲劳不直接削弱基础射击能力。

## English

| Phase | Scope | Status |
| --- | --- | --- |
| M0 | Independent framework, stance Defs, persisted Pawn state, skill gates, exclusivity, MCS event-fatigue rules and Mod Settings | In progress |
| M1 | Player stance Gizmo, first usable stance, CE ranged attack/received-hit events and Pawn-side aiming stat integration | Not started |
| M2 | Second stance; verify CE aiming warmup interfaces without replacing native CE aim modes | Not started |
| M3 | Fatigue UI, numeric balancing, cap behavior and performance validation | Not started |
| M4 | Generic support for MO bows, crossbows, thrown weapons, early firearms and third-party weapons | Not started |
| M5 | Autonomous NPC stance selection and tactical decisions | Not started |
| M6 | Coexistence tests with CE Tactical Actions, balance and performance validation | Not started |

### Frozen principles
- This is the ranged module in the MCS combat-stance family; the existing Medieval Combat Stances project is the melee module.
- The two modules load independently and are not hard dependencies of one another; fatigue rules match while event domains remain separate.
- Players select stances manually; autonomous NPC selection is deferred.
- A Pawn may maintain only one ranged stance at a time.
- Shooting skill controls unlocks; no independent ranged-weapon mastery is introduced.
- Generic stances take priority; do not hardcode MO weapon names.
- CE retains ownership of projectile simulation, hit resolution, ammunition, reloading, penetration, damage and native aim/fire modes.
- Fatigue is event-based: while a stance is active, initiated ranged attacks (hit or miss) and actual received ranged hits add fatigue.
- Fatigue recovers continuously over time, including while active; above the threshold new stances are blocked, and reaching the maximum immediately cancels the active stance.
- No stance-switch cooldown; switching adds no fatigue; fatigue does not directly weaken baseline shooting.
