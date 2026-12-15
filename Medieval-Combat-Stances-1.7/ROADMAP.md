# MCS 路线图

## 中文

### M0 — 基础姿态与武器熟练度（当前冻结范围）

1. **工程与接口审计**
   - 核对 RimWorld 1.7、Harmony、CE 1.7 的目标 API。
   - 确认 CE 命中、招架、闪避、暴击、反击、攻击冷却及伤害调用链。
   - 确认 MO 武器 DefName 分类清单。
2. **核心状态**
   - 人形 Pawn 的姿态状态、互斥、开关、技能解锁、训练器永久解锁。
   - 疲劳数值、事件增量、时间恢复、阈值和满值自动解除。
   - 存档保存与旧存档加入。
3. **CE 近战接入**
   - 近战攻击尝试、近战命中受击、招架/闪避排除、远程排除。
   - 五种姿态的 CE 属性修正与武器适配系数。
   - 大师姿态击倒/击杀事件恢复。
4. **武器熟练度**
   - 11 类武器分类数据库。
   - 1–10 级成长、生成 Pawn 初始专精、命中/攻击冷却/招架收益。
   - Skills 页面显示和当前武器提示。
5. **姿态 AI**
   - 所有非玩家阵营人形 Pawn 的动态姿态评估。
   - 战斗状态门控、切换优势阈值、缓存和低开销验证。
6. **训练器与经济**
   - 五种一次性训练器。
   - 稀有战斗/武器商人库存和战斗、军事、救援任务奖励。
7. **UI、设置与验证**
   - Ability Gizmo、疲劳与熟练度显示。
   - 所有数值进入 Mod Settings。
   - XML、编译、存档、性能和真实游戏验收。

### M1 / M2

M0 完成并通过用户验收前，不预先承诺或实现新功能。后续范围由用户另行批准。

## English

### M0 — Core stances and weapon mastery (frozen current scope)

1. **Project setup and API audit**
   - Verify target APIs for RimWorld 1.7, Harmony, and CE 1.7.
   - Confirm CE hit, parry, dodge, critical-hit, riposte, attack-cooldown, and damage call paths.
   - Confirm the MO weapon DefName classification list.
2. **Core state**
   - Humanlike pawn stance state, mutual exclusion, toggling, skill unlocks, and permanent trainer unlocks.
   - Fatigue value, event increments, time-based recovery, activation threshold, and forced cancellation at the cap.
   - Save persistence and adding the mod to existing saves.
3. **CE melee integration**
   - Melee attack attempts, received melee hits, dodge/parry exclusions, and ranged exclusions.
   - CE stat modifiers and weapon-fit coefficients for all five stances.
   - Master-stance recovery on down/kill events.
4. **Weapon mastery**
   - Eleven-category weapon classification database.
   - Levels 1–10, generated-pawn starting specialization, and hit/cooldown/parry benefits.
   - Skills-page display and current-weapon tooltip.
5. **Stance AI**
   - Dynamic stance evaluation for non-player humanlike pawns of all factions.
   - Combat-state gating, switch-advantage threshold, caching, and low-overhead validation.
6. **Trainers and economy**
   - Five one-use stance trainers.
   - Rare combat/weapon trader stock and battle, military, and rescue quest rewards.
7. **UI, settings, and validation**
   - Ability Gizmos, fatigue and mastery display.
   - Every numeric value exposed in Mod Settings.
   - XML, compilation, save, performance, and actual in-game acceptance.

### M1 / M2

No later features are promised or implemented before M0 is complete and user-accepted. Future scope requires separate user approval.
