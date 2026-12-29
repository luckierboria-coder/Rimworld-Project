# Alpha 1 实际运行验收台账

## 冻结基线与状态（2026-12-14）
- 权威候选：0.1.0-alpha.1，源码 f9d36048b8a76e462505c585bfb9e054a29a5af1；第49节已批准归档。包 MFSF-Alpha1-RW17-f9d36048.zip，152588 bytes，40 ZIP entries，SHA-256 365ad1c353c70ae3187c6e88896581d7d0f2b3dc03b865534bacd333a874aa5f。
- CI 49216316593 completed/success，Artifact 16719102415。编译引用 RimRef 1.7.5028 / Harmony 3.0.0-rc.2；目标真实运行 RimWorld 1.7.9790 + MO。manifest runtime_tested=false。
- 本台账只记录运行证据和验收状态；根《开发路径.md》仍为唯一开发进度。当前没有用户提供的实测日志/存档结果，所有运行项目为未测试；本轮不修改已冻结的 DLL、配置、Def、贴图或打包流程。
- 状态枚举：未测试 / 通过 / 失败 / 阻塞 / 不适用。通过须对应具体候选、环境、用例与证据；不适用需理由。自动测试通过不等于游戏验收。

## 验收表
细节以 [ALPHA-TEST.md](../ALPHA-TEST.md) 为准。每个ID单独记录；艺术为独立验收项。
| ID | 测试内容 | 状态 | 证据编号 |
|---|---|---|---|
| A01 | 总开关关闭：启动、Def、Harmony、原版工作与战斗 | 未测试 | — |
| A02 | 仅核心感知：初始化、普通工作、探索存读档 | 未测试 | — |
| A03 | 迷雾与单位隐藏：地图范围、墙/屋顶、失联 | 未测试 | — |
| A03a | 指示与飘字过滤、原版事件与导航 | 未测试 | — |
| A04 | 潜行、NPC潜行、暴露、声音、近距离开关 | 未测试 | — |
| A05 | 目标筛选、攻击失联、搜索、idle及取消循环 | 未测试 | — |
| A06 | 袭击发现通知及原版信件回退 | 未测试 | — |
| A07 | 无实体巡逻点、路线、工作/征召、存读档 | 未测试 | — |
| A08 | 3×3瞭望塔中心驻守、轮班、原版LOS | 未测试 | — |
| A09 | 乌鸦塔MO食物、营养、补给与读档；逐塔原版“存储”页签食物筛选（ThingFilter 分类树/搜索/允许禁止/复制粘贴） | 未测试 | — |
| A10 | 设施穿透规则、报警、岩石/厚岩顶 | 未测试 | — |
| A11 | 同档A/B性能、TPS、P95/P99、最大值、GC | 未测试 | — |
| A12 | 备份档加入、清理卸载、重载及重新加入 | 未测试 | — |
| A13 | 盟友共享撤销、探索记忆、调度预算、设置提示 | 未测试 | — |
| ART | 独立RVTS正式贴图及游戏内对齐验收 | 未测试 | — |

## 首轮 T1：启动和基础功能
1. 关闭游戏，备份测试存档及 ModsConfig.xml，移除或替换旧 MFSF 文件夹（不要并存相同 packageId 的旧版本）；使用独立测试档。若旧测试档有1×1瞭望塔，按旧版先拆除旧塔及其蓝图/框架并另存。
2. 解压冻结候选到 Mods，确认 About/About.xml、LoadFolders.xml、1.7/Assemblies/MedievalStealth.dll 和 BUILD-MANIFEST.json；核对 source_commit。
3. 第一轮尽量使用原版+DLC+实际必要框架+MFSF；第二轮使用实际MO配置。不要假定 MO 与其它 Mod 已兼容。关闭 MFSF 总开关进入地图，观察正常工作、征召与原版迷雾；在设置常规区手动输出“运行时接口诊断”。记录 A01，若持续红字或加载失败则停止、保留错误证据。
4. A01 无阻塞后只启用总开关（其他实验功能保持关闭），读取独立测试档，观察正常工作、探索及保存重载；记录 A02。默认工作巡逻开但不创建路线，避免混入额外任务。
5. 仅在 A01/A02 确认后开始 A03 等功能测试。遇到问题一次只变更一个开关/Mod，使用同档复现；不为掩盖问题关闭日志或延长租约。

## 证据记录模板（每次运行一条）
- 证据编号、日期、候选 SHA、游戏完整版本、DLC、Harmony/Waylith 等实际运行框架版本、MO及完整加载顺序（私下提供）。
- 用例 ID、启用的设置、地图尺寸、单位数量、速度、复现步骤、预期/实际、状态、是否可重复、涉及日志行或截图。
- A01/A02 附 Player.log 中相关启动、错误和 [MFSF] runtime integration audit 段；如缺失说明原因。not observed 不是自动失败，须核对可选 hook 的实际需求。
- A11/A13 附同档同速度同加载顺序对照：无 MFSF、安装但关闭、核心、逐项实验、预期完整配置。热身后每轮固定时长（建议120秒，至少3次），记录 TPS、全局 Tick/帧耗时、MFSF MapTick P95/P99/max、GC、MaskBuilds、MaskWorkUnits、MaskBuildDeferrals、OpacityContactDeferrals、候选及见证查询计数、任务取消/idle。参见 [性能协议](M7-performance-test.md)。嵌套计时不可相加，不设未经用户确认的硬性能阈值。
- 原始日志、ModsConfig.xml、存档、截图等仅在授权的私有渠道交付，不提交公共仓库。此台账只存去识别摘要与可公开的构建/测试标识；不得发布第三方受限素材。

## 修复与发布门槛
优先修复加载/存档损坏、持续红字、Pawn idle/任务循环、错误可见性/攻击，再处理性能尖峰及美术。每项修复从冻结候选或其后明确认可的提交进行最小变更，保留失败证据和回归用例。实际游戏验收通过前不标记稳定版、不宣称 TPS 提升。用户提供 A01/A02 结果是下一步运行验收的依赖；不虚构游戏测试。

---

# Alpha 1 runtime acceptance register

## Frozen baseline and status (2026-12-14)
- Authoritative candidate: 0.1.0-alpha.1, source f9d36048b8a76e462505c585bfb9e054a29a5af1; approved Section 49 archived. Package MFSF-Alpha1-RW17-f9d36048.zip, 152588 bytes, 40 ZIP entries, SHA-256 365ad1c353c70ae3187c6e88896581d7d0f2b3dc03b865534bacd333a874aa5f.
- CI 49216316593 completed/success, Artifact 16719102415. Compile references RimRef 1.7.5028 / Harmony 3.0.0-rc.2; intended actual runtime RimWorld 1.7.9790 + MO. Manifest runtime_tested=false.
- This register records runtime evidence and acceptance only; root 开发路径.md remains the sole development progress record. No user runtime logs/save results have been supplied; all runtime items are not tested. This step does not change the frozen DLL, settings, Defs, sprites or packaging workflow.
- Statuses: Not tested / Pass / Fail / Blocked / Not applicable. Pass requires candidate, environment, case and evidence; not applicable requires a reason. Automated tests are not game acceptance.

## Acceptance matrix
See [ALPHA-TEST.md](../ALPHA-TEST.md) for details. Record each ID independently; art is a separate acceptance item.
| ID | Test | Status | Evidence ID |
|---|---|---|---|
| A01 | Master off: startup, Defs, Harmony, native work/combat | Not tested | — |
| A02 | Core only: initialization, native work, exploration save/load | Not tested | — |
| A03 | Fog and Pawn concealment: scopes, walls/roofs, lost contact | Not tested | — |
| A03a | Marker/damage text filtering, native events and navigation | Not tested | — |
| A04 | Sneak, NPC sneak, exposure, hearing, close detection switch | Not tested | — |
| A05 | Target filtering, attack lease, search, idle and cancellation loops | Not tested | — |
| A06 | Discovery-gated raid notice and native fallback | Not tested | — |
| A07 | Nonphysical patrol markers, routes, work/draft, save/load | Not tested | — |
| A08 | 3×3 lookout center staffing, shifts, native LOS | Not tested | — |
| A09 | Watchcrow MO foods, nutrition, refill and reload; per-tower vanilla Storage tab food filter (ThingFilter tree/search/allow-forbid/copy-paste) | Not tested | — |
| A10 | Facility penetration, alarms, natural rock/thick roofs | Not tested | — |
| A11 | Same-save A/B, TPS, P95/P99, max, GC | Not tested | — |
| A12 | Backed-up save addition, cleanup/removal, reload and re-add | Not tested | — |
| A13 | Allied revocation, exploration memory, scheduling budgets, warnings | Not tested | — |
| ART | Separate RVTS final sprites and in-game alignment | Not tested | — |

## First T1 round: startup and basic behavior
1. Close the game, back up test saves and ModsConfig.xml, remove or replace the older MFSF folder (do not keep duplicate packageIds); use an independent test save. If a test save contains old 1×1 lookouts, first dismantle them and their blueprints/frames in the old version and save separately.
2. Extract the frozen candidate into Mods, verify About/About.xml, LoadFolders.xml, 1.7/Assemblies/MedievalStealth.dll and BUILD-MANIFEST.json; check source_commit.
3. First use native game + DLC + actual required frameworks + MFSF where possible; then the actual MO setup. Do not assume compatibility. Enter a map with the MFSF master switch off, observe normal work, drafting and native fog; manually output the runtime integration audit in General settings. Record A01. Stop and preserve error evidence on persistent errors or load failures.
4. If A01 has no blocker, enable only the master switch (leave other experimental features off), load the independent test save, observe ordinary work, exploration, save/reload; record A02. Work patrol defaults on but do not create a route to avoid extra jobs.
5. Start A03 and later functional tests only after confirming A01/A02. Change one switch/mod at a time and reproduce using the same save. Do not hide failures by disabling logs or extending leases.

## Evidence template (one entry per run)
- Evidence ID, date, candidate SHA, full game build, DLC, actual Harmony/Waylith/framework versions, MO and complete load order (provided privately).
- Case ID, enabled settings, map dimensions, Pawn count, speed, steps, expected/observed result, status, reproducibility, relevant log lines or screenshots.
- For A01/A02 include relevant Player.log startup/errors and [MFSF] runtime integration audit; explain missing evidence. Not observed is not automatically a failure; check the actual need for optional hooks.
- For A11/A13 include same-save, same-speed, same-load-order comparisons: no MFSF, installed but off, core, individual experiments and intended full configuration. Warm up, then use a fixed interval (suggested 120 seconds, at least three repetitions). Record TPS, global tick/frame time, MFSF MapTick P95/P99/max, GC, MaskBuilds, MaskWorkUnits, MaskBuildDeferrals, OpacityContactDeferrals, candidate/witness query counters and job cancellation/idle. See [performance protocol](M7-performance-test.md). Nested timings are not additive; no hard performance threshold without user approval.
- Raw logs, ModsConfig.xml, saves and screenshots are delivered only through authorized private channels, not committed publicly. Store only de-identified summaries and publishable build/test identifiers here; never publish restricted third-party assets.

## Fix and release gates
Prioritize loading/save corruption, persistent errors, Pawn idle/job loops and incorrect visibility/attacks, then performance spikes and art. Make minimal fixes from the frozen candidate or an explicitly accepted successor, retaining failure evidence and regressions. Do not mark stable or claim TPS improvements before actual game acceptance. User-provided A01/A02 results are the dependency for the next runtime acceptance step; never invent gameplay tests.
