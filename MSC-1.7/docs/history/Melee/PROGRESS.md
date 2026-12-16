# MSC: Melee 开发进度 / MSC: Melee Progress

## 中文

- 日期：2026-12-15
- 体系：MSC 统一近战/远程战斗体系
- 模块：MSC: Melee
- 权威仓库：luckierboria-coder/Rimworld-Project
- 项目路径：MSC-Melee-1.7/
- 当前分支：agent/gpt62/medieval-combat-stances-20261215-m0（历史分支名暂保留，不影响正式 Mod 命名）
- 当前源码基线：9e339a7e47ba1a06073f9f7a3d6dd6f54321da66
- 阶段：M0 规格冻结；姿态/疲劳、武器熟练度和熟练度 UI 已通过 CI 编译。
- 已完成：MSC 命名与模块边界文档；.NET 10 工程；数值设置 UI；Pawn 状态 Scribe；姿态解锁/切换；玩家 Gizmo；事件疲劳与时间恢复；CE 近战攻击、命中、反刺与盾牌反刺 Hook。
- 姿态效果：五种姿态 StatPart；Counter/Skirmish 反刺概率和伤害；Master 击倒/击杀事件归属；武器适配系数；Skirmish 重型武器与护甲惩罚。
- 武器熟练度：11 类、1–10 级、命中/落空/招架 XP、生成 Pawn 主修类别和技能映射、Scribe 存档。
- 分类数据：原版基础映射；Medieval Overhaul 1.7 映射 52 个 DefName，来源与清单见 docs/WEAPON-CATEGORY-MAPPING.md；未知近战武器归 Other，徒手独立归 Unarmed。
- UI：Pawn Character 页面熟练度摘要；已装备近战武器 Inspect 信息行；姿态 Gizmo tooltip 显示当前熟练度。
- 性能：GameComponentTick 只遍历活跃姿态/疲劳 Pawn；纯熟练度数据不进入每 Tick 热路径；Pawn Destroy 时清理记录。
- 编译状态：GitHub Actions run #52（49523308011）成功；当前源码骨架、姿态和熟练度 UI 可编译。
- 未完成：非玩家阵营动态姿态 AI；五种训练器、稀有商人库存与任务奖励；特殊 Hediff/第三方反刺覆盖；完整存档兼容、性能回归和游戏内测试。
- 统一体系约束：MSC: Range 必须复用 MSC 疲劳框架，不另造战斗体力系统。当前工作模型为近战/远程分别记录疲劳值、共享事件/恢复/阈值规则；单池或双通道、MSC.Core/共享 API 的最终结构尚未冻结。
- 验证边界：当前只有编译验证；StatPart 注册、Harmony 运行时覆盖、XML Def 加载、UI transpiler、存档与真实游戏行为均未验证。
- 下一步：完成 NPC 动态姿态 AI；随后训练器/经济生成，再准备可安装测试包。

## English

- Date: 2026-12-15
- System: MSC unified melee/ranged combat system
- Module: MSC: Melee
- Authoritative repository: luckierboria-coder/Rimworld-Project
- Project path: MSC-Melee-1.7/
- Current branch: agent/gpt62/medieval-combat-stances-20261215-m0 (historical branch slug retained; official mod name is unchanged)
- Current source baseline: 9e339a7e47ba1a06073f9f7a3d6dd6f54321da66
- Stage: M0 frozen; melee stance/fatigue, weapon mastery, and mastery UI compile in CI.
- Completed: MSC naming/module-boundary docs; .NET 10 project; numeric settings UI; Pawn-state Scribe; stance unlock/switch; player Gizmos; event fatigue/recovery; CE attack, hit, riposte, and shield-riposte hooks.
- Stance effects: five stance StatParts; Counter/Skirmish riposte chance and damage; Master down/kill attribution; weapon-fit coefficients; Skirmish heavy-weapon/armor penalties.
- Weapon mastery: 11 categories, levels 1–10, hit/miss/parry XP, generated-Pawn primary specialization and skill scaling, Scribe persistence.
- Classification: vanilla base mappings; 52 Medieval Overhaul 1.7 DefNames, source files listed in docs/WEAPON-CATEGORY-MAPPING.md; unknown melee weapons fall back to Other, Unarmed is separate.
- UI: 11-category summary on the Pawn Character page; equipped melee weapon Inspect line; current mastery in stance Gizmo tooltip.
- Performance: GameComponentTick iterates only active stance/fatigue Pawns; mastery-only data is not on the per-tick hot path; Pawn Destroy removes its state.
- Build status: GitHub Actions run #52 (49523308011) succeeded.
- Outstanding: non-player dynamic stance AI; five trainers, rare-trader stock and quest rewards; special Hediff/third-party riposte coverage; full save compatibility, performance regression, and in-game tests.
- Unified-system constraint: MSC: Range must reuse the MSC fatigue framework, not invent a separate battle-stamina system. Current working model tracks melee/ranged fatigue separately while sharing event/recovery/threshold rules; single-pool vs dual-channel and MSC.Core vs shared-API architecture remain unfrozen.
- Validation boundary: compile-only. Runtime StatPart registration, Harmony coverage, XML Def loading, UI transpiler, saves, and actual in-game behavior remain unverified.
- Next: finish dynamic NPC stance AI, then trainer/economy generation, followed by an installable test package.

## 2026-12-16 — NPC AI build repair
- Confirmed official identity MSC: Melee (allen.msc.melee), sibling MSC: Range. Historical branch slug retained.
- NPC AI source already exists; CI run #70 failed due to missing Verse.AI import and inaccessible Pawn.Tick nameof reference. Corrected both, removed duplicate using, and connected AI fatigue scoring to configured stance multipliers.
- New commit requires CI verification; no runtime validation claimed. Trainers and economy remain outstanding.

## 2026-12-16 — shared stamina integration
- Prior NPC AI repair build #72 (49679567049) succeeded.
- User approved one shared combat stamina pool; Core now owns shared max, activation minimum, regeneration and save state. Melee calls Core for spending, restoration, gating, UI and depletion cancellation. Legacy per-Melee fatigue storage removed; old prototype save migration not implemented. Historical Fatigue.* keys remain for local cost settings for compatibility.
- Core and this integration require CI/runtime verification; Range event integration remains separate work. No gameplay package yet.
