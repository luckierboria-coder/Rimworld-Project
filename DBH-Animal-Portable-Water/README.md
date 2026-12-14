# DBH Animal Portable Water / DBH 动物随身饮水补丁

Status: **0.1.0 source prototype, not compiled, not game-tested** (2026-12-14).
Target: RimWorld 1.7 / Dubs Bad Hygiene full version; MO-friendly, no new buildings or technologies.

## Scope / 规则
- Player-owned spawned, conscious animals: if DBH says thirsty (or need <=20%), drink one real DBH_WaterBottle from own inventory without a new job or path search.
- Ordinary player world caravans: after original needs processing, check remaining thirsty animals; own inventory first, then other living caravan members' inventory.
- Prefer treated over untreated water within each inventory, contaminated only <=10% thirst. Preserve DBH native ingestion and contamination effect; no direct need refill. Do not disable natural water, hunger, or any existing DBH need. One bottle max per supplemental call. No auto packing, no map-wide sharing, no VF-specific cargo/contained pawn support in this prototype.
- No new save data, no DBH/game DLL redistribution. Save compatibility still needs runtime testing.

## Audit / 已核实
Upstream https://github.com/Dubwise56/Dubs-Bad-Hygiene (About modVersion 3.2.3260, supports 1.7) exposes XML defs and compiled assemblies, not verified original C# source. 1.7 XML defines DBH_WaterBottle with WaterExt water=1, SeekForThirst=true, CompContamination, and DBHThirst Need_Thirst. The public GPL-3.0 VehicleThirstFix repository (https://github.com/TheSpaceMoth/SM_VehicleThirstFix) confirms older API names and use of native Thing.Ingested in caravans. This prototype is independent code, not a copy of that patch. Exact 1.7 DBH IL and current RimWorld signatures remain unaudited.

## Build / 编译
Use existing 1.7 build references, .NET 10 SDK:
```powershell
dotnet build Source/DBHAnimalPortableWater.csproj -c Release "-p:RimWorldManaged=D:\RimWorld\RimWorldWin64_Data\Managed" "-p:HarmonyDll=D:\Mods\Harmony\1.7\Assemblies\0Harmony.dll" "-p:DBHDll=D:\Mods\DBH\1.7\Assemblies\BadHygiene.dll"
```
Example paths only. Copy About and Assemblies (compiled DLL) into a new Mods folder. Load after Harmony and DBH.

## Acceptance gate / 验收
1. Verify latest installed DBH Need_Thirst.NeedInterval and Caravan_NeedsTracker.TrySatisfyPawnsNeeds, native ingestion hook and animal eligibility from assemblies.
2. Map animal carrying 1/10 bottles: only one bottle removed, thirst rises, hunger unaffected; sleeping/downed animal unchanged; no water -> original DBH behaviour.
3. Ordinary caravan animal with own water, water on another pack animal/human, empty stock, multiple thirsty animals, contaminated water; track exact count and native thirst progression.
4. Verify DBH already satisfied thirst -> no duplicate consumption, save/load, map-to-caravan transition and back. Observe logs and TPS.
5. Verify no side effects on humanlike or wild animals. VF cargo and forming-caravan shared stock on maps are separate follow-up scope.
6. Do not publish as game-ready until compile and runtime acceptance pass. Current source has not passed either.
