# DBH Animal Portable Water / DBH 动物随身饮水补丁

Status: **0.1.0 candidate; native DBH 1.7 assembly API/IL audited, candidate build and in-game testing pending** (2026-12-14).
Target: RimWorld 1.7 / Dubs Bad Hygiene full version, MO-friendly. No new buildings or technologies.

## Scope / 规则
- Player-owned spawned, conscious, awake animals: when DBH's normal map drinking threshold is reached (thirst <=30%), directly consume one DBH_WaterBottle from own inventory without adding a job or path search.
- Ordinary player world caravans: at DBH's native thirst category (below 20%, including parched), consume own water first, then other living caravan members' carried water. Run before existing caravan thirst processing so a hydrated animal does not consume again. If no suitable portable water, keep the normal DBH water logic intact.
- Prefer treated over untreated water within each inventory; contaminated portable water only <=10% thirst (the upstream fallback is left untouched). This is a patch selection policy, not a guarantee that original DBH will never select contaminated water.
- Exactly one unit is detached and destroyed for each supplemental drink. Call DBH Need_Thirst.Drink with WaterExt.water and native SanitationUtil.ContaminationCheckDrinking. Do not call food ingestion, which may calculate a count from nutrition wanted. Do not directly set the need value, disable any existing need, or create water. Recache the caravan inventory after consuming.
- No automatic water packing, no map-wide inventory sharing, no VF-specific cargo or contained-pawn support, no new save data. Map-side shared caravan stock during formation is not included.

## Audited baseline / 源码与程序集
Upstream https://github.com/Dubwise56/Dubs-Bad-Hygiene exposes 1.7 definitions and compiled assemblies; original C# project not found. Pinned commit 96ec4b51efaf9ef4baa98aa832a8078be09d3f45; BadHygiene.dll Git blob ad03c6c3b1c28011697c586de5603115eed040f9.
About modVersion 3.2.3260. 1.7 XML: DBH_WaterBottle, WaterExt.water=1, SeekForThirst=true, CompContamination, DBHThirst/Need_Thirst.
Binary metadata and selected IL verified: Need_Thirst.NeedInterval(), Drink(float), get_CurCategory (Parched <=0, Thirsty <0.20), JobGiver_DrinkWater.MinLevel=0.30, HarmonyPatches_Thirst.IngestedPostfix's native hydration/contamination effects, Harmony_TrySatisfyPawnNeeds.Prefix's native caravan handling (including inventory recache and Thing.Ingested with nutrition wanted). The earlier 1.5 Water Source Fix in branch dbh-animal-water-source-fix deliberately preferred basins over inventory jobs to avoid animal job loops; this is a separate implementation with no added job. Do not distribute upstream DLL or decompiled code.

## Build / 编译
CI: .github/workflows/build-dbh-animal-portable-water.yml. Uses the existing RimWorld 1.7.5028 reference package and Harmony 3.0.0-rc.10 baseline, downloads pinned DBH DLL only as a compile reference, packages only our patch.
Local .NET 10 SDK example:
```powershell
dotnet build Source/DBHAnimalPortableWater.csproj -c Release "-p:RimWorldManaged=D:\RimWorld\RimWorldWin64_Data\Managed" "-p:HarmonyDll=D:\Mods\Harmony\1.7\Assemblies\0Harmony.dll" "-p:DBHDll=D:\Mods\DBH\1.7\Assemblies\BadHygiene.dll"
```
Copy About and Assemblies into a new Mods folder. Load after Harmony and DBH.

## Acceptance gate / 验收
1. Verify current installed RimWorld 1.7 and DBH assemblies match signatures, Harmony binds the map and per-pawn caravan hooks (batch prefix fallback only if needed).
2. Map animal carrying 1/10 bottles: only one bottle removed, thirst rises, hunger unaffected; sleeping/downed/frozen animal unchanged; no water -> original DBH behaviour.
3. World caravan animal with own water, water on another pack animal/human, empty stock, multiple thirsty animals, contaminated water; track count, native thirst progression and inventory recache.
4. Verify ordinary DBH water needs still work; no duplicate consumption, save/load, map-to-caravan transition and back. Observe logs and TPS.
5. Verify no side effects on humanlike or wild animals; no change to MO tech/production chain. VF cargo and forming-caravan shared stock are separate follow-up scope.
6. In-game verification remains required even after CI succeeds.
