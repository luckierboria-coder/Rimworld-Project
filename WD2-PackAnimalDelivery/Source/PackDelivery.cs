using System;
using System.Collections.Generic;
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
        Log.Message("[WD2 Pack Delivery] 0.1.2: Mod assembly loaded; delivery initialization scheduled.");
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
    private static ConstructorInfo lordConstructor;
    private static FieldInfo originField;
    private static HediffDef carrierMarkerDef;
    private const string CarrierMarkerDefName = "WD2PackAnimalDelivery_CarrierMarker";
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
            Log.Message(Tag + "0.1.2: ground delivery hooks installed; VEF LordJob_Deliver available.");
        }
        catch (Exception ex)
        {
            installed = false;
            Log.Error(Tag + "Ground delivery disabled; WD2 original delivery remains active. " + ex);
        }
        if (installed) InstallDoorHooks();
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
            doorInstalled = true;
            Log.Message(Tag + "0.1.2: temporary carrier door hooks installed.");
        }
        catch (Exception ex)
        {
            doorInstalled = false;
            Log.Warning(Tag + "Door access disabled; ground delivery remains active. " + ex);
        }
    }

    private static HarmonyMethod Hook(string name) => new HarmonyMethod(AccessTools.Method(typeof(PackDelivery), name));

    /// <summary>
    /// Only this mod's temporary delivery animals may open ordinary vanilla doors
    /// belonging to the player or unclaimed. The marker is hidden and removed as
    /// soon as the pawn despawns, so normal animals retain vanilla door behavior.
    /// </summary>
    private static void AllowDeliveryCarrierDoorAccess(Building_Door __instance, Pawn __0, ref bool __result)
    {
        if (!doorInstalled || __result || __instance == null || __0 == null)
            return;

        // Keep this narrowly scoped to ordinary vanilla doors. Modded door classes
        // (locks, access-control gates, faction gates, etc.) keep their own rules.
        if (__instance.GetType() != typeof(Building_Door))
            return;
        if (!__instance.Spawned || !__0.Spawned || __instance.Map != __0.Map)
            return;
        if (__instance.Faction != null && __instance.Faction != Faction.OfPlayer)
            return;
        if (__0.Faction != Faction.OfPlayer || __0.Map == null || !__0.Map.IsPlayerHome)
            return;
        if (__0.health?.hediffSet == null || !__0.health.hediffSet.HasHediff(carrierMarkerDef))
            return;

        __result = true;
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
            // The user's designated vanilla caravan packing/hitching spot has priority.
            AddSpots(map, "CaravanPackingSpot", targets);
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
            GenSpawn.Spawn(animal, entry, map);
            // This hidden marker grants door access only to this temporary carrier.
            // Add it before CanReach so pathfinding recognizes closed vanilla doors.
            if (doorInstalled)
            {
                try { animal.health.AddHediff(carrierMarkerDef); }
                catch (Exception ex)
                {
                    Log.Warning(Tag + "Could not mark carrier for door access; attempting ordinary delivery. " + ex);
                }
            }

            IntVec3 target = IntVec3.Invalid;
            foreach (IntVec3 candidate in targets)
            {
                if (animal.CanReach(candidate, PathEndMode.OnCell, Danger.Deadly))
                {
                    target = candidate;
                    break;
                }
            }
            if (!target.IsValid)
                throw new InvalidOperationException("The generated carrier cannot reach an unloading cell.");

            // Use the same VEF lord as VOE. It owns its target and toil graph
            // in the save; no custom MapComponent or per-tick scan is required.
            var lordJob = (LordJob)lordConstructor.Invoke(new object[] { target });
            LordMaker.MakeNewLord(Faction.OfPlayer, lordJob, map, new[] { animal });
            Log.Message(Tag + $"Spawned {kind.defName} delivery carrier at {entry}; unloading at {target}.");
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
            WarnOnce(scope, "Carrier setup failed; keeping WD2 original delivery. " + ex.Message);
            return null;
        }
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
        // VOE's policy: use a pack-capable animal found in the local biome.
        var eligible = new List<PawnKindDef>();
        if (map.Biome != null)
        {
            foreach (PawnKindDef kind in map.Biome.AllWildAnimals)
                if (kind != null && kind.RaceProps != null && kind.RaceProps.packAnimal) eligible.Add(kind);
        }
        if (eligible.TryRandomElement(out PawnKindDef chosen)) return chosen;
        return PawnKindDefOf.Muffalo;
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
