# Water Movement Realism - Large Pawn Melee Compatibility

Target: RimWorld 1.7.5025  
Dependencies: Harmony, No More Waterwalking, and the original Water Movement Realism Patch 0.1.0  
Version: 0.1.0 development build

## Behavior

- Applies only to pawns whose rotated occupied footprint is larger than 1x1.
- Evaluates each cell in the attacker's actual occupied rectangle independently.
- A deep-water / chest-deep-water / deep-ocean cell cannot serve as a melee attack origin.
- A target is melee-valid when at least one dry/otherwise melee-allowed attacker footprint cell is orthogonally or diagonally adjacent to the target's occupied footprint.
- Diagonal adjacency is included (8-way), but a water-occupied attacker cell never grants an attack.
- 1x1 pawns are left to the original WMRP behavior.
- Does not alter movement, pathfinding, ranged attacks, bridge terrain, or swimming visuals.

The detector resolves `DeepSwimmingUtility.IsDeepOrChestDeepWater(TerrainDef)` reflectively, matching the original WMRP integration, with a defName fallback for deep ocean and known deep-water defs.

## Important implementation note

This is a first development build. It patches the same melee validation/cast entry points as WMRP and runs before the original WMRP prefix for multi-cell pawns, so the original center-cell-only restriction cannot incorrectly veto an otherwise legal edge-cell attack. Runtime validation with the user's complete mod list is still required.