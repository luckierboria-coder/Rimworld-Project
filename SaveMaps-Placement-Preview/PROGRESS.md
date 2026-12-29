# PROGRESS — Save Maps - Placement Preview

## 2026-12-17

### 中文

- **目标**：为 Save Maps (Continued) 的开发者菜单蓝图导入增加落点选择与预览。
- **阶段**：CI 编译通过，待游戏内运行验证（尚未实测）。
- **实际修改**：新增 `SaveMaps-Placement-Preview/`（About、csproj、4 个 C# 源文件、README、AGENTS、PROGRESS）；`ci/rw17/build-request.txt` 指向本项目 csproj；`GAME-PROJECTS.md` 与根 `README.md` 登记本项目。
- **实现要点**：Harmony 前缀拦截 `SettlementGeneration.DoSettlementGeneration`（仅 `locationDef == null` 且路径含 `SavedMapPresets`）与 `getOffsetPosition`（叠加 `CustomOffset`）；`Dialog_BlueprintPlacement` 全屏窗口负责鼠标跟随、彩色预览、越界校验与确认/取消；`BlueprintPreview` 直接解析蓝图 XML。
- **验证证据**：API 与 Save Maps 1.7 目标方法签名已对照本地 1.7.4984 `Assembly-CSharp.dll`、`UnityStubs.dll`、`LocationGeneration.dll` 元数据核对；CI `build-rw17-dotnet.yml` run [50004877859](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50004877859) 在 commit `0b5472418ae15fdb0d7e09eb2d7ff8fbb3fa501b` 上 success（.NET 10，RimRef 1.7.5028 + Harmony 3.0.0-rc.2）；artifact `rw17-build` 仅含 `SaveMapsPlacementPreview.dll`（33,280 bytes，SHA-256 `4e61ad9bc227ff2aa2a39b5453883bd353cbed7971d1b257c60d7147f880393d`），未携带参考 DLL 或 Harmony；已核对编译产物中 Harmony 前缀参数名与 Save Maps 目标方法一致。
- **已知限制**：仅拦截开发者菜单加载；不支持旋转；任一格越界禁止确认；公开参考 1.7.5028 与本地 1.7.4984 可能存在差异；预览对齐依赖 `UI.MapToUIPosition` / `UI.CurUICellSize`，待实机确认。
- **下一步**：在本机 RimWorld 1.7 中按 AGENTS 验证清单实测（安装 Save Maps + Harmony + 本 DLL）；按实测结果修复；合并 PR。

### 修订：补齐 RimWorld 模组目录格式（rev 2）

- **中文**：仓库内 `SaveMaps-Placement-Preview/` 补上 `Assemblies/SaveMapsPlacementPreview.dll`（与 CI 产物一致），使其本身就是可直接放入 `Mods/` 的模组目录（`About/About.xml` + `Assemblies/<dll>`；无 `LoadFolders.xml` 时游戏默认加载根目录）；csproj 新增 `StageRimWorldModFolder` 目标，CI 输出目录会额外生成可直接拖入 Mods 的 `SaveMaps-Placement-Preview/{About,Assemblies}` 结构；`ci/rw17/build-request.txt` 升到 rev 2 触发重建验证。
- **English**: added `Assemblies/SaveMapsPlacementPreview.dll` to `SaveMaps-Placement-Preview/` so the repo folder itself is a drop-in RimWorld mod (`About/About.xml` + `Assemblies/<dll>`; root is loaded by default when no `LoadFolders.xml` exists); added the `StageRimWorldModFolder` csproj target so CI output also contains a ready-to-drop `SaveMaps-Placement-Preview/{About,Assemblies}` folder; bumped `ci/rw17/build-request.txt` to rev 2 to verify.
- **rev 2 CI 证据 / evidence**：run [50006149394](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50006149394) 在 commit `4d11f17fb350c3b700255686f6d5892532e6464c` 上 success；artifact `rw17-build` 含 `SaveMaps-Placement-Preview/About/About.xml`、`SaveMaps-Placement-Preview/Assemblies/SaveMapsPlacementPreview.dll`（33,280 bytes，SHA-256 `c0a1579c3ce363ca3a1b6216311574b6ad23ac1266acd3e20c98450fd58f8f90`，取代 rev 1 的 `4e61ad9b...`）；仓库内 `Assemblies/` 已同步为该 DLL。 / artifact contains the drop-in mod folder; repo `Assemblies/` synced to the rev 2 DLL.

### English

- **Goal**: add placement selection and preview to Save Maps (Continued) dev-menu blueprint imports.
- **Stage**: CI build passed; in-game runtime verification pending (not yet tested in game).
- **Changes**: added `SaveMaps-Placement-Preview/` (About, csproj, four C# sources, README, AGENTS, PROGRESS); pointed `ci/rw17/build-request.txt` at the project csproj; registered the project in `GAME-PROJECTS.md` and root `README.md`.
- **Implementation**: Harmony prefixes on `SettlementGeneration.DoSettlementGeneration` (only `locationDef == null` and path containing `SavedMapPresets`) and `getOffsetPosition` (adds `CustomOffset`); `Dialog_BlueprintPlacement` full-screen window handles mouse-follow, colored preview, bounds validation and confirm/cancel; `BlueprintPreview` parses the blueprint XML directly.
- **Evidence**: APIs and Save Maps 1.7 target signatures verified against local 1.7.4984 `Assembly-CSharp.dll`, `UnityStubs.dll` and `LocationGeneration.dll` metadata; CI `build-rw17-dotnet.yml` run [50004877859](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/50004877859) succeeded on commit `0b5472418ae15fdb0d7e09eb2d7ff8fbb3fa501b` (.NET 10, RimRef 1.7.5028 + Harmony 3.0.0-rc.2); artifact `rw17-build` contains only `SaveMapsPlacementPreview.dll` (33,280 bytes, SHA-256 `4e61ad9bc227ff2aa2a39b5453883bd353cbed7971d1b257c60d7147f880393d`), with no reference DLLs or Harmony; compiled Harmony prefix parameter names verified against the Save Maps target methods.
- **Limitations**: dev-menu loads only; no rotation; any out-of-bounds cell blocks confirm; public reference 1.7.5028 may differ from local 1.7.4984; preview alignment relies on `UI.MapToUIPosition` / `UI.CurUICellSize` and needs in-game confirmation.
- **Next**: run the in-game checklist on local RimWorld 1.7 (install Save Maps + Harmony + this DLL); fix per results; merge the PR.
