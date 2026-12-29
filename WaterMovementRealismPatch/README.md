# Water Movement Realism Patch

Target: RimWorld **1.7.5025**  
Dependency: **No More Waterwalking 1.0.3** (`satpyn.deepswimming`) + Harmony  
Version: **0.1.2 test build; 0.1.0 validated baseline, 0.1.1 Large Pawns user-confirmed with bridge regression**

## Implemented

1. `WaterOceanDeep` is explicitly set to `Impassable`, counteracting No More Waterwalking's `WaterDeepBase` passability override.
2. Swimming pawns on deep/chest-deep water are blocked from melee target validation, cast start, and melee hit execution.
3. Shallow-water behavior and the original swimming movement/rendering implementation are left unchanged.

The No More Waterwalking assembly was inspected at the metadata/string level. It contains `DeepSwimmingUtility.IsDeepOrChestDeepWater(TerrainDef)`, and its own Harmony patches include `Verb.CanHitTargetFrom` and `Verb.TryStartCastOn`. This patch resolves that utility reflectively instead of relying solely on terrain-name heuristics.

## Build

GitHub Actions run **51702440774** succeeded on 2026-12-25. It compiled this project using the shared RimWorld 1.7 .NET 10 workflow with `Krafs.Rimworld.Ref` **1.7.5025** and `Lib.Harmony` **3.0.0-rc.2** compile references.

- [GitHub Actions build run](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/51702440774)
- The run's `rw17-build` artifact contains the compiled DLL and PDB.
- An installable test ZIP is archived in the private ChatGPT Library under `/RimWorld/Mods/WaterMovementRealismPatch-0.1.0-GITHUB-ACTIONS-BUILD.zip`.

## Runtime validation

**User-tested successfully in RimWorld 1.7.5025.** The user reports that the 0.1.0 patch works perfectly in-game. Treat this version as the validated baseline for future changes.

The initial test covered the intended combined behavior: deep ocean impassability and swimming combat restrictions while retaining the original No More Waterwalking movement/rendering behavior. Further regression tests should be repeated after any changes, especially for CE and other combat mods.

## 0.1.1 integration / 集成

Optional Large Pawns 0.26.1 support uses its dynamic effective footprint and denies wet-facing melee contact, including diagonal corners. Original 0.1.0 water classification and ocean patch retained. No separate add-on required. The 0.1.1 build is compiled, not game-validated; see [progress / 进度](PROGRESS.md).

可选支持 Large Pawns 0.26.1，使用其动态有效占地，拒绝湿格对应的近战接触（包括斜向角格）。保留 0.1.0 水域分类与深海补丁。无需独立兼容补丁。0.1.1 已编译，未经过游戏验证，见进度。

## 中文：0.1.0 基线记录
目标 RimWorld 1.7.5025，前置 No More Waterwalking 1.0.3（satpyn.deepswimming）与 Harmony。深海不可通行；深水或齐胸深水近战限制；浅水及原游泳移动、视觉不变。原补丁通过反射调用 DeepSwimmingUtility.IsDeepOrChestDeepWater(TerrainDef)，避免只用地形名称推断。2026-12-25 CI run 51702440774 编译成功；用户实际游戏验证通过，作为后续基线。编译引用请求 Krafs.Rimworld.Ref 1.7.5025、Lib.Harmony 3.0.0-rc.2；0.1.1 的实际引用见进度。在 CE 和其他战斗 Mod 下仍须重新回归验证。

## 0.1.2 SDBridge / 吊桥修复
User-confirmed Large Pawns behavior in 0.1.1 is preserved. Exact SDBridge fake-water terrain prefix is excluded from the water restriction, and the original NMW compatibility hooks are reused if the earlier patch is absent. In-game bridge verification remains pending.

保留 0.1.1 用户验证有效的大型 Pawn 限制。明确排除 SDBridge 假水地形前缀；旧兼容补丁未加载时复用原 NMW 接口修复。吊桥回归仍需游戏验证。
