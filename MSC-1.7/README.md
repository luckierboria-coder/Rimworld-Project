# MSC

## 中文
MSC 是一个 RimWorld 1.7 + Combat Extended 的统一战斗 Mod，优先适配 Medieval Overhaul。2026-12-16 用户批准合并原 MSC: Core、Melee、Range 为一个安装目录和一个程序集。Package ID 为 allen.msc；仅依赖 Harmony 和 CE。近战、远程、战斗耐力仍是内部代码模块，不是三个独立 Mod。
一个 Pawn 只有一个战斗耐力池，默认为 100；最低启动 25；每 60 游戏 Tick 恢复 0.5；无论是否启用姿态，所有战斗攻击和实际受击均消耗，启用任何姿态会增加消耗，四类基础成本独立配置；维持姿态不消耗，归零取消两类姿态。所有平衡数值可调。合并不自行改变既有玩法；跨近战/远程姿态互斥尚未确定。
开发状态见 PROGRESS.md。历史规格见 docs/history；其中独立安装、独立疲劳池和按时间累积疲劳的条款已废止。旧原型包迁移未实现，不与旧三个包同时加载。尚未发布可玩版本。

## English
MSC is one unified combat mod for RimWorld 1.7 + Combat Extended, prioritizing Medieval Overhaul. On 2026-12-16 the user approved merging Core, Melee and Range into one install directory and assembly. Package ID allen.msc; only Harmony and CE are required. Melee, ranged and stamina remain internal code modules, not separately installable mods.
Each Pawn has one combat stamina pool (default 100); minimum activation 25; recovery 0.5 per 60 game ticks; all combat attacks and actual received hits spend stamina regardless of stance activation, any active stance increases event costs, all four base costs are independently configurable, and maintaining stances does not, and depletion clears both stance types. Balance values are configurable. No other gameplay change is implied by packaging; cross-melee/ranged stance exclusivity remains unresolved.
See PROGRESS.md. Historical specifications are in docs/history; separate-installation, independent-fatigue and time-driven fatigue clauses are superseded. Migration from old prototype packages is not implemented; never load the old three packages together with MSC. No playable release yet.

## 2026-12-16 最新规则 / Latest rules
见 [最新用户修订](docs/STAMINA-UNLOCK-PERFORMANCE.md)。耐力不足 N 禁止攻击，低于 M 减速，M>N；默认 N=10、M=30、移速×0.5。姿态达到技能门槛终身解锁。熟练度运行时机制停用，保留框架；取消训练器及商人/任务奖励。RimHUD 可选耐力条。CE 全兼容和高性能为发布硬条件。
See the linked amendment: below N block attacks; below M slow, M>N; default 10/30/0.5. Permanent skill-based unlocks. Mastery dormant, trainer and associated rewards cancelled. Optional RimHUD stamina widget. Full CE compatibility and high performance are mandatory release gates.
