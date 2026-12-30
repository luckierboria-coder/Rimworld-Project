# True Levels Extensions
[人力升降梯 / Hand lift](TLME/) · [性能优化 / Performance](TLPerf/) · [进度 / Status](PROGRESS.md)

两个独立补丁，按需安装。解压对应 ZIP 到 Mods，置于 Harmony 和 True Levels 之后。人力梯另需 Medieval Overhaul。请使用副本测试。
Install each ZIP independently in Mods after Harmony and True Levels. Only the lift requires Medieval Overhaul. Use a test save.

本地参考 1.7.5028，仓库 1.7.5025 基线未验证。用 PowerShell 7 运行各目录 Source/Build.ps1，传入 -game 游戏根目录、-tl 原模组目录、-h Harmony DLL 路径。运行 dotnet run --project 对应的 Source/Tests。
Local build against 1.7.5028. Repository baseline 1.7.5025 unverified. Use PowerShell 7 and .NET 8 SDK, pass -game, -tl and -h to Source/Build.ps1. Run dotnet run --project <mod>/Source/Tests.

个人测试，未授予再分发许可。依赖需自备。Personal testing only. No redistribution license granted. Supply dependencies separately.

[TLME-HandLift-RW17-0.1.0.zip](TLME-HandLift-RW17-0.1.0.zip) · [TLPerf-RW17-0.7.0.zip](TLPerf-RW17-0.7.0.zip)
2026-12-29 · TLME 0.1.1 · 安装前需另放黑边平台图到 TLME/Textures/深色橡木手摇升降台.png。未进游戏测试。Separate platform PNG required at that path before launch. Empty shaft unchanged. XML checked only.

2026-12-29 · [TLSU 0.1.0](TLSU/) · 独立地表导出工具，仅限已清空楼层。模拟双地图及 11 项拦截通过，未验证浏览器和实机。Offline surface export for evacuated maps. Synthetic two-map core and 11 rejection cases passed. UI and game untested.

2026-12-30 · TLME 0.1.2 · 人力梯反向入口，仅源码，四方向几何检查通过。Reverse manual entrances. Source only, uncompiled. Use separate BuildKit, not the 0.1.1 DLL.

2026-12-30 · [TLME 0.1.2 Full](TLME-HandLift-RW17-0.1.2-Full.zip) · [Actions #108](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/52753093061) 编译成功，已内置贴图。使用编译期接口声明，未实机验证。Built with compile-only contracts, art included. In-game verification pending.

2026-12-30 · [TLSU Trim 0.2.0](TLSU/TRIM.md) · 仅裁两端各一层。模拟测试通过，未实机验证。Trim both extremes on one map, retaining True Levels. Core tests passed, live validation pending.

[TLSU Trim 0.2.1](TLSU-Trim-RW17-0.2.1.zip) · NAF、Weathering、气体计数和压缩物体确认。真实存档转换核心回归通过，尚未实机验证。Core regression passed using a DOM adapter. Browser UI and game untested.
