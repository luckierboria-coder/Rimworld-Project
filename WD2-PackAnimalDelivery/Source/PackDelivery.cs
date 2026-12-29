using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace WD2.PackAnimalDelivery;

// Explicit early load evidence; retain the proven static-startup path as a backup.
public sealed class PackDeliveryMod : Mod
{
    public PackDeliveryMod(ModContentPack content) : base(content)
    {
        Log.Message("[WD2 Pack Delivery] 0.1.7: Mod assembly loaded; delivery initialization scheduled.");
        LongEventHandler.ExecuteWhenFinished(() => PackDelivery.Install());
    }
}

/// <summary>
/// Redirect only the placement of items during WD2's ground arrival handler.
/// WD2 remains responsible for constructing every Thing, including uniques,
/// quality, stuff, appearance and stack counts, as well as arrival messages.
/// VEF owns the map-side travel/unload/exit AI and its save data.
/// </summary>
[StaticConstructorOnStartup]
internal static class PackDelivery
{
    private const string Id = "allen.wd2.packanimaldelivery";
    private const string Tag = "[WD2 Pack Delivery] ";
    private static bool installed;
    private static bool installAttempted;
    private static bool doorInstalled;
    private static bool ropeHooksInstalled;
    private static readonly ConcurrentDictionary<Type, bool> ordinaryDoorTypes = new();
    private static ConstructorInfo lordConstructor;
    private static FieldInfo originField;
    private static HediffDef carrierMarkerDef;
    private const string CarrierMarkerDefName = "WD2PackAnimalDelivery_CarrierMarker";
    private const string OutpostUnloadSpotDefName = "WD2PackAnimalDelivery_OutpostUnloadSpot";
    [ThreadStatic] private static DeliveryScope active;

    static PackDelivery() => Install();

    internal static void Install()
    {
        if (installAttempted) return;
        installAttempted = true;
        try
        {
            Type actions = AccessTools.TypeByName("TSA_WorldDomination.WorldActions_Traveler");
            Type delivery = AccessTools.TypeByName("TSA_WorldDomination.WorldObject_Traveler_Outpost_Delivery");
            Type lordType = AccessTools.TypeByName("Outposts.LordJob_Deliver");
            if (actions == null || delivery == null || lordType == null || !typeof(LordJob).IsAssignableFrom(lordType))
                throw new InvalidOperationException("WD2 or VEF delivery types were not found.");

            MethodInfo ground = AccessTools.Method(actions, "ExecuteOutpostDeliveryColonyCaravan", new[] { delivery, typeof(MapParent) });
            MethodInfo place = AccessTools.Method(actions, "TryPlaceDeliveryThing", new[] {
                typeof(Thing), typeof(IntVec3).MakeByRefType(), typeof(Map), typeof(IntVec3), typeof(List<Thing>), typeof(bool)
            });
            lordConstructor = lordType.GetConstructor(new[] { typeof(IntVec3) });
            originField = AccessTools.Field(delivery, "originObject");
            if (ground == null || !ground.IsStatic || ground.ReturnType != typeof(void) ||
                place == null || !place.IsStatic || place.ReturnType != typeof(bool) || lordConstructor == null)
                throw new InvalidOperationException("Unsupported WD2/VEF method signature; no delivery replacement enabled.");

            var harmony = new Harmony(Id);
            // Patch the sink first. Until installed=true and a valid arrival scope
            // exists, it always runs the original method unchanged.
            harmony.Patch(place, prefix: Hook(nameof(RouteCargo)));
            harmony.Patch(ground, prefix: Hook(nameof(BeginArrival)), finalizer: Hook(nameof(EndArrival)));
            installed = true;
            Log.Warning(Tag + "0.1.7: ground delivery hooks installed; VEF LordJob_Deliver available (diagnostic build).");
        }
        catch (Exception ex)
        {
            installed = false;
            Log.Error(Tag + "Ground delivery disabled; WD2 original delivery remains active. " + ex);
        }
        if (installed) InstallDoorHooks();
        if (installed) InstallRopeHooks();
    }

    // Door compatibility is optional. Never disable the known-working ground
    // delivery hooks because a newer/older engine has a different door API.
    private static void InstallDoorHooks()
    {
        try
        {
            carrierMarkerDef = DefDatabase<HediffDef>.GetNamedSilentFail(CarrierMarkerDefName);
            if (carrierMarkerDef == null)
                throw new InvalidOperationException("Carrier marker Def not loaded.");
            var door = AccessTools.Method(typeof(Building_Door), "PawnCanOpen", new[] { typeof(Pawn) });
            var despawn = AccessTools.Method(typeof(Pawn), "DeSpawn", new[] { typeof(DestroyMode) });
            if (door == null || door.IsStatic || door.ReturnType != typeof(bool))
                throw new InvalidOperationException("PawnCanOpen(Pawn) signature not found.");
            if (despawn == null || despawn.IsStatic || despawn.ReturnType != typeof(void))
                throw new InvalidOperationException("Pawn.DeSpawn(DestroyMode) signature not found.");
            var harmony = new Harmony(Id + ".doors");
            harmony.Patch(despawn, postfix: Hook(nameof(RemoveCarrierMarkerOnDespawn)));
            harmony.Patch(door, postfix: Hook(nameof(AllowDeliveryCarrierDoorAccess)));
            // Core door access is now live. Anything below is an optional
            // engine-specific extra and must never disable these two hooks.
            doorInstalled = true;
            // The engine also exposes native multi-tile doors. Only patch a
            // method actually declared on that type: an inherited
            // Building_Door.PawnCanOpen is already covered by the hook above,
            // and Harmony 3 rejects patching non-declared members.
            try
            {
                var wideDoorType = AccessTools.TypeByName("RimWorld.Building_MultiTileDoor") ?? AccessTools.TypeByName("Verse.Building_MultiTileDoor");
                if (wideDoorType != null && wideDoorType != typeof(Building_Door) && typeof(Building_Door).IsAssignableFrom(wideDoorType))
                {
                    var wideDoor = AccessTools.DeclaredMethod(wideDoorType, "PawnCanOpen", new[] { typeof(Pawn) });
                    if (wideDoor != null && wideDoor.DeclaringType == wideDoorType && wideDoor != door &&
                        !wideDoor.IsStatic && wideDoor.ReturnType == typeof(bool) &&
                        wideDoor.DeclaringType.Assembly == typeof(Building_Door).Assembly)
                    {
                        harmony.Patch(wideDoor, postfix: Hook(nameof(AllowDeliveryCarrierDoorAccess)));
                        Log.Message(Tag + "0.1.7: patched declared PawnCanOpen override on " + wideDoorType.FullName + ".");
                    }
                }
            }
            catch (Exception wideEx)
            {
                Log.Warning(Tag + "Optional multi-tile door hook skipped; inherited Building_Door hook remains active. " + wideEx.Message);
            }
            Log.Warning(Tag + "0.1.7: temporary carrier door hooks installed (diagnostic build).");
        }
        catch (Exception ex)
        {
            doorInstalled = false;
            Log.Warning(Tag + "Door access disabled; ground delivery remains active. " + ex);
        }
    }

    // Temporary carriers are driven by VEF's LordJob_Deliver. Vanilla rope
    // work (autonomous hauling to pens/hitching posts, direct "rope" orders
    // and caravan gathering) would interrupt that job and strand the shipment,
    // so live carriers are excluded from all rope management.
    private static void InstallRopeHooks()
    {
        try
        {
            var harmony = new Harmony(Id + ".rope");
            int patched = 0;

            MethodInfo managed = AccessTools.Method(typeof(AnimalPenUtility), "NeedsToBeManagedByRope", new[] { typeof(Pawn) });
            if (managed != null && managed.IsStatic && managed.ReturnType == typeof(bool))
            {
                harmony.Patch(managed, prefix: Hook(nameof(ExcludeCarrierFromRopeManagement)));
                patched++;
            }

            // Drives both direct "rope to pen/hitching post" orders and autonomous handling work.
            MethodInfo takeToPen = AccessTools.Method(typeof(WorkGiver_TakeToPen), "JobOnThing", new[] { typeof(Pawn), typeof(Thing), typeof(bool) });
            if (takeToPen != null && !takeToPen.IsStatic && takeToPen.ReturnType == typeof(Job))
            {
                harmony.Patch(takeToPen, prefix: Hook(nameof(SkipCarrierRopeWork)));
                patched++;
            }

            // Opportunistic roping of nearby animals while a rope job is running.
            if (PatchOpportunisticRopeHook(harmony, typeof(JobDriver_RopeToPen))) patched++;
            if (PatchOpportunisticRopeHook(harmony, typeof(JobDriver_RopeRoamerToHitchingPost))) patched++;

            // Hard stop: never attach a rope to a carrier, and never tie a carrier to a spot.
            MethodInfo ropePawn = AccessTools.Method(typeof(Pawn_RopeTracker), "RopePawn", new[] { typeof(Pawn) });
            if (ropePawn != null && !ropePawn.IsStatic && ropePawn.ReturnType == typeof(void))
            {
                harmony.Patch(ropePawn, prefix: Hook(nameof(BlockRopingCarrier)));
                patched++;
            }

            MethodInfo ropeToSpot = AccessTools.Method(typeof(Pawn_RopeTracker), "RopeToSpot", new[] { typeof(IntVec3) });
            if (ropeToSpot != null && !ropeToSpot.IsStatic && ropeToSpot.ReturnType == typeof(void))
            {
                harmony.Patch(ropeToSpot, prefix: Hook(nameof(BlockTyingCarrierToSpot)));
                patched++;
            }

            // Caravan gathering must not assign colonists to rope carriers either.
            MethodInfo canRoper = AccessTools.Method(typeof(GatherAnimalsAndSlavesForCaravanUtility), "CanRoperTakeAnimalToDest", new[] { typeof(Pawn), typeof(Pawn), typeof(IntVec3) });
            if (canRoper != null && canRoper.IsStatic && canRoper.ReturnType == typeof(bool))
            {
                harmony.Patch(canRoper, prefix: Hook(nameof(BlockCarrierCaravanRoping)));
                patched++;
            }

            ropeHooksInstalled = patched > 0;
            if (patched == 7)
                Log.Warning(Tag + "0.1.7: temporary carrier rope-block hooks installed (" + patched + " hooks).");
            else
                Log.Warning(Tag + "0.1.7: partial temporary carrier rope-block hooks installed (" + patched + "/7); remaining rope paths stay vanilla.");
        }
        catch (Exception ex)
        {
            ropeHooksInstalled = false;
            Log.Warning(Tag + "Carrier rope-block hooks unavailable; delivery remains active. " + ex);
        }
    }

    private static bool PatchOpportunisticRopeHook(Harmony harmony, Type driverType)
    {
        try
        {
            MethodInfo method = AccessTools.DeclaredMethod(driverType, "ShouldOpportunisticallyRopeAnimal", new[] { typeof(Pawn) });
            if (method == null || method.IsStatic || method.ReturnType != typeof(bool)) return false;
            harmony.Patch(method, prefix: Hook(nameof(SkipCarrierOpportunisticRoping)));
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning(Tag + "Optional opportunistic-rope hook skipped for " + driverType.FullName + ": " + ex.Message);
            return false;
        }
    }

    private static bool IsLiveCarrier(Pawn pawn) => pawn != null && !pawn.Destroyed && HasMarker(pawn);

    private static bool ExcludeCarrierFromRopeManagement(Pawn __0, ref bool __result)
    {
        if (!IsLiveCarrier(__0)) return true;
        __result = false;
        return false;
    }

    private static bool SkipCarrierRopeWork(Thing __1, ref Job __result)
    {
        if (!(__1 is Pawn animal) || !IsLiveCarrier(animal)) return true;
        __result = null;
        return false;
    }

    private static bool SkipCarrierOpportunisticRoping(Pawn __0, ref bool __result)
    {
        if (!IsLiveCarrier(__0)) return true;
        __result = false;
        return false;
    }

    private static bool BlockRopingCarrier(Pawn __0) => !IsLiveCarrier(__0);

    private static bool BlockTyingCarrierToSpot(Pawn_RopeTracker __instance)
    {
        if (__instance == null) return true;
        Pawn animal = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();
        return !IsLiveCarrier(animal);
    }

    private static bool BlockCarrierCaravanRoping(Pawn __1, ref bool __result)
    {
        if (!IsLiveCarrier(__1)) return true;
        __result = false;
        return false;
    }

    private static HarmonyMethod Hook(string name) => new HarmonyMethod(AccessTools.Method(typeof(PackDelivery), name));

    /// <summary>
    /// Only this mod's temporary delivery animals may open doors that inherit vanilla access rules
    /// belonging to the player or unclaimed. The marker is hidden and removed as
    /// soon as the pawn despawns, so normal animals retain vanilla door behavior.
    /// </summary>
    private static void AllowDeliveryCarrierDoorAccess(Building_Door __instance, Pawn __0, ref bool __result)
    {
        if (!doorInstalled || __result || __instance == null || __0 == null || !HasMarker(__0))
            return;
        if (!__instance.Spawned || !__0.Spawned || __instance.Map != __0.Map)
            return;
        if (__0.Faction != Faction.OfPlayer || __0.Map == null || !__0.Map.IsPlayerHome)
            return;
        if (__instance.Faction != null && __instance.Faction != Faction.OfPlayer)
            return;
        // Preserve explicit forbidden doors and mod-specific overrides. A door
        // inheriting the vanilla permission method is not custom access control,
        // even if its class/graphic is from a content mod (including wide gates).
        if (__instance.TryGetComp<CompForbiddable>()?.Forbidden == true ||
            !ordinaryDoorTypes.GetOrAdd(__instance.GetType(), IsOrdinaryDoorType))
        {
            if (active != null)
                active.DeniedDoorType ??= __instance.def.defName + "/" + __instance.GetType().FullName;
            return;
        }
        __result = true;
        if (active != null) active.DoorGrants++;
    }

    private static bool IsOrdinaryDoorType(Type type)
    {
        MethodInfo permission = AccessTools.Method(type, "PawnCanOpen", new[] { typeof(Pawn) });
        // Do not override a custom access-control method from another assembly.
        return permission != null && permission.DeclaringType?.Assembly == typeof(Building_Door).Assembly;
    }

    private static void RemoveCarrierMarkerOnDespawn(Pawn __instance)
    {
        if (carrierMarkerDef == null || __instance?.health?.hediffSet == null)
            return;

        Hediff marker = __instance.health.hediffSet.GetFirstHediffOfDef(carrierMarkerDef);
        if (marker != null)
            __instance.health.RemoveHediff(marker);
    }

    private sealed class DeliveryScope
    {
        internal Map Map;
        internal MapParent Destination;
        internal WorldObject Origin;
        internal Pawn Animal;
        internal bool CarrierAttempted;
        internal bool Warned;
        internal int CargoTransfers;
        internal int DoorGrants;
        internal string DeniedDoorType;
    }

    // The original handler is not skipped. Its own cargo consumption and
    // notification logic runs unmodified, with TryPlaceDeliveryThing redirected.
    private static void BeginArrival(object __0, MapParent __1, out DeliveryScope __state)
    {
        __state = active;
        active = null;
        if (!installed) return;
        try
        {
            Map map = __1?.Map;
            if (map == null || !map.IsPlayerHome || __1.Faction != Faction.OfPlayer)
            {
                Log.Message(Tag + "Ground arrival not eligible: destination is not a loaded player home map.");
                return;
            }
            string biome = map.Biome?.defName ?? "";
            if (biome.IndexOf("space", StringComparison.OrdinalIgnoreCase) >= 0 ||
                biome.IndexOf("vacuum", StringComparison.OrdinalIgnoreCase) >= 0 ||
                biome.IndexOf("asteroid", StringComparison.OrdinalIgnoreCase) >= 0) return;
            active = new DeliveryScope
            {
                Map = map,
                Destination = __1,
                Origin = originField?.GetValue(__0) as WorldObject
            };
            Log.Message(Tag + "Ground shipment arrived; attempting pack-animal delivery.");
        }
        catch (Exception ex)
        {
            active = null;
            Log.Warning(Tag + "Could not enter delivery scope; using WD2 original delivery. " + ex.Message);
        }
    }

    // Finalizer, rather than only a postfix, prevents a stale scope when the
    // original handler or a third-party patch throws. Never swallow exceptions.
    private static Exception EndArrival(Exception __exception, DeliveryScope __state)
    {
        if (active != null)
            Log.Message(Tag + $"Shipment finished: carrier={active.Animal != null}, cargo transfers={active.CargoTransfers}.");
        active = __state;
        return __exception;
    }

    private static bool RouteCargo(Thing __0, Map __2, List<Thing> __4, ref bool __result)
    {
        DeliveryScope scope = active;
        Thing item = __0;
        if (!installed || scope == null || __2 != scope.Map || item == null || item.Destroyed || item.Spawned)
            return true;

        // Lazy creation: no animal is spawned for an empty/invalid shipment.
        if (!scope.CarrierAttempted)
        {
            scope.CarrierAttempted = true;
            scope.Animal = TryCreateCarrier(scope);
        }
        Pawn animal = scope.Animal;
        if (animal == null || animal.Destroyed || !animal.Spawned || animal.Map != scope.Map || animal.inventory == null)
            return true;

        ThingOwner<Thing> inventory = animal.inventory.innerContainer;
        try
        {
            // Use the same inventory API as VEF's own Deliver_PackAnimal implementation.
            // It preserves the original Thing instance and applies the game's inventory rules.
            animal.inventory.TryAddItemNotForSale(item);
        }
        catch (Exception ex)
        {
            WarnOnce(scope, "Inventory transfer threw: " + ex.Message);
        }

        // TryAddItemNotForSale may merge a stack and destroy the source Thing. Both that
        // outcome and direct ownership mean the cargo has been transferred successfully.
        // Never also call WD2's map-placement path for cargo already accepted by inventory.
        if (item.Destroyed || inventory.Contains(item))
        {
            if (__4 != null && !__4.Contains(animal)) __4.Add(animal);
            scope.CargoTransfers++;
            __result = true;
            return false;
        }

        WarnOnce(scope, "Carrier refused a cargo item; using WD2's original placement for that item.");
        return true;
    }

    private static Pawn TryCreateCarrier(DeliveryScope scope)
    {
        Pawn animal = null;
        try
        {
            Map map = scope.Map;
            var targets = new List<IntVec3>();
            // Dedicated WD outpost unloading spot (uses the vanilla caravan
            // hitching spot graphic). The vanilla caravan packing spot is no
            // longer an unloading target; WD2's own spot remains a fallback.
            AddSpots(map, OutpostUnloadSpotDefName, targets);
            AddSpots(map, "TSA_WD_OutpostDeliverySpot", targets);
            try
            {
                IntVec3 trade = DropCellFinder.TradeDropSpot(map);
                if (UsableCell(trade, map) && !targets.Contains(trade)) targets.Add(trade);
            }
            catch (Exception) when (targets.Count > 0)
            {
                // A trade-drop fallback is optional when a usable marker exists.
            }
            if (targets.Count == 0)
            {
                WarnOnce(scope, "No usable unloading cell; keeping WD2 original delivery.");
                return null;
            }

            bool EntryOK(IntVec3 c) => UsableCell(c, map) && map.reachability.CanReachColony(c);
            IntVec3 entry = IntVec3.Invalid;
            bool found = false;
            if (scope.Origin != null && !scope.Origin.Destroyed)
            {
                Rot4 dir = Find.WorldGrid.GetRotFromTo(scope.Destination.Tile, scope.Origin.Tile);
                found = CellFinder.TryFindRandomEdgeCellWith(EntryOK, map, dir, CellFinder.EdgeRoadChance_Always, out entry);
            }
            if (!found)
                found = CellFinder.TryFindRandomEdgeCellWith(EntryOK, map, CellFinder.EdgeRoadChance_Always, out entry);
            if (!found && RCellFinder.TryFindRandomPawnEntryCell(out entry, map, CellFinder.EdgeRoadChance_Always))
                found = EntryOK(entry);
            if (!found)
            {
                WarnOnce(scope, "No reachable map entry; keeping WD2 original delivery.");
                return null;
            }

            PawnKindDef kind = ChooseKind(map);
            if (kind == null) return null;
            animal = PawnGenerator.GeneratePawn(kind, Faction.OfPlayer);
            if (animal?.inventory == null)
                throw new InvalidOperationException("Selected animal has no inventory.");
            // Generated supplies are not part of WD2 cargo; do not hand extras.
            animal.inventory.innerContainer.ClearAndDestroyContents();
            // Install the identity before SpawnSetup and its path caches run.
            MarkCarrier(animal);
            GenSpawn.Spawn(animal, entry, map);

            if (!TryFindExactDeliveryRoute(animal, targets, out IntVec3 target))
            {
                string probe = DiagnoseExactRoute(animal, targets);
                target = FindFallbackUnloadCell(animal, targets);
                Log.Warning(Tag + $"0.1.7: exact unloading route unavailable; kind={kind.defName}, entry={animal.Position}, marker={HasMarker(animal)}, doorHooks={doorInstalled}, doorGrants={scope.DoorGrants}, deniedDoor={scope.DeniedDoorType ?? "none"}, probe=[{probe}], fallback={target}, colonyDoorTypes=[{DoorTypeSummary(map)}].");
                if (!target.IsValid)
                    throw new InvalidOperationException("No genuinely reachable unloading cell, even after alternate edge and nearby-cell retries.");
            }

            // Use the same VEF lord as VOE. It owns its target and toil graph
            // in the save; no custom MapComponent or per-tick scan is required.
            var lordJob = (LordJob)lordConstructor.Invoke(new object[] { target });
            LordMaker.MakeNewLord(Faction.OfPlayer, lordJob, map, new[] { animal });
            Log.Warning(Tag + $"0.1.7: spawned {kind.defName} delivery carrier at {animal.Position}; unloading at {target}; door grants during setup={scope.DoorGrants} (diagnostic build).");
            return animal;
        }
        catch (Exception ex)
        {
            // This method is called before any shipment item is transferred.
            // Destroy only our generated, still-empty carrier on setup failure.
            if (animal != null && !animal.Destroyed)
            {
                try { animal.Destroy(DestroyMode.Vanish); }
                catch (Exception cleanup) { Log.Warning(Tag + "Empty carrier cleanup failed: " + cleanup.Message); }
            }
            WarnOnce(scope, "Carrier setup failed; keeping WD2 original delivery. " + ex);
            return null;
        }
    }

    private static void MarkCarrier(Pawn animal)
    {
        if (carrierMarkerDef == null || animal?.health?.hediffSet == null) return;
        if (animal.health.hediffSet.HasHediff(carrierMarkerDef)) return;
        try { animal.health.AddHediff(carrierMarkerDef); }
        catch (Exception ex) { Log.Warning(Tag + "Could not mark carrier; attempting ordinary delivery. " + ex); }
    }

    private static bool HasMarker(Pawn animal) =>
        carrierMarkerDef != null && animal?.health?.hediffSet != null &&
        animal.health.hediffSet.HasHediff(carrierMarkerDef);

    // A shipment can enter from a different map edge when its first random
    // entry cannot reach the requested spot. Do not change global path rules.
    private static List<IntVec3> AlternateEntries(Map map, IntVec3 entry)
    {
        var entries = new List<IntVec3>();
        var visited = new HashSet<IntVec3> { entry };
        for (int i = 0; i < 24; i++)
        {
            bool Accept(IntVec3 c) => UsableCell(c, map) && !visited.Contains(c);
            if (!CellFinder.TryFindRandomEdgeCellWith(Accept, map, CellFinder.EdgeRoadChance_Always, out IntVec3 cell))
                break;
            if (visited.Add(cell)) entries.Add(cell);
        }
        return entries;
    }

    private static bool TryFindExactDeliveryRoute(Pawn animal, List<IntVec3> targets, out IntVec3 target)
    {
        Map map = animal.Map;
        List<IntVec3> alternativeEntries = null;
        var parms = TraverseParms.For(animal, Danger.Deadly);
        foreach (IntVec3 candidate in targets)
        {
            if (animal.CanReach(candidate, PathEndMode.OnCell, Danger.Deadly))
            {
                target = candidate;
                return true;
            }
            alternativeEntries ??= AlternateEntries(map, animal.Position);
            foreach (IntVec3 otherEntry in alternativeEntries)
            {
                if (otherEntry == animal.Position ||
                    !map.reachability.CanReach(otherEntry, candidate, PathEndMode.OnCell, parms))
                    continue;
                // Only relocate our still-empty animal during arrival setup.
                // A physical walk follows from the newly selected map edge.
                animal.DeSpawn();
                MarkCarrier(animal);
                GenSpawn.Spawn(animal, otherEntry, map);
                if (animal.CanReach(candidate, PathEndMode.OnCell, Danger.Deadly))
                {
                    target = candidate;
                    return true;
                }
                // Do not keep respawning an empty animal if a map mod disagrees
                // with the arbitrary-start reachability result.
                target = IntVec3.Invalid;
                return false;
            }
        }
        target = IntVec3.Invalid;
        return false;
    }

    private static bool GoodFallbackCell(IntVec3 cell, Map map) =>
        UsableCell(cell, map) && cell.GetEdifice(map) == null &&
        cell.x >= 3 && cell.z >= 3 && cell.x < map.Size.x - 3 && cell.z < map.Size.z - 3;

    // Prefer a reachable outdoor cell near the requested unloading point; if
    // the fortress is entirely inaccessible, use a safe cell near arrival.
    // Never silently put cargo on the other side of an impassable wall.
    private static IntVec3 FindFallbackUnloadCell(Pawn animal, List<IntVec3> targets)
    {
        Map map = animal.Map;
        foreach (IntVec3 anchor in targets)
        {
            int checks = 0;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(anchor, 24f, true))
            {
                if (!GoodFallbackCell(cell, map) || cell.Roofed(map)) continue;
                if (++checks > 600) break;
                if (animal.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) return cell;
            }
        }
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(animal.Position, 12f, true))
        {
            if (GoodFallbackCell(cell, map) &&
                animal.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) return cell;
        }
        return IntVec3.Invalid;
    }

    private static string DoorTypeSummary(Map map)
    {
        var doorTypes = new HashSet<string>();
        foreach (Thing thing in map.listerThings.AllThings)
        {
            if (thing is Building_Door door && door.Faction == Faction.OfPlayer)
                doorTypes.Add(door.def.defName + "/" + door.GetType().FullName);
            if (doorTypes.Count >= 12) break;
        }
        return string.Join(", ", doorTypes);
    }

    private static string DiagnoseExactRoute(Pawn animal, List<IntVec3> targets)
    {
        // Diagnostic only; never use unrestricted traversal to move a pawn.
        try
        {
            var probe = TraverseParms.For(animal, Danger.Deadly);
            probe.mode = TraverseMode.PassDoors;
            var normalFence = probe.fenceBlocked;
            var reports = new List<string>();
            foreach (IntVec3 target in targets)
            {
                bool ignoringDoors = animal.Map.reachability.CanReach(animal.Position, target, PathEndMode.OnCell, probe);
                probe.fenceBlocked = false;
                bool ignoringDoorsAndFences = animal.Map.reachability.CanReach(animal.Position, target, PathEndMode.OnCell, probe);
                probe.fenceBlocked = normalFence;
                reports.Add($"{target}:passDoors={ignoringDoors},passDoorsAndFences={ignoringDoorsAndFences}");
            }
            return string.Join("; ", reports);
        }
        catch (Exception ex) { return "probe unavailable: " + ex.Message; }
    }

    private static bool UsableCell(IntVec3 c, Map map) => c.IsValid && c.InBounds(map) && c.Standable(map) && !c.Fogged(map);

    private static void AddSpots(Map map, string defName, List<IntVec3> targets)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (def == null) return;
        foreach (Thing spot in map.listerThings.ThingsOfDef(def))
        {
            if (spot == null || !spot.Spawned || spot.Map != map ||
                (spot.Faction != null && spot.Faction != Faction.OfPlayer)) continue;
            IntVec3 cell = spot.Position;
            if (UsableCell(cell, map) && !targets.Contains(cell)) targets.Add(cell);
        }
    }

    private static PawnKindDef ChooseKind(Map map)
    {
        // VOE's policy: use a pack-capable animal found in the local biome,
        // restricted to official content (Core and official expansions) so
        // animals added by content mods can never become delivery carriers.
        var eligible = new List<PawnKindDef>();
        if (map.Biome != null)
        {
            foreach (PawnKindDef kind in map.Biome.AllWildAnimals)
                if (IsOfficialPackAnimal(kind)) eligible.Add(kind);
        }
        if (eligible.TryRandomElement(out PawnKindDef chosen)) return chosen;
        return PawnKindDefOf.Muffalo;
    }

    private static bool IsOfficialPackAnimal(PawnKindDef kind)
    {
        if (kind == null || kind.RaceProps == null || !kind.RaceProps.packAnimal) return false;
        ModContentPack kindPack = kind.modContentPack;
        if (kindPack == null || !(kindPack.IsOfficialMod || kindPack.IsCoreMod)) return false;
        ThingDef race = kind.race;
        if (race == null) return false;
        ModContentPack racePack = race.modContentPack;
        return racePack != null && (racePack.IsOfficialMod || racePack.IsCoreMod);
    }

    private static void WarnOnce(DeliveryScope scope, string message)
    {
        if (scope.Warned) return;
        scope.Warned = true;
        Log.Warning(Tag + message);
    }
}


/// <summary>
/// Runtime-only identity marker for WD2's temporary delivery carrier.
/// It has no gameplay effects and is deliberately hidden from the health UI.
/// </summary>
public sealed class Hediff_WD2DeliveryMarker : Hediff
{
    public override bool Visible => false;
}
