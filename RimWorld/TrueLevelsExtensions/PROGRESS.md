2026-12-29 · agent/codex/tlme-20261229 · [TLME 0.1.0](https://github.com/luckierboria-coder/Rimworld-Project/commit/5901d8c434a8af663a908a0ddb0a9039bdd9ca51) · TLPerf 0.1.0

本机 PowerShell 7、.NET SDK 8.0.428、RimWorld 1.7.5028 编译。两套 Source/Tests 通过，升降梯 9 项，性能 34 项。区域枚举有序结果一致，模拟七层 793800 格时访问次数从 1587600 降到 793800。尚无真实 TPS 数据。下一步在副本中验证挂接状态、楼梯、门禁与电梯存读档。安全卸载仍未实现。
Both builds passed locally. Nine lift checks and 34 region checks passed. The synthetic seven-layer grid required 793800 visits instead of 1587600 with identical enumeration order. Test Harmony activation, gates, stairs and lift save/load in game next. No live TPS evidence or uninstall implementation.

SHA256
- TLME 6B24B48FA2BE55FF5DB5D291746313B1C3AF28B357BA8EC55664C33FA2BBE584
- TLPerf 329F6EF5F5DD21F58B5F7BC94CC515CAA4A96FB49C5CA006697234E426EC7152

2026-12-29 · [PR #100](https://github.com/luckierboria-coder/Rimworld-Project/pull/100) · TLPerf 0.2.0 · 基于 e73d516。保留原底座位置规则。开关与日志说明见 TLPerf/README.md。1.7.5028 编译通过，5943 项独立断言及 9 项升降梯回归通过。模拟 448 次底座查找探测次数 1538 → 769，5000 组端点成本对照中距离计算 140000 → 22721。未验证实际挂接和 TPS。
Local 1.7.5028 build passed. 5943 synthetic assertions and nine lift checks passed. Next: verify all three hooks, compare settings on a live test save. Baseline 1.7.5025 and in-game performance unverified.
- TLPerf 0.2.0 SHA256 894079ED4269C0627A70163E854E3558710A8091077C4322754D95C48D1974DF

2026-12-29 · PR #100 · TLPerf 0.3.0 · 1.7.5028 编译通过。16071 项模拟断言通过。两个新选项默认关闭，下一步在游戏内测量挂接状态与耗时。Local build and synthetic checks passed. Live hooks and timings pending. No change to lift placement or save handling.
SHA256 CE40FA5DC6207230E5B73773D43489C8C1B121BF68330B8B9F203D2371019CB7

2026-12-29 · PR #100 · TLPerf 0.4.0 · 1.7.5028 编译通过。20078 项独立断言通过，包含 2000 轮随机区域编辑。先用副本逐次对照，再测性能。Opt-in ordered region maintenance with full reference checks. Live validation pending. Missed notifications may affect results between checks.
SHA256 E262EFCD95C55D454474D623B54EAA3A3E05FB83CED1BCB53C160875E9BA5C1F

2026-12-29 · PR #100 · TLPerf 0.5.0 · 1.7.5028 编译通过，24147 项独立断言通过。楼板坐标及空闲梯优化默认关闭。需实机验证挂接与性能。Opt-in projection reuse and idle shaft checks. Live testing pending.
SHA256 3BEE17BE890C88726ABC63906B7E9480180C78448B1B0DC674ADEDEC64524177

2026-12-29 · PR #100 · TLPerf 0.6.0 · 1.7.5028 编译通过，24457 项独立断言通过。固定格跨层请求分批默认关闭，限额 12。实机验证取消、排队与存读档待做。Opt-in cell request budgeting. 200 synthetic requests dispatched over 17 ticks. Runtime verification pending.
SHA256 1722AE2D19CBB0747D363D16EEBF8B596BE7C02E31B75BD720F7F6413A0B8367

2026-12-29 · PR #100 · TLPerf 0.7.0 · 1.7.5028 编译通过，25202 项独立断言通过。下层刷新与快照回收默认关闭，待实机验证。Opt-in lower view caching and idle snapshot release. Live graphics validation pending.
SHA256 9EAB9572AC7646D49958B7D300F0CE9FC05A2346F43B98B9F4C2E5D4F49B17CE
2026-12-29 · TLME 0.1.1 · 安装前需另放黑边平台图到 TLME/Textures/深色橡木手摇升降台.png。未进游戏测试。Separate platform PNG required at that path before launch. Empty shaft unchanged. XML checked only.

2026-12-29 · [TLSU 0.1.0](TLSU/) · 独立地表导出工具，仅限已清空楼层。模拟双地图及 11 项拦截通过，未验证浏览器和实机。Offline surface export for evacuated maps. Synthetic two-map core and 11 rejection cases passed. UI and game untested.

2026-12-30 · TLME 0.1.2 · 人力梯反向入口，仅源码，四方向几何检查通过。Reverse manual entrances. Source only, uncompiled. Use separate BuildKit, not the 0.1.1 DLL.

2026-12-30 · [TLME 0.1.2 Full](TLME-HandLift-RW17-0.1.2-Full.zip) · [Actions #108](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/52753093061) 编译成功，已内置贴图。使用编译期接口声明，未实机验证。Built with compile-only contracts, art included. In-game verification pending.

2026-12-30 · [TLSU Trim 0.2.0](TLSU/TRIM.md) · 仅裁两端各一层。模拟测试通过，未实机验证。Trim both extremes on one map, retaining True Levels. Core tests passed, live validation pending.

[TLSU Trim 0.2.1](TLSU-Trim-RW17-0.2.1.zip) · NAF、Weathering、气体计数和压缩物体确认。真实存档转换核心回归通过，尚未实机验证。Core regression passed using a DOM adapter. Browser UI and game untested.
