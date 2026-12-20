# Ra2Bunker Endpoint LOS Fix — RimWorld 1.7 port

Port of `Bunker-Endpoint-LOS-Fix-5.1` (V5.2 behavior) to RimWorld 1.7 / .NET 10.

- Preserves `Ra2_Bunker` `fillPercent` 0.75 through the 1.7 patch `1.7/Patches/BunkerFillRestore.xml`.
- `GenGrid.CanBeSeenOver(Building)` is patched so every `Ra2_Bunker` is opaque by default.
- Every `GenSight.LineOfSight` overload, `ShootLeanUtility.CellCanSeeCell` and `ShootLeanUtility.LeanShootingSourcesFromTo` get an endpoint scope; only a bunker occupying the current source or destination cell is exempt for that call.
- Built against `Krafs.Rimworld.Ref` 1.7.4985-unstable (Assembly-CSharp 1.7.9790.38077, matching the local 1.7.4985 game) and `Lib.Harmony` 3.0.0-rc.10 (Harmony 3).
- 1.7 API audit: all patched methods keep their 1.5/1.6 signatures; `CanBeSeenOver(cell, map)` and `CanBeSeenOverFast` still call `CanBeSeenOver(Building)`, and `LineOfSight` overloads still use `CanBeSeenOverFast` for intermediate cells. `CellCanSeeCell` and `LeanShootingSourcesFromTo` still call `CanBeSeenOver` directly.

Build: push and let `.github/workflows/build-rw17-dotnet.yml` compile this csproj via `ci/rw17/build-request.txt`; only the mod DLL is packaged. No reference DLL or Harmony binary is shipped.
