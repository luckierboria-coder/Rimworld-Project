# Water Movement Realism Patch

Target: RimWorld **1.7.5025**  
Dependency: **No More Waterwalking** (`satpyn.deepswimming`) + Harmony  
Version: **0.1.0 source prototype**

## Intended behavior

1. `WaterOceanDeep` is `Impassable`, so pawns cannot path through deep ocean.
2. Pawns standing in No More Waterwalking deep/chest-deep swimming terrain cannot initiate melee attacks. Both `Verb.CanHitTargetFrom` and `Verb.TryStartCastOn` are guarded for `Verb_MeleeAttack` subclasses.
3. Shallow water behavior is unchanged.
4. No More Waterwalking's movement cost, rendering, and swimming logic are not modified.

## Build

Build against the exact game installation used for testing:

```powershell
$env:RIMWORLD_MANAGED_DIR = "C:\Path\To\RimWorld\RimWorldWin64_Data\Managed"
$env:RIMWORLD_HARMONY_DLL = "C:\Path\To\RimWorld\Mods\Harmony\Current\Assemblies\0Harmony.dll"
dotnet build .\Source\WaterMovementRealismPatch\WaterMovementRealismPatch.csproj -c Release
```

The project targets .NET 10 and writes the assembly to `Assemblies/`.

## Verification status

This is a source prototype, not a tested release. The current execution environment has no .NET SDK/compiler and cannot run RimWorld. Before release, verify:

- The `WaterOceanDeep` Def is found by the XML patch and is impassable in-game.
- Pawns in deep and chest-deep water cannot issue melee attacks, counterattack, or continue an already-started melee job.
- Pawns on land and in shallow water retain melee behavior.
- CE melee verbs and modded `Verb_MeleeAttack` subclasses are covered.
- No Harmony signature conflicts with the installed No More Waterwalking version.

The patch intentionally guards the verb execution entry points; a separate Job/ThinkTree cancellation patch may be added if testing shows pawns remain stuck repeatedly attempting an invalid melee job.
