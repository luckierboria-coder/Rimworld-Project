# MSC

## 中文
MSC 是一个 RimWorld 1.7 + Combat Extended 的统一战斗 Mod，优先适配 Medieval Overhaul。2026-12-16 用户批准合并原 MSC: Core、Melee、Range 为一个安装目录和一个程序集。Package ID 为 allen.msc；仅依赖 Harmony 和 CE。近战、远程、战斗耐力仍是内部代码模块，不是三个独立 Mod。
一个 Pawn 只有一个战斗耐力池，默认为 100；最低启动 25；每 60 游戏 Tick 恢复 0.5；无论是否启用架势，所有战斗攻击和实际受击均消耗，启用任何架势会增加消耗，四类基础成本独立配置；维持架势不消耗，归零取消两类架势。所有平衡数值可调。合并不自行改变既有玩法；近远程架势全局互斥，玩家与 NPC 一致。
开发状态见 PROGRESS.md。历史规格见 docs/history；其中独立安装、独立疲劳池和按时间累积疲劳的条款已废止。旧原型包迁移未实现，不与旧三个包同时加载。尚未发布可玩版本。

## English
MSC is one unified combat mod for RimWorld 1.7 + Combat Extended, prioritizing Medieval Overhaul. On 2026-12-16 the user approved merging Core, Melee and Range into one install directory and assembly. Package ID allen.msc; only Harmony and CE are required. Melee, ranged and stamina remain internal code modules, not separately installable mods.
Each Pawn has one combat stamina pool (default 100); minimum activation 25; recovery 0.5 per 60 game ticks; all combat attacks and actual received hits spend stamina regardless of stance activation, any active stance increases event costs, all four base costs are independently configurable, and maintaining stances does not, and depletion clears both stance types. Balance values are configurable. No other gameplay change is implied by packaging; melee and ranged stances are globally exclusive for players and NPCs.
See PROGRESS.md. Historical specifications are in docs/history; separate-installation, independent-fatigue and time-driven fatigue clauses are superseded. Migration from old prototype packages is not implemented; never load the old three packages together with MSC. No playable release yet.

## 2026-12-16 最新规则 / Latest rules
见 [最新用户修订](docs/STAMINA-UNLOCK-PERFORMANCE.md)。耐力不足 N 禁止攻击，低于 M 减速，M>N；默认 N=10、M=30、移速×0.5。架势达到技能门槛终身解锁。熟练度运行时机制停用，保留框架；取消训练器及商人/任务奖励。RimHUD 可选耐力条。CE 全兼容和高性能为发布硬条件。
See the linked amendment: below N block attacks; below M slow, M>N; default 10/30/0.5. Permanent skill-based unlocks. Mastery dormant, trainer and associated rewards cancelled. Optional RimHUD stamina widget. Full CE compatibility and high performance are mandatory release gates.


## Alpha 测试安装 / Alpha test installation
中文：首个完整测试候选包由 [CI 49700326374](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/49700326374) 生成（28/28 自动策略检查、编译及打包通过）。下载名为 MSC-0.1.0-alpha-test-candidate 的 artifact；如果下载的是外层归档，先取出内部 ZIP，再将 MSC 目录解压到 RimWorld/Mods。确认 MSC/About/About.xml 和 MSC/1.7/Assemblies/MSC.dll 存在。启用 Harmony、CE，再启用 MSC，MO 与 RimHUD 可选；不要同时加载旧 MSC 原型。RimHUD 布局中添加 Combat stamina。建议备份存档，在新游戏或存档副本上验证。报告 Player.log、实际模组版本及复现步骤；验收见 docs/TEST-PLAN.md。正式图标、运行兼容和性能未验收。
English: The first complete test candidate was produced by the linked CI (28/28 policy checks, compilation and packaging passed). Download the named artifact; unwrap the inner ZIP if necessary, then extract the MSC folder under RimWorld/Mods. Confirm MSC/About/About.xml and MSC/1.7/Assemblies/MSC.dll. Enable Harmony and CE before MSC; MO and RimHUD are optional. Do not load old MSC prototypes concurrently. Add Combat stamina to the RimHUD layout. Back up saves and test in a new game or save copy. Report Player.log, installed mod versions and reproduction steps; see docs/TEST-PLAN.md. Final icons, runtime compatibility and performance are not accepted yet.


最新用户审查修订见 [2026-12-16-REVIEW-AMENDMENT.md](docs/2026-12-16-REVIEW-AMENDMENT.md)，优先于历史规则。低于 N 禁止一切主动耗耐动作，成功闪避、盾牌格挡、反击扣耐力，普通招架免费且不受 N 限制，执行后结算；NPC 保留耐力并根据变化评估。 / The linked review amendment supersedes historical rules: below N prohibit voluntary stamina actions; successful dodge/shield block/riposte cost stamina after execution; weapon/unarmed parry is free and not gated by N, NPCs conserve stamina and rescore on changes.
