# RW17 Log Repairs — Progress / 开发进度

## 2026-12-27 (r2) — Obsidia 旧 defName 别名改为启动时克隆 / legacy defName aliases cloned at startup

### 中文

- 第一版（纯 XML，`ParentName` 别名）在 09:16 运行日志中失败：24 条 `XML error: Could not find parent node named "OE_Liches_*" for node "GeneDef"/"AbilityDef"/...`，尽管同一补丁的 `PatchOperationConditional` 已匹配到 `Defs/GeneDef[defName="OE_Liches_Body"]`。别名 def 成了空壳，产生 13 条 `Config error in OE_*`（`no texPath`、`verbProperties are null`、`has null thingClass`、`no label`），并连带 `NanameWalls.GenerateDefs` 静态构造 `NullReferenceException` 与 2 条 `ReadingPolicyDatabase.GenerateStartingPolicies` `NullReferenceException`。
- 修正：
  - `Patches/ObsidiaLichesLegacyDefs.xml` 删除全部 24 个 `ParentName` 别名操作，只保留 5 个按 1.5 定义恢复的基因；
  - 新增 `Source/ObsidiaLegacyDefs.cs`（`[StaticConstructorOnStartup]`）：在 def 加载完成后从 `DefDatabase<T>` 取 1.7 def，反射浅拷贝全部字段、改 `defName` 为旧名、反射调用 `ShortHashGiver.GiveShortHash`（不可用时回退 `GenText.StableStringHash`）后 `DefDatabase<T>.Add` 注册；覆盖 6 基因 + 3 能力 + 2 hediff + 1 毛发 + 1 小物件 + 1 effecter + 10 头型共 24 个别名；
  - 启动日志输出 `[RW17LogRepairs] Obsidia legacy defName aliases: N created` 或缺失的 1.7 父 def 列表，若 `OE_Liches_Body` 不在 DefDatabase 则输出 `Obsidia Liches 1.7 defs not loaded`。
- 状态：源码与补丁已推送（`ci/rw17/build-request.txt` 改为 `rev 20261227-1` 触发构建）；**待 CI 通过并重启游戏读旧档验证**。

### English

- The first version (pure XML `ParentName` aliases) failed in the 09:16 run: 24 `XML error: Could not find parent node named "OE_Liches_*" for node "GeneDef"/"AbilityDef"/...`, even though the same patch's `PatchOperationConditional` matched `Defs/GeneDef[defName="OE_Liches_Body"]`. The alias defs became empty shells with 13 `Config error in OE_*` lines (`no texPath`, `verbProperties are null`, `has null thingClass`, `no label`) and caused a `NanameWalls.GenerateDefs` static-constructor `NullReferenceException` plus two `ReadingPolicyDatabase.GenerateStartingPolicies` `NullReferenceException`s.
- Fix:
  - removed all 24 `ParentName` alias operations from `Patches/ObsidiaLichesLegacyDefs.xml`, keeping only the five 1.5 genes restored as plain defs;
  - added `Source/ObsidiaLegacyDefs.cs` (`[StaticConstructorOnStartup]`): after defs load, it takes the 1.7 def from `DefDatabase<T>`, shallow-copies all fields by reflection, sets `defName` to the legacy name, assigns a short hash via reflected `ShortHashGiver.GiveShortHash` (falling back to `GenText.StableStringHash`) and registers it through `DefDatabase<T>.Add`; covers 24 aliases (6 genes, 3 abilities, 2 hediffs, 1 fur, 1 mote, 1 effecter, 10 heads);
  - startup log prints `[RW17LogRepairs] Obsidia legacy defName aliases: N created` or the list of missing 1.7 parents, and `Obsidia Liches 1.7 defs not loaded` when `OE_Liches_Body` is absent.
- Status: source and patch pushed (`ci/rw17/build-request.txt` set to `rev 20261227-1` to trigger the build); **CI pass and in-game old-save verification pending**.

## 2026-12-27 — Obsidia Expansion - Liches 1.5→1.7 旧 defName 存档兼容补丁 / legacy defName save-compat patch

### 中文

- 现象：读取 1.5 时代存档时 `Player.log` 出现 52 条 `Could not load reference to ... named OE_*`、4 条 `Removed null gene(s)`，随后 VEF `Gene.ExposeData` 补丁在空基因上产生 62 条 `NullReferenceException`（31 条 cross refs + 23 条 PostLoadInit + 8 条 `Gene_HemogenDrain`），并伴随 9 条 `Cannot register RimWorld.Ability (id=Ability_-1)`。
- 原因：`Obsidia Expansion - Liches Xenotype`（`Mods/3318124376`）的 1.7 目录把 1.5 defName 全部改名（如 `OE_LichBody` → `OE_Liches_Body`、`OE_CursingSight` → `OE_Liches_CursingSight`、`OE_Female_LichHead_Average_A` → `OE_Female_Lich_Head_Average_A`），并删除了 `OE_HemogenicNever*`、`OE_LichesBodyPurist` 等基因；旧存档仍按 1.5 名称记录 `<def>`、`<furDef>`、`<headType>`。
- 修改：新增 `RW17LogRepairs-1.7/Patches/ObsidiaLichesLegacyDefs.xml`，仅在 `OE_Liches_Body`（1.7 def）存在时生效：
  - 为 6 个基因、3 个能力、2 个 hediff、1 个毛发、2 个特效、10 个头型建立旧 defName 的同类型 `ParentName` 别名，指向 1.7 对应 def；
  - 按 1.5 原定义补回 5 个被删除的基因：`OE_LichesBodyPurist`、`OE_HemogenicNeverSleep/NeverEat/NeverRecreation/NeverComfort`（贴图仍在 `Common/Textures/UI/Icons/Genes/`）。
  - `About/About.xml` 的 `loadAfter` 增加 `ObsidiaExpansion.Xenos.Liches`，确保补丁在 Obsidia 之后应用；描述同步更新。
- 状态：XML 补丁已写入并推送到 `agent/workbuddy/rw17-logrepairs-20261220`；未改动 C#，未触发 CI；**未完成游戏内读档验证**。

### 验证证据

- 日志：`Logs/Player.log`（2026-12-26 20:19–20:26）189 条 ERROR，其中 `OE_*` 相关 127 条。
- 存档引用：扫描 `Saves/*.rws`，旧存档（`新王国*.rws`、`不列颠尼亚.rws`、`Anomaly1.rws`、`Autosave-3/9.rws`）出现 `OE_LichBody`、`OE_CursingSight`、`OE_SubmissiveTouch`、`OE_LichesBodyPurist`、`OE_HemogenicNeverSleep/Eat`、`OE_VoiceLiches`、`OE_Male_LichHead_*`、`OE_Female_LichHead_*`、`Mote_OE_CursingSight_Effect`、`OE_CursingSight_Effect` 等 1.5 名称；最新自动存档已不含这些名称（空基因已在先前读档中被移除）。
- 新旧 def 清单：`1.5` 41 个 defName，`1.7` 36 个 defName；差异 29 个名称全部被本补丁覆盖或确认未被存档引用（`OE_AmalgamNever*`）。

### 下一步

1. 在游戏中读取 `新王国6.rws` 等旧存档，确认 `Player.log` 中上述 127 条 ERROR 消失、巫妖基因/能力/头颅/毛发恢复。
2. 如仍有遗漏名称，按同样方式补充别名。

### English

- Symptom: loading 1.5-era saves produced 52 `Could not load reference to ... named OE_*`, 4 `Removed null gene(s)`, then 62 `NullReferenceException`s from the VEF `Gene.ExposeData` patch on null genes (31 cross refs + 23 PostLoadInit + 8 `Gene_HemogenDrain`), plus 9 `Cannot register RimWorld.Ability (id=Ability_-1)` errors.
- Cause: the 1.7 folder of `Obsidia Expansion - Liches Xenotype` (`Mods/3318124376`) renamed every 1.5 defName (`OE_LichBody` → `OE_Liches_Body`, `OE_CursingSight` → `OE_Liches_CursingSight`, `OE_Female_LichHead_Average_A` → `OE_Female_Lich_Head_Average_A`, ...) and dropped genes such as `OE_HemogenicNever*` and `OE_LichesBodyPurist`; old saves still store the 1.5 names in `<def>`, `<furDef>` and `<headType>`.
- Change: added `RW17LogRepairs-1.7/Patches/ObsidiaLichesLegacyDefs.xml`, active only when the 1.7 `OE_Liches_Body` def exists:
  - adds legacy defNames as same-type `ParentName` aliases of the 1.7 defs for 6 genes, 3 abilities, 2 hediffs, 1 fur def, 2 effect defs and 10 head types;
  - restores the 5 deleted genes from their 1.5 definitions: `OE_LichesBodyPurist`, `OE_HemogenicNeverSleep/NeverEat/NeverRecreation/NeverComfort` (icons still exist under `Common/Textures/UI/Icons/Genes/`);
  - `About/About.xml` now loads after `ObsidiaExpansion.Xenos.Liches` and documents the fix.
- Status: XML patch written and pushed to `agent/workbuddy/rw17-logrepairs-20261220`; no C# change, CI not triggered; **in-game save-load verification not done yet**.

### Verification evidence

- Log: `Logs/Player.log` (2026-12-26 20:19–20:26), 189 ERROR lines, 127 of them `OE_*` related.
- Save references: scanned `Saves/*.rws`; old saves (`新王国*.rws`, `不列颠尼亚.rws`, `Anomaly1.rws`, `Autosave-3/9.rws`) contain 1.5 names such as `OE_LichBody`, `OE_CursingSight`, `OE_SubmissiveTouch`, `OE_LichesBodyPurist`, `OE_HemogenicNeverSleep/Eat`, `OE_VoiceLiches`, `OE_Male_LichHead_*`, `OE_Female_LichHead_*`, `Mote_OE_CursingSight_Effect`, `OE_CursingSight_Effect`; the newest autosaves no longer contain them (null genes were removed on earlier loads).
- Def inventory: 41 defNames in `1.5`, 36 in `1.7`; every one of the 29 differing names is covered by this patch or confirmed unreferenced by saves (`OE_AmalgamNever*`).

### Next steps

1. Load `新王国6.rws` (or another old save) in game and confirm the 127 `OE_*` ERROR lines disappear and lich genes/abilities/heads/fur are restored.
2. Add aliases if any further legacy names surface.
