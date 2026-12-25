# Water Movement Realism Patch

Target: RimWorld **1.7.5025**  
Dependency: **No More Waterwalking 1.0.3** (`satpyn.deepswimming`) + Harmony  
Version: **0.1.0 compiled test build**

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

## Not yet runtime-validated

Compilation success is not proof of in-game behavior. Test in RimWorld 1.7.5025 with No More Waterwalking 1.0.3 and CE:

- Ocean tiles are impassable in pathfinding and raids/caravans cannot route across them.
- Pawn cannot initiate melee, counterattack, or land a strike while swimming.
- An already-running melee job exits cleanly instead of repeatedly retrying.
- Shallow-water combat remains unchanged.
- CE melee verbs and modded melee subclasses are covered.

If an active melee job remains stuck after its verb is denied, add a narrowly scoped job interruption patch based on observed runtime behavior.
