# 开发进度 / Development Progress

## 当前状态 / Current Status

**中文**
- 日期：2026-12-29。
- 权威目录：`RimWorld/TrueLevelsExtensions/`；来源 PR #100，当前整理基线为 `main`。
- TLME 0.1.0 与 TLPerf 0.1.0 已在本机 PowerShell 7、.NET SDK 8.0.428、RimWorld 1.7.5028 环境编译；两套 Source/Tests 通过。升降梯测试 9 项，性能/区域扫描测试 34 项。
- 区域枚举保持有序结果一致；七层、793800 格的合成场景中，访问次数由 1,587,600 降至 793,800。此数据为合成测试，不代表真实 TPS 或游戏内性能。
- TLPerf 0.2.0–0.7.0 后续版本均记录了本机 1.7.5028 编译和合成断言结果，具体里程碑见下方。多个优化选项默认关闭，须逐项在副本存档中验证后再启用。
- 尚未完成：游戏内挂接、楼梯/门禁交互、电梯存读档、取消与排队行为、真实 TPS/耗时对照；安全卸载功能尚未实现。RimWorld 1.7.5025 兼容性也未验证。
- 下一步：在存档副本中逐项验证 Harmony 挂接、楼梯与门禁、电梯存读档、请求取消/排队及性能开关；记录实机日志与测量数据。不得将本机编译或合成测试表述为游戏内验收。

**English**
- Date: 2026-12-29.
- Authoritative path: `RimWorld/TrueLevelsExtensions/`; source PR #100, with the current organization baseline on `main`.
- TLME 0.1.0 and TLPerf 0.1.0 were built locally with PowerShell 7, .NET SDK 8.0.428 and RimWorld 1.7.5028. Both Source/Tests suites passed: nine lift checks and 34 performance/region-scan checks.
- Ordered region enumeration produced identical results. In a synthetic seven-level, 793,800-cell scenario, visits decreased from 1,587,600 to 793,800. This is synthetic-test evidence, not measured in-game TPS or runtime performance.
- Subsequent TLPerf versions 0.2.0–0.7.0 record local RimWorld 1.7.5028 builds and synthetic assertion results in the milestones below. Several optimization options remain disabled by default and must be validated individually in a copied save before being enabled.
- Not yet completed: in-game hook activation, stair/gate interactions, lift save/load, request cancellation and queue behavior, and real TPS/timing comparisons. Safe uninstall is not implemented. Compatibility with RimWorld 1.7.5025 is also unverified.
- Next: validate Harmony hooks, stairs and gates, lift save/load, request cancellation/queues, and performance toggles one at a time in a copied save. Record in-game logs and measurements. Local compilation and synthetic tests must not be described as in-game acceptance.

## 版本里程碑 / Version Milestones

### TLME 0.1.0 + TLPerf 0.1.0

**中文**
- 本机两套构建与测试通过；升降梯 9 项、性能/区域扫描 34 项。
- 七层合成区域枚举保持结果顺序一致，访问次数由 1,587,600 降至 793,800。
- 尚无真实 TPS 数据；挂接状态、楼梯、门禁及电梯存读档待游戏内验证；安全卸载未实现。
- TLME SHA-256：`6B24B48FA2BE55FF5DB5D291746313B1C3AF28B357BA8EC55664C33FA2BBE584`。
- TLPerf SHA-256：`329F6EF5F5DD21F58B5F7BC94CC515CAA4A96FB49C5CA006697234E426EC7152`。

**English**
- Both local builds and test suites passed: nine lift checks and 34 performance/region-scan checks.
- The synthetic seven-level region enumeration preserved result order while reducing visits from 1,587,600 to 793,800.
- No real TPS data is available. Hook activation, stairs, gates and lift save/load require in-game validation. Safe uninstall is not implemented.
- TLME SHA-256: `6B24B48FA2BE55FF5DB5D291746313B1C3AF28B357BA8EC55664C33FA2BBE584`.
- TLPerf SHA-256: `329F6EF5F5DD21F58B5F7BC94CC515CAA4A96FB49C5CA006697234E426EC7152`.

### TLPerf 0.2.0 — PR #100

**中文**
- 基于提交 `e73d516`，保留原底座位置规则；开关与日志说明见 `TLPerf/README.md`。
- RimWorld 1.7.5028 本机编译通过；5,943 项独立断言及 9 项升降梯回归通过。
- 448 次模拟底座查找的探测次数由 1,538 降至 769；5,000 组端点成本对照中，距离计算由 140,000 降至 22,721。
- 实际挂接与 TPS 尚未验证。
- SHA-256：`894079ED4269C0627A70163E854E3558710A8091077C4322754D95C48D1974DF`。

**English**
- Based on commit `e73d516`; the original lift-base placement rule is preserved. Toggle and logging details are documented in `TLPerf/README.md`.
- Local RimWorld 1.7.5028 compilation passed, along with 5,943 independent assertions and nine lift regression checks.
- In 448 simulated lift-base lookups, probes decreased from 1,538 to 769. Across 5,000 endpoint-cost comparisons, distance calculations decreased from 140,000 to 22,721.
- Actual hook activation and TPS remain unverified.
- SHA-256: `894079ED4269C0627A70163E854E3558710A8091077C4322754D95C48D1974DF`.

### TLPerf 0.3.0 — PR #100

**中文**
- RimWorld 1.7.5028 本机编译通过，16,071 项模拟断言通过。
- 两个新增选项默认关闭；游戏内挂接状态与耗时测量待验证。
- 未修改升降梯放置或存档处理。
- SHA-256：`CE40FA5DC6207230E5B73773D43489C8C1B121BF68330B8B9F203D2371019CB7`。

**English**
- Local RimWorld 1.7.5028 compilation passed, with 16,071 synthetic assertions.
- Two new options are disabled by default. In-game hook activation and timing measurements remain pending.
- Lift placement and save handling were not changed.
- SHA-256: `CE40FA5DC6207230E5B73773D43489C8C1B121BF68330B8B9F203D2371019CB7`.

### TLPerf 0.4.0 — PR #100

**中文**
- RimWorld 1.7.5028 本机编译通过，20,078 项独立断言通过，包含 2,000 轮随机区域编辑。
- 引入可选的有序区域维护与完整参考检查；需先在存档副本中逐次对照。
- 可能漏掉两次检查之间的通知，实际运行效果待验证。
- SHA-256：`E262EFCD95C55D454474D623B54EAA3A3E05FB83CED1BCB53C160875E9BA5C1F`。

**English**
- Local RimWorld 1.7.5028 compilation passed, with 20,078 independent assertions, including 2,000 randomized region-edit rounds.
- Optional ordered region maintenance and full reference checks were introduced. Compare each result in a copied save before enabling it.
- Notifications may be missed between checks; actual runtime behavior remains unverified.
- SHA-256: `E262EFCD95C55D454474D623B54EAA3A3E05FB83CED1BCB53C160875E9BA5C1F`.

### TLPerf 0.5.0 — PR #100

**中文**
- RimWorld 1.7.5028 本机编译通过，24,147 项独立断言通过。
- 楼板坐标复用及空闲梯井检查优化均默认关闭；挂接与性能须实机验证。
- SHA-256：`3BEE17BE890C88726ABC63906B7E9480180C78448B1B0DC674ADEDEC64524177`。

**English**
- Local RimWorld 1.7.5028 compilation passed, with 24,147 independent assertions.
- Floor-coordinate reuse and idle-shaft checks are disabled by default. Hook behavior and performance require in-game validation.
- SHA-256: `3BEE17BE890C88726ABC63906B7E9480180C78448B1B0DC674ADEDEC64524177`.

### TLPerf 0.6.0 — PR #100

**中文**
- RimWorld 1.7.5028 本机编译通过，24,457 项独立断言通过。
- 固定格跨层请求分批默认关闭，单批限额为 12；200 个合成请求在 17 个 tick 内派发。
- 取消、排队及存读档行为待游戏内验证。
- SHA-256：`1722AE2D19CBB0747D363D16EEBF8B596BE7C02E31B75BD720F7F6413A0B8367`。

**English**
- Local RimWorld 1.7.5028 compilation passed, with 24,457 independent assertions.
- Fixed-cell cross-level request budgeting is disabled by default, with a batch limit of 12. A synthetic workload dispatched 200 requests over 17 ticks.
- Cancellation, queueing and save/load behavior require in-game validation.
- SHA-256: `1722AE2D19CBB0747D363D16EEBF8B596BE7C02E31B75BD720F7F6413A0B8367`.

### TLPerf 0.7.0 — PR #100

**中文**
- RimWorld 1.7.5028 本机编译通过，25,202 项独立断言通过。
- 下层视图缓存与空闲快照释放均默认关闭，等待游戏内图形与运行验证。
- SHA-256：`9EAB9572AC7646D49958B7D300F0CE9FC05A2346F43B98B9F4C2E5D4F49B17CE`。

**English**
- Local RimWorld 1.7.5028 compilation passed, with 25,202 independent assertions.
- Lower-view caching and idle snapshot release are disabled by default, pending in-game graphics and runtime validation.
- SHA-256: `9EAB9572AC7646D49958B7D300F0CE9FC05A2346F43B98B9F4C2E5D4F49B17CE`.
