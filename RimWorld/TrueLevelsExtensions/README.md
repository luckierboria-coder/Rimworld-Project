# True Levels Extensions
[人力升降梯 / Hand lift](TLME/) · [区域扫描优化 / Region scan](TLPerf/) · [进度 / Status](PROGRESS.md)

两个独立补丁，按需安装。解压对应 ZIP 到 Mods，置于 Harmony 和 True Levels 之后。人力梯另需 Medieval Overhaul。请使用副本测试。
Install each ZIP independently in Mods after Harmony and True Levels. Only the lift requires Medieval Overhaul. Use a test save.

本地参考 1.7.5028，仓库 1.7.5025 基线未验证。用 PowerShell 7 运行各目录 Source/Build.ps1，传入 -game 游戏根目录、-tl 原模组目录、-h Harmony DLL 路径。运行 dotnet run --project 对应的 Source/Tests。
Local build against 1.7.5028. Repository baseline 1.7.5025 unverified. Use PowerShell 7 and .NET 8 SDK, pass -game, -tl and -h to Source/Build.ps1. Run dotnet run --project <mod>/Source/Tests.

个人测试，未授予再分发许可。依赖需自备。Personal testing only. No redistribution license granted. Supply dependencies separately.

[TLME-HandLift-RW17-0.1.0.zip](TLME-HandLift-RW17-0.1.0.zip) · [TLPerf-RW17-0.1.0.zip](TLPerf-RW17-0.1.0.zip)