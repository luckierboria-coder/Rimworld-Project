# MFSF — Medieval Fog of War & Stealth Framework

The user-approved project baseline is the repository-root [开发路径.md](../开发路径.md), including its final approval and supplemental requirements. The existing directory, assembly name and branch remain unchanged for continuity.

Unified tactical fog, symmetric stealth and non-omniscient combat targeting; lightweight patrols, staffed wall-penetrating lookout and nutrition-powered wall-penetrating watchcrow tower with alarms. All gameplay parameters configurable, bilingual UI, existing-save addition/removal as a release gate. No complex infiltration, new skills or modern security systems. MO optional.

The old MSF prototype is NOT a tested MFSF release. Its historical public RimRef 1.7.5028 build does not establish compatibility with exact target 1.7.9790. NNE is a design reference only.

## Current work

M0 architecture audit. `Source/Core/FactionVisibilityGrid.cs` is an independent experimental primitive for incremental coverage and exploration tracking, not integrated into game rendering or AI. Tests and current compilation are pending. Awaiting actual CAI 1.7, Total Fog, and Surveillance Shift packages for reference audits; do not claim compatibility.

## Build

```powershell
dotnet build Medieval-Stealth-Framework/Source/MedievalStealth.csproj -c Release
```

Existing .NET 10 / RimRef CI; exact local references via `-p:RimWorldReferenceDir=ABSOLUTE_PATH`. Read the root roadmap before making changes.
