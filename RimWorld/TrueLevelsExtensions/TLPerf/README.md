# True Levels Performance 0.2.0

解压 TLPerf 到 Mods，加载在 Harmony 和 True Levels（3827919030）之后。从 0.1.0 升级时退出游戏，替换旧 TLPerf 文件夹，不要同时加载两版。独立运行，不需要 MO 或 TLME。没有存档结构改动。请先用存档副本验证。

在选项 → Mod 设置 → True Levels Performance 调整。总开关与三个单项默认开启，统计和日志默认关闭。沿用 0.1.0 的 reuseRegions 设置。总开关关闭保留各项选择，关闭单项后恢复原计算，Harmony 挂接仍在。每项挂接状态单独显示，版本不匹配的项目会停用。

- 区域复用只在同一次重建、同一网格的两遍连通计算间有效。异常也清空引用。
- 楼梯端点筛选只在候选剩余成本已经达到当前最小值时略过非负步行距离计算。保留原路线、门禁和重试。
- 电梯沿连续井道向下定位底座。仍须将底座建在最低层，断层处停止。不改变电力、人力或排队机制。
- 统计显示重建次数、平均耗时、复用次数、底座快速查询与端点比较次数。端点比较次数不等于跳过次数。重建计时从首次枚举到重建结束，不包括先前的脏区域生成。切换设置会清零。
- 日志仅控制 TLPerf 自身。仅开日志时输出加载和设置变化。再开启统计后，活动期间最多每 60 秒一条累计摘要。无活动不定时刷屏。

建议在同一副本中开统计，先关总开关，再每次只开一项。重复同样的拆墙、过门、跨层移动、地下室召梯及读档流程。检查挂接状态与 Player.log。没有重建时平均耗时无对比意义。若发生异常，关闭相应功能并重载测试副本。

## Verification

Install after Harmony and True Levels. Toggle region reuse, portal pruning and elevator lookup independently. The master switch preserves individual choices. Stats and throttled TLPerf logging are opt-in. Bottom station rules are unchanged. Replace the old folder before updating.

PowerShell 7 and .NET 8 SDK: run Source/Build.ps1 with -game, -tl and -h as needed. Run dotnet run --project Source/Tests. Local build against 1.7.5028. Standalone assertions cover snapshot lifetime, synthetic grids, 448 lift lookups, 5000 randomized cost comparisons and log gating. No live Harmony or TPS verification. Personal testing only.
