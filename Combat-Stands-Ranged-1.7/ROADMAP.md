# 开发路线 / Roadmap

## 中文

| 阶段 | 内容 | 状态 |
| --- | --- | --- |
| M0 | 独立框架、姿态定义、Pawn 状态存档、技能门槛、互斥、疲劳状态基础 | 进行中 |
| M1 | 玩家姿态 Gizmo；首个可用姿态；通过 CE Pawn 侧属性接口验证效果 | 未开始 |
| M2 | 第二种姿态；验证 CE 瞄准准备时间等接口，不覆盖 CE 原生瞄准模式 | 未开始 |
| M3 | 完整疲劳积累、恢复、阈值和设置 | 未开始 |
| M4 | MO 弓、弩、投掷武器、早期火器及第三方武器通用适配 | 未开始 |
| M5 | NPC 自主姿态选择、冷却和战术决策 | 未开始 |
| M6 | 与 CE Tactical Actions 共存测试、平衡和性能验证 | 未开始 |

### 冻结原则

- 玩家主动选择姿态；NPC 后续自主选择。
- 一个 Pawn 同时只能有一种远程姿态。
- Shooting 技能负责解锁；独立武器熟练度暂不纳入 M0。
- 通用姿态优先，不按 MO 武器名称硬编码。
- CE 保留底层战斗计算。

## English

| Phase | Scope | Status |
| --- | --- | --- |
| M0 | Independent framework, stance Defs, persisted Pawn state, skill gates, exclusivity and fatigue foundation | In progress |
| M1 | Player stance Gizmo, first usable stance and validation through a CE Pawn-side stat interface | Not started |
| M2 | Second stance; verify CE aiming warmup interfaces without replacing native CE aim modes | Not started |
| M3 | Full fatigue accumulation, recovery, thresholds and settings | Not started |
| M4 | Generic support for MO bows, crossbows, thrown weapons, early firearms and third-party weapons | Not started |
| M5 | Autonomous NPC stance selection, cooldowns and tactical decisions | Not started |
| M6 | Coexistence tests with CE Tactical Actions, balance and performance validation | Not started |

### Frozen principles

- Players select stances manually; NPCs will select autonomously in a later phase.
- A Pawn may have only one active ranged stance at a time.
- Shooting skill controls unlocks; independent weapon proficiency is excluded from M0.
- Generic stances take priority; do not hardcode MO weapon names.
- CE retains ownership of low-level combat calculations.
