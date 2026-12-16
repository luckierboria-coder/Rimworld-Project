# Progress / 开发进度

## 2026-12-16

### 中文

- 创建独立项目 `WD2-PackAnimalDelivery`，位于 `luckierboria-coder/Rimworld-Project`。
- 已根据公开 WD2 2.0 与 VEF 源码确定接入点：保留 WD2 外层到达处理，仅将地面货物放置转为装入临时驮畜物品栏。
- 驮畜复用 VEF `Outposts.LordJob_Deliver`，目标优先为原版 `CaravanPackingSpot`，随后回退 WD2 交货点和原版贸易投放点。
- 已建立 .NET 10 / RimWorld 1.7 / Harmony 3 GitHub Actions 构建与 ZIP Artifact 工作流。
- 当前状态：源码实现完成，等待 GitHub Actions 编译；未完成游戏内测试。
- 编译参考为仓库共享 RimWorld 1.7.5028 NuGet 包；用户实装版本为 1.7.4984/4985，运行兼容性仍需实测。

### 验证证据

- WD2 公开源码审计基线：`Likewise87/World-Domination-2.0` commit `9de6166cece1fbcd9577ad0ae3524673832409bd`。
- VEF 公开源码审计基线：`Vanilla-Expanded/VanillaExpandedFramework` commit `e83fc1ee3167aa969fc9d48fd0325bed0a32fa39`。
- CI：待首次运行。

### 下一步

1. 检查首次 GitHub Actions 编译日志并修复 API/编译问题。
2. 下载 CI Artifact，核验 ZIP 结构与 DLL 哈希。
3. 在 RimWorld 1.7.4984/4985 实测驮畜抵达、卸货、离图、存读档及货物完整性。

### English

- Created the standalone `WD2-PackAnimalDelivery` project in `luckierboria-coder/Rimworld-Project`.
- Reviewed public WD2 2.0 and VEF source to identify the integration point: preserve WD2's outer arrival handler and redirect only ground-cargo placement into a temporary pack animal's inventory.
- Reuse VEF's `Outposts.LordJob_Deliver`; target the vanilla `CaravanPackingSpot` first, then fall back to WD2's delivery spot and the vanilla trade drop spot.
- Added a .NET 10 / RimWorld 1.7 / Harmony 3 GitHub Actions build and ZIP artifact workflow.
- Current status: source implementation complete; GitHub Actions compilation pending; no in-game testing completed.
- Compile reference: repository-shared RimWorld 1.7.5028 NuGet package. The user's installed version is 1.7.4984/4985; runtime compatibility still requires testing.

### Verification evidence

- WD2 public-source audit baseline: `Likewise87/World-Domination-2.0` commit `9de6166cece1fbcd9577ad0ae3524673832409bd`.
- VEF public-source audit baseline: `Vanilla-Expanded/VanillaExpandedFramework` commit `e83fc1ee3167aa969fc9d48fd0325bed0a32fa39`.
- CI: first run pending.

### Next steps

1. Inspect the first GitHub Actions compilation log and fix API/compiler issues.
2. Download the CI artifact and verify ZIP structure and DLL hash.
3. Test delivery arrival, unloading, map exit, save/load and cargo integrity on RimWorld 1.7.4984/4985.
