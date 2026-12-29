# 玩法测试包说明 / Gameplay test package

## 中文

**仅供开发测试，不是正式发布版。** 当前候选为 HorseCal01 + PackVisual01 + ScannerManual01。临时使用 v0.1.7 的14张去牲畜马车/牦牛车贴图及遮罩，像素原样保留；不恢复旧版 DLL、私有 Holder 或旧工作流程。HorseCal01 为马车临时四向绘制锚点，PackVisual01 仅尝试显示真实上挽动物已有的原生 AnimalPack 图层，均未实机验收。自动派工恢复旧版 `WorkGiver_Scanner` / `PotentialWorkThingsGlobal` 路径；新增右键菜单，让当前选中的殖民者执行指定的待上挽工作。未包含 WorkDispatch01 的 `NonScanJob` 改造。

- 环境：RimWorld 1.7，编译参考 1.7.5028 与 VF 1.7.2563。用户实际安装版本仍须核实。原 RX97 压缩包仅声明 1.4–1.6，1.7 能否加载须实测。
- 依赖：Harmony、Vehicle Framework、RX97 Medieval Vehicle: Cammel，加载在三者之后。仅启用一个 Allen.MedievalVehicle.RealDraftAnimals；禁用所有旧版补丁。
- 安装：取得名称含 GAMEPLAY-TEST 的 ZIP，将其内完整 Mod 文件夹解压至 RimWorld/Mods；确认 About、Assemblies、Defs、Patches、Languages 均在同一 Mod 根下。不要安装 compile-only DLL。
- 首次运行：只创建独立新测试存档，不载入主存档；检查日志中 [MVRDA] Installed ... scoped hook bindings 和 Runtime test build initialized。出现 initialization FAILED、XML 错误、红字或缺失定义时，不继续游玩或保存，保留 Player.log。
- 按 RUNTIME-ACCEPTANCE.md 逐项执行。确认役畜实际状态应使用岗位与开发者快照，而不是原图中的假牲畜。
- 本测试包即使成功构建，也仅证明文件结构及编译完成；不证明 Harmony 应用、实际载具运行、存读档、性能、双语全部文本或兼容性已通过。DBH、世界特殊路径、绘制对位仍须验证。
- 回退：退出游戏，禁用/移除测试 Mod，恢复原 Mod 列表并使用未受测试 Mod 影响的备份。不要在同一测试存档中直接移除此 Mod 后继续长期游玩。

## English

**Developer testing only, not a formal release.** This candidate combines HorseCal01 + PackVisual01 + ScannerManual01. It temporarily uses the 14 unchanged animal-free horse/yak cart sprites and masks from v0.1.7; no legacy DLL, private holder or old job flow is restored. HorseCal01 provides provisional four-direction horse-cart anchors; PackVisual01 attempts to show the existing native AnimalPack layer on genuinely hitched animals. Neither is game-validated. Automatic dispatch restores the original `WorkGiver_Scanner` / `PotentialWorkThingsGlobal` path. A new right-click option lets the currently selected colonist execute a specific pending hitch request. The WorkDispatch01 `NonScanJob` change is excluded.

- Environment: RimWorld 1.7; compile references 1.7.5028 and VF 1.7.2563. Verify the actual installed versions. Original RX97 archive declares only 1.4–1.6; loading on 1.7 requires testing.
- Dependencies: Harmony, Vehicle Framework, RX97 Medieval Vehicle: Cammel. Load after all three. Enable only one Allen.MedievalVehicle.RealDraftAnimals; disable all older patches.
- Install: obtain the ZIP named GAMEPLAY-TEST and extract its complete mod folder to RimWorld/Mods. Verify About, Assemblies, Defs, Patches and Languages share one mod root. Do not install the compile-only DLL.
- First launch: create a separate new test save only; do not load the main colony. Inspect the log for [MVRDA] Installed ... scoped hook bindings and Runtime test build initialized. On initialization FAILED, XML errors, red errors or missing definitions, do not continue playing or save; retain Player.log.
- Automatic work dispatch must use the original scanner-based WorkGiver path. Verify Handling-enabled colonists receive pending hitch jobs.
- Select a colonist and right-click a cart with a live hitch request. The menu must offer a manual hitch order for that selected colonist; cancelled/stale/unhitch requests must not expose it.
- Follow RUNTIME-ACCEPTANCE.md. Verify actual animal state via roles and developer snapshots, not fake animals baked into the original art.
- A successful package build establishes file structure and compilation only, not successful Harmony application, vehicle operation, saving/loading, performance, complete bilingual text or compatibility. DBH, special world paths and render alignment remain unverified.
- Rollback: exit the game, disable/remove the test mod, restore the previous mod list and use a backup unaffected by the test mod. Do not remove the mod and continue long-term play in the same test save.
