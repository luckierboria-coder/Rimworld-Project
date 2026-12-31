# 简体中文

RimWorld 1.7.5025 实验套件。三个 Mod 可独立使用，TL2AASB 是 Windows 离线工具。按需下载 [安装包](packages/)，逐个解压，按各自 README 配置。请先备份。未实机验收，未授予额外分发许可，第三方依赖另备。

Windows x64、.NET 10 SDK、.NET Framework 4.8。游戏根目录放置游戏引用，Mods/Harmony 和 Mods/3776015553 各提供 1.7/Assemblies。用 PowerShell 在本目录运行 `./build.ps1 -GameRoot "D:\Games\RimWorld" -Test`。生成 dist 下四包，运行两个独立探针。详见 [交接](HANDOFF.md)、[验证记录](PROGRESS.md)和[架构对照](AUDIT.md)。

# English

Experimental RimWorld 1.7.5025 suite. The three mods work independently. TL2AASB is a Windows offline utility. Download selected [packages](packages/), unpack separately and follow their READMEs. Back up first. No in-game acceptance or additional distribution license. Supply third-party dependencies separately.

Use Windows x64, .NET 10 SDK and .NET Framework 4.8. Provide game references at the game root and 1.7/Assemblies under Mods/Harmony and Mods/3776015553. Run `./build.ps1 -GameRoot "D:\Games\RimWorld" -Test` here in PowerShell to generate four archives in dist and execute two isolated probes. See [handoff](HANDOFF.md), [evidence](PROGRESS.md) and [architecture](AUDIT.md).
