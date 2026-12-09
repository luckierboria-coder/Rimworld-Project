# GWP Military Audit Logging / GWP 军事审计日志

## Log location / 日志位置
`<RimWorld Config Folder>/RimPactsGWP/Logs/`

Files / 文件：`gwp-audit-YYYYMMDD.log`. A daily file rolls at 5 MiB. Retention is capped at the newest 14 files and 100 MiB total. / 单个日志文件达到 5 MiB 后自动分卷；最多保留最新的 14 个文件，总容量上限 100 MiB。

The ordinary RimWorld `Player.log` remains separate. / 普通 RimWorld `Player.log` 与 GWP 审计日志相互独立。

## Audit levels / 审计等级
- **0 — Off / 关闭：** no dedicated GWP audit records / 不写入独立 GWP 审计记录。
- **1 — Basic events / 基础事件：** integration install/uninstall, assembly discovery failures, compatibility/Harmony failures and route-check exceptions / 集成安装与卸载、程序集发现失败、兼容性或 Harmony 安装失败、路线检查异常。
- **2 — Military decision audit / 军事决策审计（默认）：** every GWP route decision, entry point, attacker, defender, target tile, allow/reject result, reason, minimum route cost, budget, origin count and world-war context / 记录每次 GWP 路线判定、入口方法、进攻方、防守方、目标地块、允许／拒绝结果、原因、最低路线成本、预算、进攻据点数量和世界大战状态。
- **3 — Detailed search trace / 详细搜索追踪：** Level 2 plus political tile context, evaluated edges and costs, settled tiles, target/depth-block results and native-search counters / 在等级 2 基础上增加地块政治状态、边评估及成本、已确定成本的地块、目标／敌方据点阻断结果和原生寻路计数器。

The existing **Log rejected route details (debug) / 记录被拒绝的路线详情（调试）** setting separately echoes rejected routes to Player.log. / 现有调试开关独立控制是否将被拒绝路线同步写入 Player.log。

## Performance and limits / 性能与限制
Audit records are queued in memory and written in batches by a background worker. The queue is capped at 16,384 records. When full, new records are dropped rather than blocking the game thread; a later record reports the dropped count. / 日志先进入内存队列，再由后台线程批量写入。队列上限为 16,384 条；队列满时丢弃新记录，不阻塞游戏主线程，并在后续记录中报告丢弃数量。

Level 3 can produce substantial output; use it only for focused investigations. / 等级 3 可能产生大量日志，只建议在针对性排查时开启。

The trace records the bounded native search frontier and evaluated edges. It does **not** reconstruct the exact final route polyline or predecessor chain because RimWorld's `FloodPathsWithCost` callback does not expose predecessor links. / 追踪记录的是受预算限制的原生搜索前沿及边评估结果。它**不会**还原最终路线折线或完整前驱链，因为 RimWorld 的 `FloodPathsWithCost` 回调不提供前驱节点信息。

## Record schema / 日志字段
Each record is tab-separated / 每条记录使用制表符分隔：

`utc, tick, level, event, entryPoint, action, attacker, defender, targetTile, allowed, reason, minimumCost, budget, originCount, worldWar, detail`

- `utc` UTC timestamp / UTC 时间
- `tick` RimWorld game tick / 游戏刻
- `level` audit level / 审计等级
- `event` event identifier / 事件标识
- `entryPoint` RimPacts entry method / RimPacts 入口方法
- `action` check type / 检查类型
- `attacker`, `defender` factions / 进攻方、守方阵营
- `targetTile` target world tile / 目标世界地块
- `allowed` decision / 是否允许
- `reason` reason code with English and Chinese label / 英文原因代码及中文说明
- `minimumCost` minimum movement cost / 最低移动成本
- `budget` configured movement budget / 配置的移动预算
- `originCount` eligible origin settlements / 有效出发据点数量
- `worldWar` world-war context / 是否处于世界大战状态
- `detail` additional trace data / 额外追踪数据

Changing the audit level does not change GWP route rules. / 更改审计等级不会改变 GWP 路线规则。
