# True Levels Performance 0.3.0

解压 TLPerf 到 Mods，加载在 Harmony 和 True Levels（3827919030）之后。从旧版 升级时退出游戏，替换旧 TLPerf 文件夹，不要同时加载两版。独立运行，不需要 MO 或 TLME。没有存档结构改动。请先用存档副本验证。

在选项 → Mod 设置 → True Levels Performance 调整。总开关与原三个单项默认开启，统计和日志默认关闭。沿用 0.1.0 的 reuseRegions 设置。总开关关闭保留各项选择，关闭单项后恢复原计算，Harmony 挂接仍在。每项挂接状态单独显示，版本不匹配的项目会停用。

- 区域复用只在同一次重建、同一网格的两遍连通计算间有效。异常也清空引用。
- 楼梯端点筛选只在候选剩余成本已经达到当前最小值时略过非负步行距离计算。保留原路线、门禁和重试。
- 电梯沿连续井道向下定位底座。仍须将底座建在最低层，断层处停止。不改变电力、人力或排队机制。
- 统计显示重建次数、平均耗时、复用次数、底座快速查询与端点比较次数。端点比较次数不等于跳过次数。重建计时从首次枚举到重建结束，不包括先前的脏区域生成。切换设置会清零。
- 日志仅控制 TLPerf 自身。仅开日志时输出加载和设置变化。再开启统计后，活动期间最多每 60 秒一条累计摘要。无活动不定时刷屏。

建议在同一副本中开统计，先关总开关，再每次只开一项。重复同样的拆墙、过门、跨层移动、地下室召梯及读档流程。检查挂接状态与 Player.log。没有重建时平均耗时无对比意义。若发生异常，关闭相应功能并重载测试副本。

## Verification

Install after Harmony and True Levels. Toggle region reuse, portal pruning and elevator lookup independently. The master switch preserves individual choices. Stats and throttled TLPerf logging are opt-in. Bottom station rules are unchanged. Replace the old folder before updating.

PowerShell 7 and .NET 8 SDK: run Source/Build.ps1 with -game, -tl and -h as needed. Run dotnet run --project Source/Tests. Local build against 1.7.5028. Standalone assertions cover snapshot lifetime, synthetic grids, 448 lift lookups, 5000 randomized cost comparisons and log gating. No live Harmony or TPS verification. Personal testing only.

## 0.3.0 试验功能 / Experimental switches

气体地形分段扫描和楼梯端点距离表均默认关闭，可分别启用。气体仍遍历地形引用，连续相同地形只分类一次。保留原更新频率、格子顺序和随机种子。发现无效格气体时回退，地形破碎或频繁回退时可能更慢。楼梯表首次使用分配约 1 MiB，仅缓存两轴差值均小于 512 的整数几何距离，关闭后表保留到进程结束。表不记录楼梯位置或通行权限。电梯底座仍在最低层。

统计面板依次显示气体检查、端点规划、寻路入口、楼板传热的调用次数与平均毫秒。寻路包含端点规划和快速返回，各计时有嵌套，不可相加。总开关仅控制优化。开启统计后在同一副本分轮对比每一项，首次预热后清零。日志只控制 TLPerf。游戏内挂接与耗时尚未验证。

Opt-in terrain run grouping and geometric distance table. Synthetic tests passed 16071 assertions. Grouping still reads every terrain reference. Fragmentation and table access may outweigh savings. Timers overlap. Live results pending.
