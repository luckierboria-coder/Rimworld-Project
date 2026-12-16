# MSC: Melee 路线图 / MSC: Melee Roadmap

## 中文

### M0 — 近战姿态与武器熟练度（用户冻结范围）

1. 工程与 CE 1.7 API 审计。
2. 人形 Pawn 近战状态、姿态互斥、技能解锁、训练器永久解锁与存档。
3. 事件驱动疲劳：近战攻击尝试、实际近战受击、时间恢复、阈值与满值解除。
4. CE 近战属性接入：命中、招架、闪避、暴击、反击、攻击冷却与伤害。
5. 五种姿态的属性修正和武器适配。
6. 11 类武器熟练度：生成专精、实战成长、属性收益、Skills UI。
7. 所有非玩家阵营人形 Pawn 的低开销动态姿态 AI。
8. 五种一次性训练器、稀有商人库存与指定任务奖励。
9. Mod Settings、存档兼容、性能与真实游戏验收。

### MSC 体系边界

- MSC: Melee 与 MSC: Range 是同一体系下的独立兄弟模块。
- M0 只实现近战；Range 不属于本项目的 M0 交付。
- 不在共享 API 尚未确定前建立强制公共核心或模块间硬依赖。

### 后续阶段

M0 完成并通过用户验收前，不预先承诺或实现新功能。后续范围由用户另行批准。

## English

### M0 — Melee stances and weapon mastery (user-frozen scope)

1. Project setup and CE 1.7 API audit.
2. Humanlike Pawn melee state, stance exclusivity, skill unlocks, permanent trainer unlocks, and save persistence.
3. Event-based fatigue: initiated melee attacks, actual received melee hits, time recovery, activation threshold, and cancellation at the cap.
4. CE melee-stat integration: hit, parry, dodge, critical chance, riposte, attack cooldown, and damage.
5. Five stance modifiers and weapon-fit coefficients.
6. Eleven weapon-mastery categories: generated specialization, combat XP, stat benefits, and Skills UI.
7. Low-overhead dynamic stance AI for non-player humanlike Pawns of all factions.
8. Five one-use trainers, rare trader stock, and supported quest rewards.
9. Mod Settings, save compatibility, performance, and actual in-game acceptance.

### MSC system boundary

- MSC: Melee and MSC: Range are independent sibling modules in one system.
- M0 implements melee only; Range is not part of this project's M0 deliverable.
- Do not introduce a mandatory shared core or hard module dependency before the shared API is defined.

### Later phases

No later features are promised or implemented before M0 is complete and user-accepted. Future scope requires separate user approval.
