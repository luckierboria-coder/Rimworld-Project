# PROGRESS — Save Maps - Placement Preview

## 2026-12-17

### 中文

- **目标**：为 Save Maps (Continued) 的开发者菜单蓝图导入增加落点选择与预览。
- **阶段**：实现完成，CI 编译中 / 待验证（尚未游戏内实测）。
- **实际修改**：新增 `SaveMaps-Placement-Preview/`（About、csproj、4 个 C# 源文件、README、AGENTS、PROGRESS）；`ci/rw17/build-request.txt` 指向本项目 csproj；`GAME-PROJECTS.md` 与根 `README.md` 登记本项目。
- **实现要点**：Harmony 前缀拦截 `SettlementGeneration.DoSettlementGeneration`（仅 `locationDef == null` 且路径含 `SavedMapPresets`）与 `getOffsetPosition`（叠加 `CustomOffset`）；`Dialog_BlueprintPlacement` 全屏窗口负责鼠标跟随、彩色预览、越界校验与确认/取消；`BlueprintPreview` 直接解析蓝图 XML。
- **验证证据**：API 与 Save Maps 1.7 目标方法签名已对照本地 1.7.4984 `Assembly-CSharp.dll`、`UnityStubs.dll`、`LocationGeneration.dll` 元数据核对；CI 结果见本分支对应 commit 的 `build-rw17-dotnet.yml` run。
- **已知限制**：仅拦截开发者菜单加载；不支持旋转；任一格越界禁止确认；公开参考 1.7.5028 与本地 1.7.4984 可能存在差异；预览对齐依赖 `UI.MapToUIPosition` / `UI.CurUICellSize`，待实机确认。
- **下一步**：修复 CI 编译问题（如有）；下载 `rw17-build` artifact；在本机 RimWorld 1.7 中按 AGENTS 验证清单实测；合并 PR。

### English

- **Goal**: add placement selection and preview to Save Maps (Continued) dev-menu blueprint imports.
- **Stage**: implementation done; CI build in progress / pending verification (no in-game runtime test yet).
- **Changes**: added `SaveMaps-Placement-Preview/` (About, csproj, four C# sources, README, AGENTS, PROGRESS); pointed `ci/rw17/build-request.txt` at the project csproj; registered the project in `GAME-PROJECTS.md` and root `README.md`.
- **Implementation**: Harmony prefixes on `SettlementGeneration.DoSettlementGeneration` (only `locationDef == null` and path containing `SavedMapPresets`) and `getOffsetPosition` (adds `CustomOffset`); `Dialog_BlueprintPlacement` full-screen window handles mouse-follow, colored preview, bounds validation and confirm/cancel; `BlueprintPreview` parses the blueprint XML directly.
- **Evidence**: APIs and Save Maps 1.7 target signatures verified against local 1.7.4984 `Assembly-CSharp.dll`, `UnityStubs.dll` and `LocationGeneration.dll` metadata; CI result is the `build-rw17-dotnet.yml` run for this branch commit.
- **Limitations**: dev-menu loads only; no rotation; any out-of-bounds cell blocks confirm; public reference 1.7.5028 may differ from local 1.7.4984; preview alignment relies on `UI.MapToUIPosition` / `UI.CurUICellSize` and needs in-game confirmation.
- **Next**: fix any CI compile errors; download the `rw17-build` artifact; run the in-game checklist on local RimWorld 1.7; merge the PR.
