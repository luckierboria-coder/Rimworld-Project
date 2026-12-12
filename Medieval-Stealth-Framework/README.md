# Medieval Stealth Framework

RimWorld 1.7 bidirectional stealth framework with a medieval-first design.

## Status

M0 prototype scaffold. GitHub Actions compiled it successfully against the public RimRef 1.7.5028 reference. It is not yet runtime-tested, not yet verified against the user's exact RimWorld 1.7.9790 assemblies, and not yet declared compatible with a specific Medieval Overhaul release.

## Design constraints

- Both sides use the same perception model.
- NNE Stealth Framework Beta is a technical reference only; it is not a dependency.
- Medieval Overhaul is optional; the core assembly has no MO reference.
- No cameras, laser tripwires, hacking, SC gear or modern suppressor systems.
- The public CI reference defaults to RimRef 1.7.5028. This does not replace validation against the user's 1.7.9790 game assemblies.

Read the repository-root [开发路径.md](../开发路径.md) before changing this project.

## Build

From the repository root:

```powershell
dotnet build Medieval-Stealth-Framework/Source/MedievalStealth.csproj -c Release
```

The project imports `ci/rw17/RimWorld17.props` and targets .NET 10. Local exact references can be supplied using `-p:RimWorldReferenceDir=ABSOLUTE_PATH` according to `ci/rw17/README.md`.

## Current M0 scope

- Player sneak toggle and movement penalty.
- Per-Pawn observer state on each map.
- Symmetric visual detection with light, movement, vegetation, size, facing, distance, cover and line of sight.
- Minimal target-awareness gate in the standard attack target finder.
- Staggered observer updates and cell-neighborhood candidate scans.

Sound propagation, patrol AI, takedowns, body hiding, disguise and MO-specific content are later milestones.
