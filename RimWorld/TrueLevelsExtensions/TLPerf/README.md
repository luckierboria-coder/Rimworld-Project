# True Levels Performance 0.1.0 · 区域枚举优化

单独安装。解压 TLPerf 到 Mods，放在 Harmony 和 True Levels（3827919030）之后。不需要升降梯或 MO。不修改存档格式。仅在测试存档上验证后再用于主档。

打开 Mod 设置 → True Levels Performance。默认开启，可关闭复用来做对照。界面显示挂接状态、重建次数、复用次数和计时。反复加载相同副本，在有楼梯的地图上拆建墙体后触发寻路，对比两组相同事件下的平均重建时间。清零统计后重做。检查 Pawn 通行、门禁、栅栏、跨楼层及存读档。重建为零时没有可比数据。关闭优化仍有统计开销。

True Levels 依次建立普通连通图及门和栅栏分隔的连通图。保留两次 Flood 的原有算法，只对同一次 EnsureIslands 内同一 RegionGrid 的第二次 AllRegions 调用复用有序区域列表。缓存在线程内隔离，返回或异常时清空引用。换地图、嵌套、第三次访问都回退。若上游签名或调用数量不符，停用并记录日志。没有异步寻路、跨 Tick 路线缓存或地图缩容。

Local compile: RimWorld 1.7.5028, TrueLevels.dll SHA256 D9083A7C8A1B4F480BD5823CB49FE01BB9C923B9209C984EE30EDA55EC3B259D. Build with PowerShell 7 and .NET 8 SDK via Source/Build.ps1. Run dotnet run --project Source/Tests. Install after Harmony and True Levels. Toggle reuse and compare rebuild timings in Mod Settings. Measured interval starts at the first enumeration and excludes earlier dirty-region generation.

34 项独立断言通过。模拟网格 90,000 / 207,300 / 441,900 / 793,800 格，两遍区域序列相同，扫描格数减半。仅是遍历次数，不代表整帧、TPS 或重建耗时的提升幅度。未做游戏内验证。
34 isolated assertions passed on synthetic data. No in-game benchmark yet. Personal test build.
