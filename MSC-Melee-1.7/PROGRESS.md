# MSC: Melee 开发进度 / MSC: Melee Progress

## 中文

- 日期：2026-12-15
- 体系：MSC 统一近战/远程战斗体系
- 模块：MSC: Melee
- 权威仓库：luckierboria-coder/Rimworld-Project
- 项目路径：MSC-Melee-1.7/
- 当前分支：agent/gpt62/medieval-combat-stances-20261215-m0（历史分支名暂保留，不影响 Mod 正式命名）
- 当前源码基线：a726cc9a76c9b84c2a48386085094799a8f01d1f
- 阶段：M0 规格冻结；近战姿态/疲劳核心与首批属性接入已编译。
- 已完成：MSC 命名体系、模块边界文档、.NET 10 工程、数值设置 UI、Pawn 状态 Scribe、姿态解锁/切换控制、玩家 Gizmo、疲劳恢复与阈值逻辑。
- CE Hook：TryCastShot Prefix 记录近战攻击尝试；ApplyMeleeDamageToTarget Postfix 记录实际命中；DoParry Prefix 记录反刺攻击疲劳；盾牌反刺通过 DoParry Postfix 记录受击疲劳；Counter/Skirmish 的反刺概率通过 GetComparativeChanceAgainst 区分普通暴击调用与反刺判定；反刺伤害通过 Pawn.TakeDamage 上下文修正。
- StatPart：已注册到 MeleeHitChance、MeleeCritChance、MeleeDodgeChance、MeleeParryChance、MeleeDamageFactor、MeleeWeapon_CooldownMultiplier、MoveSpeed。实现防御/进攻/游击/反击/大师首批数值效果。
- 编译状态：GitHub Actions run #13（49517670132）成功；覆盖 MSC.Melee.dll 编译与产物检查。
- 未完成：11 类熟练度分类器/成长/UI、MO/CE 完整 DefName 映射、武器适配系数与游击重型惩罚、NPC AI、训练器、Master 击倒/击杀归属、特殊 Hediff 反刺覆盖、存档与游戏内测试、性能测试。
- 已知限制：本轮只验证编译；StatPart 注册和 CE Harmony Hook 尚未在真实游戏中验证。特殊第三方 Hediff 反刺路径仍需单独审计。当前 Gizmo 使用原版临时图标。
- 下一步：建立 11 类武器分类 Def 数据库与 Pawn 熟练度存档，再接入 CE 命中/落空/招架经验事件。

## English

- Date: 2026-12-15
- System: MSC unified melee/ranged combat system
- Module: MSC: Melee
- Authoritative repository: luckierboria-coder/Rimworld-Project
- Project path: MSC-Melee-1.7/
- Current branch: agent/gpt62/medieval-combat-stances-20261215-m0 (the historical branch slug is retained and does not affect the official mod name)
- Current source baseline: a726cc9a76c9b84c2a48386085094799a8f01d1f
- Stage: M0 frozen; melee stance/fatigue core and initial stat integration compile.
- Completed: MSC naming and module-boundary docs, .NET 10 project, numeric-settings UI, Pawn-state Scribe persistence, stance unlock/toggle control, player Gizmos, fatigue recovery, and threshold logic.
- CE hooks: TryCastShot prefix records initiated melee attacks; ApplyMeleeDamageToTarget postfix records connected hits; DoParry prefix records riposte attack fatigue; shield-riposte received-hit fatigue is recorded in DoParry postfix; Counter/Skirmish riposte chance uses GetComparativeChanceAgainst while distinguishing riposte checks from normal critical rolls; riposte damage is modified through a Pawn.TakeDamage context.
- StatParts: registered on MeleeHitChance, MeleeCritChance, MeleeDodgeChance, MeleeParryChance, MeleeDamageFactor, MeleeWeapon_CooldownMultiplier, and MoveSpeed. Initial numeric effects for Guard, Offense, Skirmish, Counter, and Master are implemented.
- Build status: GitHub Actions run #13 (49517670132) succeeded, including MSC.Melee.dll compilation and output checks.
- Outstanding: 11-category mastery classifier/progression/UI, complete MO/CE DefName mappings, weapon-fit coefficients and Skirmish heavy-gear penalties, NPC AI, trainers, Master down/kill attribution, special Hediff riposte coverage, save/in-game tests, and performance tests.
- Known limitations: this phase is compile-validated only; StatPart registration and CE Harmony hooks have not been verified in an actual game. Special third-party Hediff riposte paths still require audit. Gizmos currently use a vanilla placeholder icon.
- Next: establish the 11-category weapon-classification Def database and Pawn mastery persistence, then connect CE hit/miss/parry XP events.
