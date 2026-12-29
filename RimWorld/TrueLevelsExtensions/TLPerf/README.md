# True Levels Performance 0.7.0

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

## 0.4.0 增量区域索引 / Incremental region index

默认关闭。先在存档副本开启增量区域索引、每次对照原扫描、采集性能统计，保留重建时复用区域列表。拆建墙体、门、楼梯，尝试跨层寻路。校验计数增长且停用为零表示这些重建的顺序一致。逐次对照总是返回原版枚举，含额外校验开销，不能用于衡量提速。

关闭逐次对照后，首次全量建索引，后续移除无效区域，按新区域首格合并排序，每32次索引更新完整校验一次。两套连通关系仍由原模组计算。按地图隔离，设置变更清空。缺失生成通知可能在两次校验之间导致短暂错误，检测到不一致自动回退并停用该地图索引，切换设置会重建。遇到异常请关闭本项后重读副本。未实测其他 Mod 的区域变更和实际 TPS。不开统计也执行定期校验。

Opt in on a copy. Use verify-every-pass for correctness, then disable verification mode for timing. Normal mode rechecks every 32 updates. A missed region event can affect results between checks. 20078 isolated assertions passed, including 2000 randomized edit batches. No live validation.

## 0.5.0 楼板与空闲升降梯 / Floor projection and idle lifts

两个新选项默认关闭。楼板传热只在一次房间配对中复用同一楼层的向上坐标偏移，不缓存温度或房间，不改变交换间隔。空闲梯只在没有呼叫时复用成功的井道连通检查，最长 60 Tick。轿厢换层、升降梯或井道生成和移除、切换设置都会失效。非标准改动若绕过生成与移除通知，可能有不到 60 Tick 延迟。电力、停靠、入口可达性和最底层底座规则保持原样。查看独立挂接状态与命中次数。测试副本中分别检查拆建楼板、门、空梯高层停靠、井道拆除、召梯及读档。统计开关独立，复用数不代表耗时改善。

Both additions opt in. Projection reuse lasts one pairing pass. Valid idle shaft checks expire after 60 ticks or on structure changes. 24147 isolated assertions passed. No in-game timing or Harmony activation verification.

## 0.6.0 跨层固定格请求分批 / Cross-level request batching

实验功能，默认关闭。退出后替换旧版 TLPerf，使用存档副本。先检查设置中已挂接，再开启分批及统计。每张地图每游戏 Tick 的限额 1–64，默认 12。仅处理有当前任务、起点为自身位置、目标为固定格且跨楼层的普通异步请求。追击 Thing、定制网格和同步 FindPathNow 保持原样。不会拆分单次寻路，不启动后台线程。

等待期间按顺序处理，取消或已完成的请求跳过，任务、起点或地图失效时对仍属原请求的对象返回无路径。关闭功能在下次寻路更新时排空，可能瞬时增加负载。队列按寻路器隔离，不写入存档。统计中的峰值是等待队列长度。队列过长时提高限额或关闭功能。切换设置清零统计，不丢弃待处理请求。

请对照测试同层移动、200 人跨层集结、途中取消和改令、拆楼梯、存读档、关闭分批后继续行走。真实游戏内的补丁顺序、请求生命周期和其他寻路 Mod 的影响尚未验证。若 Pawn 停滞，关闭后重读原测试副本。

Experimental, disabled by default. Ordinary queued cross-level cell requests only. No worker threads. Standalone burst simulation: 200 simultaneous requests at 12 per map tick dispatched in 17 batches, final delay 16 ticks. 24457 isolated assertions passed. Live timings and integration pending.

## 0.7.0 下层渲染和快照 / Lower-floor rendering and snapshots

退出后替换旧 TLPerf，两个开关默认关闭。下层画面重绘间隔 2–12 帧，初值 6，取与原设置中的较大值。沿用原模组的镜头、楼层、分辨率及地图变化判断。仅作用于启用了绘制下层的场景。静止时下层人物和弹道显示可能不够流畅，战斗中建议降低间隔或关闭。

闲置下层快照仅在原模组执行 Disable 时检查，每 60 渲染帧最多一次。跳过当前使用的层、主画面和活动渲染目标。至少 600 帧未使用的附加快照才会被回收，需要时由上游重建。累计容量按 ARGB32 像素估算，不能代表实测显存。不会缩减地图或改动存档。开启统计可看复用和回收次数。需实测切层、缩放、分辨率变化、多层战斗与回收后重新进入高层。异常时关闭并重启。

Opt-in lower-view redraw interval and idle snapshot collection. No map resizing. Independent tests include cadence, timeout, rollover and active texture exclusions. No in-game graphics, VRAM or timing validation.
