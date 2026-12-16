# MSC shared combat stamina / MSC 统一战斗耐力
Approved by user 2026-12-16. Supersedes prior independent fatigue channels and previous fatigue terminology in both M0 specifications.

- One pool per humanlike Pawn, shared by MSC: Melee and MSC: Range. No second fatigue/stamina pool.
- Combat stamina starts full (default 100). Valid attack attempts and actual received hits consume stamina while the respective stance is active; dodge/parry do not count as received hits. Melee and ranged event ownership remains separate; do not debit the same attack twice.
- Stamina regenerates over game ticks even while maintaining a stance. Maintaining a stance alone costs nothing. Default recovery 0.5 per 60 simulation ticks; activation requires at least 25 of 100 (equivalent to former fatigue <=75). All balance parameters adjustable.
- Zero stamina immediately clears active stances in both modules. No cooldown; switching does not spend stamina. Low stamina does not directly penalize baseline combat stats.
- Master melee down/kill events restore the same shared pool, per eligible event.
- Implementation decision: MSC.Core is a small shared dependency of both modules, with one GameComponent and one Scribe owner; modules can be installed separately with Core. Core owns max, activation minimum and recovery; each module owns its own attack/hit costs and stance multipliers.
- The new resource is positive remaining stamina, not an increasing fatigue meter. Existing prototype save migration must be verified before release.
- Cross-module stance mutual exclusion is not changed by this decision; no new cross-module exclusivity rule is implied.
- Acceptance: Melee expenditure visible to Range and vice versa, zero clears both, recovery occurs once, save/load one pool, no per-tick world Pawn scan, no duplicate debits.

## 中文
每个 Humanlike Pawn 仅有一个近战、远程共用的战斗耐力池；初始满值100，攻击尝试和实际受击消耗（对应姿态启用时），招架/闪避不计受击，单纯维持姿态不消耗，持续按游戏 Tick 恢复。默认恢复0.5点/60 Tick，耐力低于25不能开启或切换新姿态，归零立即解除两个模块的当前姿态。不增加冷却，不削弱基础战斗能力。大师事件恢复同一耐力池。以上平衡数值可调。Core 是开发者选定的共用依赖，负责唯一存档及恢复，Melee/Range 各自负责事件与倍率。跨模块姿态互斥未另行决定。
