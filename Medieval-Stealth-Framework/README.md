# MFSF — Medieval Fog of War & Stealth Framework

The user-approved project baseline is the repository-root [开发路径.md](../开发路径.md), including its final approval and supplemental requirements. The existing directory, assembly name and branch remain unchanged for continuity.

Unified tactical fog, symmetric stealth and non-omniscient combat targeting; lightweight patrols, staffed wall-penetrating lookout and nutrition-powered wall-penetrating watchcrow tower with alarms. All gameplay parameters configurable, bilingual UI, existing-save addition/removal as a release gate. No complex infiltration, new skills or modern security systems. MO optional.

The old MSF prototype is NOT a tested MFSF release. Its historical public RimRef 1.7.5028 build does not establish compatibility with exact target 1.7.9790. NNE is a design reference only.

## Current work

M1/M2 foundation and initial runtime adapter, not a playable release. See root roadmap and `docs/M0-reference-audit.md`.

- `FactionVisibilityGrid.cs`: incremental faction coverage, exploration flags, dirty-cell FIFO, compact exploration bitset and sliced restore.
- `SightMaskBuilder.cs`: symmetric shadowcasting and penetrating disk, pure data.
- `MapSightRegistry.cs`: cached source lifecycle, local opacity invalidation and bounded FIFO refresh.
- `MSFSightMapComponent.cs`: reads live map building opacity in slices, tracks Pawn sources by a bounded round-robin budget, reconciles invalid sources, exposes read-only visibility and future facility registration. Stores only player exploration in a dimension-tagged primitive string; vanilla FogGrid is only read to seed existing exploration. Current visibility is rebuilt, not persisted. Runtime budget defaults are preliminary and serialized in settings; full UI is pending.
- `Patch_SightLifecycle.cs`: optional cover registration/deregistration, door reachability and Pawn despawn event hooks. Bounded opacity polling and source reconciliation are fallbacks, not a guarantee of timely updates for unhooked mods.
- Retired prototype detection loop, attack-target postfix, sneak gizmo and movement penalty disabled until the unified detection implementation is ready. No change to normal work or pathing.
- Standalone scan/registry tests: runs 48920549079 and 48920758448 succeeded. Public RimRef game builds through the initial runtime adapter and retired-hook cleanup: runs 48920776462, 48921248414 and 48921351980 succeeded. Latest exploration persistence tests/build: 48921543516 / 48921547200; see root roadmap for final status.
- Pending: actual game execution, exact target API/hook verification, directional geometry and local hostile candidate index, detection/intelligence, fog rendering, facilities, all settings UI, save addition/removal tests and performance profiling. No installable test package yet.

## Build

```powershell
dotnet build Medieval-Stealth-Framework/Source/MedievalStealth.csproj -c Release
```

Existing .NET 10 / RimRef CI; exact local references via `-p:RimWorldReferenceDir=ABSOLUTE_PATH`. Read the root roadmap before making changes.
