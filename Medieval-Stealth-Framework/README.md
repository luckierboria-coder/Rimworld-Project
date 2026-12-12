# MFSF — Medieval Fog of War & Stealth Framework

The user-approved project baseline is the repository-root [开发路径.md](../开发路径.md), including its final approval and supplemental requirements. The existing directory, assembly name and branch remain unchanged for continuity.

Unified tactical fog, symmetric stealth and non-omniscient combat targeting; lightweight patrols, staffed wall-penetrating lookout and nutrition-powered wall-penetrating watchcrow tower with alarms. All gameplay parameters configurable, bilingual UI, existing-save addition/removal as a release gate. No complex infiltration, new skills or modern security systems. MO optional.

The old MSF prototype is NOT a tested MFSF release. Its historical public RimRef 1.7.5028 build does not establish compatibility with exact target 1.7.9790. NNE is a design reference only.

## Current work

M0 architecture / M1-M2 foundational implementation, not yet connected to RimWorld runtime. Reference archives were received and reviewed (see `docs/M0-reference-audit.md`).

- `FactionVisibilityGrid.cs`: incremental per-faction coverage, exploration flags and FIFO dirty cells.
- `SightMaskBuilder.cs`: independent integer-slope symmetric shadowcasting and clipped penetrating disk. No background threads or per-cell game LOS calls.
- `MapSightRegistry.cs`: source lifecycle, per-faction coverage, unchanged-source no-op, local opacity invalidation and bounded FIFO refresh. Pure data, single main thread. Runtime event adapters and movement budgets are not implemented; ordinary sight geometry still needs directional filtering, actual 1.7 wall/door/roof semantics and target detection.
- Standalone grid/sight-mask tests passed in run 48920549079; assembly build using public RimRef passed in run 48920586418. Latest registry tests and assembly build have been requested, results tracked in the root roadmap.
- None of these results constitute an in-game benchmark or save compatibility test. No test installation package at this stage.

## Build

```powershell
dotnet build Medieval-Stealth-Framework/Source/MedievalStealth.csproj -c Release
```

Existing .NET 10 / RimRef CI; exact local references via `-p:RimWorldReferenceDir=ABSOLUTE_PATH`. Read the root roadmap before making changes.
