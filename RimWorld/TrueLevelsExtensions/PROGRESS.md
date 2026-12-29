2026-12-29 · agent/codex/tlme-20261229 · [TLME 0.1.0](https://github.com/luckierboria-coder/Rimworld-Project/commit/5901d8c434a8af663a908a0ddb0a9039bdd9ca51) · TLPerf 0.1.0

本机 PowerShell 7、.NET SDK 8.0.428、RimWorld 1.7.5028 编译。两套 Source/Tests 通过，升降梯 9 项，性能 34 项。区域枚举有序结果一致，模拟七层 793800 格时访问次数从 1587600 降到 793800。尚无真实 TPS 数据。下一步在副本中验证挂接状态、楼梯、门禁与电梯存读档。安全卸载仍未实现。
Both builds passed locally. Nine lift checks and 34 region checks passed. The synthetic seven-layer grid required 793800 visits instead of 1587600 with identical enumeration order. Test Harmony activation, gates, stairs and lift save/load in game next. No live TPS evidence or uninstall implementation.

SHA256
- TLME 6B24B48FA2BE55FF5DB5D291746313B1C3AF28B357BA8EC55664C33FA2BBE584
- TLPerf 329F6EF5F5DD21F58B5F7BC94CC515CAA4A96FB49C5CA006697234E426EC7152