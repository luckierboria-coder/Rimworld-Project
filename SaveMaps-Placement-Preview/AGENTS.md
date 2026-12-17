# AGENTS — Save Maps - Placement Preview

## 中文

- **入口**：`Source/SaveMapsPlacementPreview.csproj`（导入 `../../ci/rw17/RimWorld17.props`），源码在 `Source/`，模组元数据在 `About/About.xml`，提交的编译产物在 `Assemblies/SaveMapsPlacementPreview.dll`。模组根目录遵循 RimWorld 格式：`About/` + `Assemblies/`（无 `LoadFolders.xml`，游戏默认加载根目录及同名版本目录）；不要破坏该结构，不要把 `Source/` 当作游戏资源目录。
- **必读**：仓库根 `AGENTS.md`、`ci/rw17/README.md`、本项目 `README.md`、`PROGRESS.md`。
- **边界**：仅作为 Save Maps (Continued) 的配套补丁；不修改 Save Maps 本体，不改变蓝图 XML 格式；不把 `LocationGeneration.dll`、原版游戏程序集或 Harmony 纳入公开仓库或产物。
- **构建**：把 `SaveMaps-Placement-Preview/Source/SaveMapsPlacementPreview.csproj` 写入 `ci/rw17/build-request.txt`（可带修订注释触发重建），推送后按 commit SHA 查看 `build-rw17-dotnet.yml` 运行；失败取 job 日志，成功下载 `rw17-build` artifact。
- **验证**：CI 编译成功不等于运行验证。游戏内需实测：开发者菜单三个加载动作均进入落点窗口；鼠标跟随与预览对齐；越界标红与禁止确认；`回到原坐标`；三种模式清图语义；相机缩放/平移；导入后基地与预览一致。
- **禁止**：不提交游戏二进制、反编译结果、私人数据；不在 `main` 直接开发，改动走 `agent/...` 分支与 PR。
- **接手**：先看 `PROGRESS.md` 的最新状态与未完成项，再核对远端分支和最新 CI run。

## English

- **Entry**: `Source/SaveMapsPlacementPreview.csproj` (imports `../../ci/rw17/RimWorld17.props`); sources under `Source/`; metadata in `About/About.xml`; committed build output at `Assemblies/SaveMapsPlacementPreview.dll`. The mod root follows the RimWorld format: `About/` + `Assemblies/` (no `LoadFolders.xml`; the game loads the root and a same-named version folder by default). Do not break this layout or treat `Source/` as game content.
- **Required reading**: root `AGENTS.md`, `ci/rw17/README.md`, this project's `README.md` and `PROGRESS.md`.
- **Boundaries**: companion patch for Save Maps (Continued) only; do not modify Save Maps itself or the blueprint XML format; never commit `LocationGeneration.dll`, game assemblies or Harmony to the public repo or artifacts.
- **Build**: write `SaveMaps-Placement-Preview/Source/SaveMapsPlacementPreview.csproj` into `ci/rw17/build-request.txt` (bump a revision comment to retrigger) and push; inspect `build-rw17-dotnet.yml` runs by commit SHA; fetch job logs on failure and download the `rw17-build` artifact on success.
- **Validation**: CI compilation is not runtime verification. In-game checks: all three dev-menu load actions open the placement dialog; mouse-follow and preview alignment; red out-of-bounds cells and blocked confirm; reset button; clear-map semantics of the three modes; camera zoom/pan; imported base matches the preview.
- **Prohibitions**: no game binaries, decompiled output or private data; do not develop directly on `main`; use `agent/...` branches and PRs.
- **Handoff**: read the latest `PROGRESS.md` status and open items, then verify the remote branch and latest CI run.
