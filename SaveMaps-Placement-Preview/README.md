# Save Maps - Placement Preview

状态 / Status: 源码已实现，等待 CI 编译与游戏内运行验证。 / Source implemented; CI build and in-game runtime verification pending.

## 中文

### 用途

搭配 **Save Maps (Continued)**（`Mlie.SaveMaps`，RimWorld 1.7）使用的 Harmony 补丁模组。原版通过开发者菜单 `Load blueprint` 导入蓝图时，所有东西都落在保存时的原坐标，没有预览也不能选位置。本模组拦截三个 `Load blueprint ...` 动作，先弹出全屏落点选择界面，确认后再带着玩家选择的偏移调用原版导入逻辑。

### 功能

- 开发者菜单选择蓝图后不立即导入，进入落点选择模式。
- 实时预览：按类别着色标出蓝图占地、地板、屋顶、建筑（按 `ThingDef.size` + 朝向展开）、物品、作物、殖民者、尸体/污物；蓝图中心有白色锚点。
- 鼠标移动时蓝图中心跟随光标；`回到原坐标` 按钮把偏移清零（等同原版行为）。
- 越界格标红并禁止确认；整图蓝图（含 `mapSize`）按导入后的地图尺寸校验。
- 左键 / 回车确认，右键 / Esc 取消；相机可滚轮缩放、WASD / 中键拖动平移。
- 普通 / override / override（保留殖民者）三种模式的语义沿用原版，面板显示对应清图提示。
- 不修改 Save Maps 本体，不改变蓝图文件格式。

### 实现

两个 Harmony 前缀补丁（`Source/PlacementMod.cs`）：

1. `LocationGeneration.SettlementGeneration.DoSettlementGeneration`：仅当 `locationDef == null` 且路径含 `SavedMapPresets` 时拦截（开发者菜单加载）；NPC 定居点 / “拜访定居点”不受影响。拦截后加载预览并打开 `Dialog_BlueprintPlacement`，返回 `false`。
2. `LocationGeneration.SettlementGeneration.getOffsetPosition`：原方法在 `locationDef == null` 时返回 `cell + offset`（开发者菜单加载时 `offset` 恒为 `Zero`），补丁叠加 `CustomOffset`。预览与实际放置共用同一偏移，所见即所得。

预览数据由 `Source/BlueprintPreview.cs` 直接解析蓝图 XML，不触发 Scribe 生成真实对象；中心格算法复刻 Save Maps 的 `getCellCenterFor`。确认后通过反射回调原 `DoSettlementGeneration`，避免编译期依赖 `LocationGeneration.dll`。

### 目录结构（RimWorld 模组格式）

```text
SaveMaps-Placement-Preview/     ← 直接放进 Mods/ 的模组根目录
  About/About.xml               ← 模组元数据（必需）
  Assemblies/SaveMapsPlacementPreview.dll  ← 编译产物（必需，随 CI 产物/提交更新）
  Source/                       ← 源码与 csproj（游戏不会加载）
  README.md / AGENTS.md / PROGRESS.md
```

不写 `LoadFolders.xml`：RimWorld 对没有该文件的模组默认加载根目录（以及同名版本目录，如 `1.7/`），因此根级 `About/` + `Assemblies/` 即可被 1.7 识别（与仓库内 DBH、CommonSense 等项目及用户自己的 Map Migration 一致）。

### 构建

使用仓库 `ci/rw17` 构建环境（.NET 10，公开仅编译参考 RimRef 1.7.5028 + Harmony 3.0.0-rc.2）：

```powershell
dotnet build SaveMaps-Placement-Preview\Source\SaveMapsPlacementPreview.csproj -c Release -f net10.0
```

CI：把本项目 csproj 路径写入 `ci/rw17/build-request.txt` 并推送即可触发 `build-rw17-dotnet.yml`，成功后下载 `rw17-build` artifact。csproj 的 `StageRimWorldModFolder` 目标会在输出目录额外生成可直接拖入 Mods 的 `SaveMaps-Placement-Preview/About/About.xml` + `SaveMaps-Placement-Preview/Assemblies/SaveMapsPlacementPreview.dll` 目录结构；仅打包模组自身 DLL 与 About，不携带参考 DLL 或 Harmony。

### 安装

把 `SaveMaps-Placement-Preview/`（含 `About/` 与 `Assemblies/SaveMapsPlacementPreview.dll`）整个放进游戏模组目录（本机为 `D:\RimSort\Rimworld.v1.7.4984\Mods\`），在模组列表启用并排在 Harmony、Save Maps (Continued) 之后（`About.xml` 已声明依赖与 `loadAfter`）。

### 限制

- 只拦截开发者菜单的蓝图加载（路径含 `SavedMapPresets`）。
- 不支持旋转蓝图。
- 任一格越界即禁止确认。
- 尚未在游戏中运行验证；公开编译参考（1.7.5028）与用户本地 1.7.4984 Waylith 版可能存在 API 差异，游戏内表现待实测。
- 预览绘制依赖 `UI.MapToUIPosition` / `UI.CurUICellSize` 的坐标表现，首次实机需确认对齐。

---

## English

### Purpose

Harmony patch mod for **Save Maps (Continued)** (`Mlie.SaveMaps`, RimWorld 1.7). The original mod imports blueprints from the dev menu at their saved absolute coordinates with no preview or placement choice. This mod intercepts the three `Load blueprint ...` actions, opens a full-screen placement dialog, and only then calls the original import with the chosen offset.

### Features

- Real-time colored preview of footprint, floors, roofs, buildings (expanded by `ThingDef.size` and rotation), items, plants, pawns and corpses/filth; white anchor marks the blueprint center.
- Blueprint center follows the mouse cell; `Reset to original` clears the offset (vanilla behavior).
- Out-of-bounds cells turn red and block confirmation; full-map blueprints (`mapSize`) are validated against the resized map.
- Left click / Enter confirms; right click / Esc cancels; camera zoom (wheel) and pan (WASD / middle drag) remain available.
- Normal / override / override-except-colonists semantics are unchanged; the panel shows the matching clear-map warning.
- Does not modify Save Maps itself or the blueprint file format.

### Implementation

Two Harmony prefixes (`Source/PlacementMod.cs`): intercept `DoSettlementGeneration` only when `locationDef == null` and the path contains `SavedMapPresets`, and add `CustomOffset` in `getOffsetPosition` for the same condition. Preview XML is parsed directly in `Source/BlueprintPreview.cs`; the center cell replicates Save Maps' `getCellCenterFor`. The original method is re-invoked via reflection so there is no compile-time dependency on `LocationGeneration.dll`.

### Build

Uses the repository `ci/rw17` environment (.NET 10, public compile-only references RimRef 1.7.5028 + Harmony 3.0.0-rc.2). Write the project csproj path into `ci/rw17/build-request.txt` and push to trigger `build-rw17-dotnet.yml`; download the `rw17-build` artifact on success. The csproj `StageRimWorldModFolder` target also stages a drop-in RimWorld mod folder in the output (`SaveMaps-Placement-Preview/About/About.xml` + `SaveMaps-Placement-Preview/Assemblies/SaveMapsPlacementPreview.dll`); only the mod's own DLL and About are packaged, no reference DLLs or Harmony.

### Layout (RimWorld mod format)

```text
SaveMaps-Placement-Preview/     <- mod root, drop into Mods/
  About/About.xml               <- mod metadata (required)
  Assemblies/SaveMapsPlacementPreview.dll  <- built assembly (required)
  Source/                       <- sources and csproj (not loaded by the game)
  README.md / AGENTS.md / PROGRESS.md
```

No `LoadFolders.xml`: RimWorld loads the mod root by default when the file is absent (plus a same-named version folder such as `1.7/` if present), so root `About/` + `Assemblies/` is recognized by 1.7 — matching DBH, CommonSense and the user's own Map Migration.

### Limitations

- Only dev-menu blueprint loads (path containing `SavedMapPresets`) are intercepted.
- No blueprint rotation support.
- Confirmation is blocked when any cell is out of bounds.
- Not yet runtime-verified in game; public compile references (1.7.5028) may differ from the local 1.7.4984 Waylith build.
- Preview alignment relies on `UI.MapToUIPosition` / `UI.CurUICellSize` behavior and needs in-game confirmation.

### License

Personal mod project; no third-party game binaries or decompiled code are included. Save Maps (Continued) remains under its own license.
