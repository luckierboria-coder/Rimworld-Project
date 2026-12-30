2026-12-29 · TLME 0.1.0 · 免电人力梯，复用原贴图。Hand lift with original textures.

2026-12-29 · TLPerf 0.1.0 · 单次重建复用、开关与统计。Scoped region reuse, toggle and counters.

2026-12-29 · TLPerf 0.2.0 · 独立开关、端点筛选、电梯查询和可选限频日志。Independent switches, endpoint pruning, lift lookups and optional throttled logs.

2026-12-29 · TLPerf 0.3.0 · 分段气体扫描、楼梯距离表和分项耗时。Opt-in terrain runs and stair geometry cache with separate timing counters.

2026-12-29 · TLPerf 0.4.0 · 增量区域索引及逐次对照。Incremental region index and verification mode.

2026-12-29 · TLPerf 0.5.0 · 楼板传热坐标及空闲升降梯优化。Floor projection and idle lift checks.

2026-12-29 · TLPerf 0.6.0 · 跨层请求分批和队列统计。Cross-level batching and queue metrics.

2026-12-29 · TLPerf 0.7.0 · 下层渲染与快照回收。Lower-level rendering and snapshot release.
2026-12-29 · TLME 0.1.1 · 安装前需另放黑边平台图到 TLME/Textures/深色橡木手摇升降台.png。未进游戏测试。Separate platform PNG required at that path before launch. Empty shaft unchanged. XML checked only.

2026-12-29 · [TLSU 0.1.0](TLSU/) · 独立地表导出工具，仅限已清空楼层。模拟双地图及 11 项拦截通过，未验证浏览器和实机。Offline surface export for evacuated maps. Synthetic two-map core and 11 rejection cases passed. UI and game untested.

2026-12-30 · TLME 0.1.2 · 人力梯反向入口，仅源码，四方向几何检查通过。Reverse manual entrances. Source only, uncompiled. Use separate BuildKit, not the 0.1.1 DLL.

2026-12-30 · [TLME 0.1.2 Full](TLME-HandLift-RW17-0.1.2-Full.zip) · [Actions #108](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/52753093061) 编译成功，已内置贴图。使用编译期接口声明，未实机验证。Built with compile-only contracts, art included. In-game verification pending.

2026-12-30 · [TLSU Trim 0.2.0](TLSU/TRIM.md) · 仅裁两端各一层。模拟测试通过，未实机验证。Trim both extremes on one map, retaining True Levels. Core tests passed, live validation pending.

[TLSU Trim 0.2.1](TLSU-Trim-RW17-0.2.1.zip) · NAF、Weathering、气体计数和压缩物体确认。真实存档转换核心回归通过，尚未实机验证。Core regression passed using a DOM adapter. Browser UI and game untested.
