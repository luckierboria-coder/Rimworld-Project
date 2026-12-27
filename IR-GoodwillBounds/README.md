# IR – Goodwill Bounds / 好感度上下限补丁 1.0.1
Load after Harmony and Infinity Faction Relationship (Continued) (`zal.infinityfactionrelation`). RimWorld 1.7.

## 功能 / Features
- 为 Infinity Faction Relationship 的无限制好感度加上可调上下限，默认 -100 / 100。
- 模组设置中可分别修改下限与上限（-1,000,000 至 1,000,000），带重置按钮。
- 好感度超过上限或低于下限时立即设为对应边界；修改设置后立即对全部派系生效。
- 同时作用于实际好感度存储与显示上限（`Faction.TryAffectGoodwillWith`、`Faction.ChangeGoodwill_Debug`、`Faction.TryMakeInitialRelationsWith`、`Faction.SetRelation`、`Faction.ExposeData`、`GoodwillSituationManager.GetMaxGoodwill`、`Faction.IsPlayerGoodwillMinimum`），并每 250 tick 做一次安全兜底。
- Adds adjustable lower/upper goodwill bounds on top of Infinity Faction Relationship (default -100 / 100). Out-of-range values are immediately clamped to the configured bound, including after loading a save and after changing settings. A 250-tick safety sweep covers direct field writes from other mods.

## 兼容性 / Compatibility
- 依赖 Harmony 与 Infinity Faction Relationship (Continued)，不修改上游文件。
- 好感度关系类型阈值仍为原版：<= -75 敌对，>= 75 盟友；若把上限设到 75 以下，派系将无法新变为盟友，若把下限设到 -75 以上，派系将无法新变为敌对。
- Relation kind thresholds stay vanilla (-75 hostile, 75 ally). Setting the maximum below 75 prevents factions from newly becoming allies; setting the minimum above -75 prevents them from newly becoming hostile.

## 更新记录 / Changelog
- 1.0.1：修复 `BoundsGameComponent` 构造函数签名。游戏通过 `Activator.CreateInstance(type, args)` 传入 `Game` 创建 `GameComponent`，无参构造会导致启动和读档时报 `Constructor on type 'IR_GoodwillBounds.BoundsGameComponent' not found`，组件无法注册、定时兜底不生效。现改为 `BoundsGameComponent(Game game)`（RimWorld 1.7 的 `GameComponent` 基类只有无参构造，不能写 `: base(game)`，否则编译报 CS1729），并在 `Game.FinalizeInit` 后缀中用 `new BoundsGameComponent(__instance)` 补挂。
- 1.0.1: Fixed the `BoundsGameComponent` constructor signature. RimWorld creates `GameComponent` instances through `Activator.CreateInstance(type, args)` with the `Game` argument, so the parameterless constructor caused `Constructor on type 'IR_GoodwillBounds.BoundsGameComponent' not found` on startup and save load, leaving the component unregistered and the periodic sweep inactive. It is now `BoundsGameComponent(Game game)` (the RimWorld 1.7 `GameComponent` base type only has a parameterless constructor, so `: base(game)` fails to compile with CS1729), and the `Game.FinalizeInit` postfix adds it via `new BoundsGameComponent(__instance)`.
