# World Settlement Cleaner

## 中文

### 用途
为 RimWorld 1.7 提供世界地图开发者操作，批量清理派系定居点。它只处理 `Settlement` 世界对象，不删除任务地点、古代遗迹、营地、玩家定居点或其他非定居点世界对象。

### 操作
开启开发者模式，在世界地图或地图游戏状态下打开 Debug Actions Menu，搜索 `World`：

- **Delete hostile faction settlements (keep neutral)**：删除敌对派系定居点，保留中立及盟友定居点。
- **Delete ALL non-player faction settlements**：删除所有非玩家派系定居点，包括中立及盟友定居点。

执行前会显示目标数量、删除范围，并要求二次确认。删除后不能通过本 Mod 撤销；需要恢复时只能载入备份存档。

### 安装
将整个 `World-Settlement-Cleaner` 文件夹放入 RimWorld 的 Mods 目录。源码编译后 DLL 应位于 `1.7/Assemblies/WorldSettlementCleaner.dll`。

### 当前状态
源码已通过 RimWorld 1.7.4985 CI 编译（0 warning / 0 error），并验证 DLL 输出路径。尚未进行游戏内验证；请先在测试存档安装验证。

## English

### Purpose
Developer actions for RimWorld 1.7 to bulk-remove faction settlements from the world map. The mod targets only `Settlement` world objects. Quest sites, ancient ruins, camps, player settlements and all other non-settlement world objects are excluded.

### Actions
Enable Development Mode, open the Debug Actions Menu while in a world/map game state, and search for `World`:

- **Delete hostile faction settlements (keep neutral)**: removes hostile faction settlements while preserving neutral and allied settlements.
- **Delete ALL non-player faction settlements**: removes settlements belonging to every non-player faction, including neutral and allied factions.

A confirmation dialog reports the target count and deletion scope before making changes. The operation cannot be undone by this mod; load a backup save to restore deleted settlements.

### Installation
Place the complete `World-Settlement-Cleaner` folder in the RimWorld Mods directory. After compiling, the assembly belongs at `1.7/Assemblies/WorldSettlementCleaner.dll`.

### Current status
Source has passed CI compilation against RimWorld 1.7.4985 (0 warnings / 0 errors), and the DLL output path was verified. In-game validation is still pending; test on a copied save before use.
