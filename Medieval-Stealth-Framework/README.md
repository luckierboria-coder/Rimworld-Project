# MFSF — Medieval Fog of War & Stealth Framework

The user-approved project baseline is the repository-root [开发路径.md](../开发路径.md), including its final approval and supplemental requirements. The existing directory, assembly name and branch remain unchanged for continuity.

Unified tactical fog, symmetric stealth and non-omniscient combat targeting; lightweight patrols, staffed wall-penetrating lookout and nutrition-powered wall-penetrating watchcrow tower with alarms. All gameplay parameters configurable, bilingual UI, existing-save addition/removal as a release gate. No complex infiltration, new skills or modern security systems. MO optional.

The old MSF prototype is NOT a tested MFSF release. Its historical public RimRef 1.7.5028 build does not establish compatibility with exact target 1.7.9790. NNE is a design reference only.

## Current work

M1/M2 foundation and experimental game integration, not a playable release. The frozen scope is in the root roadmap.

- FactionVisibilityGrid, SightMaskBuilder and MapSightRegistry provide incremental faction coverage, symmetric shadowcasting, penetrating disks, source lifetime, opacity invalidation and exploration bitset persistence.
- MSFSightMapComponent reads live map opacity in bounded slices, tracks Pawn sources in a round-robin, and uses vanilla FogGrid only as an optional initialization input. Wall/door/despawn lifecycle hooks do not modify original gameplay results.
- New: LocalPawnIndex is a sparse map-local spatial bucket index of sampled spawned faction Pawns; ordinary source masks use quantized orientation, configurable cone and near radius. Facilities remain omnidirectional unless explicitly configured.
- New: ContactBook records sampled detection progress, current confirmation and expiring last-known coordinates separately. MapComponent samples local hostile candidates using the source mask and environmental factors, without a second per-pair GenSight scan. It has no AI or render consumer yet. Body orientation is a preliminary model; contact samples and spatial entries may lag movement, and dense bucket occupancy and opacity backlog need additional scheduling work before runtime activation. Contacts are transient in this revision.
- Retired prototype detection loop, target postfix and sneak movement/UI hooks stay disabled until the replacement is ready. No changes to normal work or pathing; no watchtower/watchcrow defs yet.
- Earlier runtime adapter and exploration build run 48921547200 succeeded against public RimRef 1.7.5028. Current standalone tests 48922106882 and game build 48922119156 are tracked in the root roadmap. Actual target 1.7.9790 and in-game behavior remain unverified.
- Next: verify source/detection refresh latency and exact target API, integrate lightweight chunked fog rendering and object visibility, then safe candidate-level targeting and player/NPC sneak behavior. No installable package yet.

## Build

```powershell
dotnet build Medieval-Stealth-Framework/Source/MedievalStealth.csproj -c Release
```

Existing .NET 10 / RimRef CI; exact local references via `-p:RimWorldReferenceDir=ABSOLUTE_PATH`. Read the root roadmap before making changes.
