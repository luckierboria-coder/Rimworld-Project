# World Settlement Cleaner Agent Guide

## 中文
- 本项目是 RimWorld 1.7 的小型开发者工具 Mod。
- 唯一源码入口：`Source/WorldSettlementCleaner.cs`。
- 必须保持操作范围仅限 `RimWorld.Planet.Settlement`；不得通过删除整个 faction、清空 WorldObjectsHolder 或批量删除非 Settlement 对象实现。
- 玩家派系定居点必须保留。
- 两个动作分别为“仅敌对派系”和“所有非玩家派系（含中立/盟友）”，执行前必须二次确认并报告数量。
- 不得自动删除任务地点、古代遗迹、营地、任务目标或其他非定居点世界对象。
- 编译与游戏验证状态必须如实记录；未实测不得标记完成。

## English
- This is a small RimWorld 1.7 developer utility mod.
- Sole source entry: `Source/WorldSettlementCleaner.cs`.
- The deletion scope must remain limited to `RimWorld.Planet.Settlement`. Never delete whole factions, clear the WorldObjectsHolder, or remove non-Settlement world objects.
- Player-faction settlements must always be preserved.
- Provide separate actions for hostile factions only and all non-player factions (including neutral/allied factions). Both require confirmation and show the target count.
- Never automatically delete quest sites, ancient ruins, camps, quest targets or other non-settlement world objects.
- Report compilation and in-game validation accurately; do not mark complete without runtime testing.
