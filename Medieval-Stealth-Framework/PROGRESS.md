# MFSF Progress / 开发进度

This file tracks the telescope integration workstream on branch `feature/mfsf-telescope`.
本文件记录 `feature/mfsf-telescope` 分支上的望远镜集成工作流。Frozen requirements and
historical roadmap remain in repository-root `开发路径.md` and are not rewritten here.

## Telescope / 望远镜 — 2026-12-19

### 中文
- 分支：`feature/mfsf-telescope`，基线 `feature/medieval-stealth-framework-1.7`。
- M0 审计：已审 MFSF 视野/迷雾/潜行/共享/设置/测试/打包架构，Surveillance Shift 源码与素材（发现无 LICENSE，素材授权阻塞），Medieval Overhaul 真实 DefName，RimWorld 1.7 相关 API（`ITargetingSource`、`Targeter`、`ToilEffects.WithProgressBar`、`JobDriver_TakeInventory`、`PawnInventoryGenerator`、`GenDraw` 等）。
- M1–M4 实现：望远镜物品/配方/拾取、Gizmo、目标选择、独立 JobDriver（瞄准+进度条+持续观测+取消中断）、显式视野来源与直径 15 格（半径 7 格）LOS 揭示、默认 180 ticks 瞄准、瞭望工作同时使用望远镜（保持岗位并在观测结束后自动恢复瞭望）、临时遮挡重算、盟友共享/私有网格、瞭望塔高架 LOS、重叠并集、存读档依赖原生 Job 序列化并在 tick 中 O(1) 重注册、NPC 生成携带 Postfix 与低频自动使用、双语文案与设置、手持叠加层渲染（无授权素材时由 ≥64px 检查自动禁用）。
- 验证：`Tests/GridTests` 全部通过（含 `TelescopeTests`）；`Source/MedievalStealth.csproj` 在公开 RimRef 1.7.5028 + Harmony 3.0.0-rc.2 下编译通过（0 警告 0 错误）；`Tools/package_alpha.py` 本地校验通过。
- 阻塞与未完成：
  - **素材许可（有条件）**：2026-12-19 用户确认 SS 作者许可“只要不发布此 Mod 到互联网即可使用素材与绘制方式”。因公开仓库与 CI Artifact 属互联网渠道，公开分支/CI 继续仅含透明 32×32 占位；SS 四方向 Spyglass 贴图与 SS 式 `MoteAttached` 绘制仅用于仓库外的本地私有构建（禁止上传/分发），详见 `docs/telescope-assets.md`。
  - **游戏内运行时验证未完成**：本环境无法启动 RimWorld，Gizmo/Targeter/JobDriver/进度条/手持渲染/瞭望塔/迷雾/存读档/NPC/CE/性能均需在真实 RimWorld 1.7 + MO + CE/Waylith 中按 `ALPHA-TEST.md` A14 验证。
- 下一步：提交并推送分支，开 PR 到基线分支触发 `mfsf-alpha-package.yml`，记录 Actions Artifact 与 SHA-256；获得授权贴图后再做美术接入与四方向运行时验收。

### English
- Branch: `feature/mfsf-telescope`, baseline `feature/medieval-stealth-framework-1.7`.
- M0 audit: reviewed MFSF sight/fog/stealth/sharing/settings/test/package architecture, Surveillance Shift source and assets (no LICENSE found; asset licensing blocked), real Medieval Overhaul DefNames, and relevant RimWorld 1.7 APIs (`ITargetingSource`, `Targeter`, `ToilEffects.WithProgressBar`, `JobDriver_TakeInventory`, `PawnInventoryGenerator`, `GenDraw`, etc.).
- M1–M4 implementation: telescope item/recipe/pickup, Gizmo, cell targeting, standalone JobDriver (aim + progress bar + continuous observation + cancel/interruption), explicit sight source with diameter-15 (radius-7) LOS reveal, default 180-tick aim, simultaneous lookout + telescope use (keeps the post and resumes the watch after observation), temporary occlusion recompute, ally sharing/private grid, lookout elevated LOS, overlap union, save/load via native job serialization with O(1) re-registration on tick, NPC generation carrying Postfix and low-frequency auto-use, bilingual strings and settings, handheld overlay renderer (auto-disabled by the ≥64px check when no authorized art exists).
- Verification: all `Tests/GridTests` pass (including `TelescopeTests`); `Source/MedievalStealth.csproj` compiles against public RimRef 1.7.5028 + Harmony 3.0.0-rc.2 with 0 warnings/0 errors; `Tools/package_alpha.py` local validation passes.
- Blockers and pending work:
  - **Asset licensing (conditional)**: on 2026-12-19 the user confirmed the SS author permits using the assets and drawing approach provided the mod is not published to the internet. Because the public repository and CI artifacts are internet channels, the public branch/CI keep transparent 32×32 placeholders only; the SS four-direction Spyglass textures and SS-style `MoteAttached` rendering exist only in a local private build outside the repository (must not be uploaded/distributed). See `docs/telescope-assets.md`.
  - **In-game runtime verification not done**: RimWorld cannot be launched in this environment; Gizmo/Targeter/JobDriver/progress bar/handheld rendering/lookout/fog/save-load/NPC/CE/performance all require verification in real RimWorld 1.7 + MO + CE/Waylith per `ALPHA-TEST.md` A14.
- Next: commit and push the branch, open a PR to the baseline branch to trigger `mfsf-alpha-package.yml`, record the Actions Artifact and SHA-256; after authorized art is provided, integrate it and run four-direction runtime acceptance.
