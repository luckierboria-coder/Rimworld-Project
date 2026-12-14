using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Local-map support only. VF owns animal ticking and world caravan needs.
/// No custom metabolism, artificial fuel, separate timer, or world scan.
/// Explicit hook registration is deferred until the reference build is tested.
/// </summary>
internal static class DraftNeedsHooks
{
    private const float ParkedRestEffectiveness = 0.8f;

    internal static MethodInfo RareTickTarget() =>
        AccessTools.DeclaredMethod(typeof(VehiclePawn), nameof(VehiclePawn.TickRare),
            Type.EmptyTypes);

    internal static MethodInfo RestIntervalTarget() =>
        AccessTools.Method(typeof(Need_Rest), nameof(Need_Rest.NeedInterval),
            Type.EmptyTypes);

    internal static MethodInfo TickRestingTarget() =>
        AccessTools.Method(typeof(Need_Rest), nameof(Need_Rest.TickResting),
            new[] { typeof(float) });

    private static VehiclePawn MapCartFor(Pawn animal)
    {
        if (animal?.ParentHolder is not VehicleRoleHandler role ||
            !DraftRolePolicy.IsDraftRole(role) ||
            !DraftRoleTransfer.IsHeldBy(role, animal) ||
            !role.vehicle.Spawned || animal.Dead || animal.Destroyed)
            return null;
        return role.vehicle;
    }

    // Mark normal rest only at the native need interval, immediately before
    // vanilla computes rest. Never invoke NeedInterval ourselves.
    internal static void RestIntervalPrefix(Need_Rest __instance, Pawn ___pawn)
    {
        VehiclePawn cart = MapCartFor(___pawn);
        if (cart != null && !cart.vehiclePather.Moving)
            __instance.TickResting(ParkedRestEffectiveness);
    }

    // Guard any other rest marker while pulling locally. Native caravan rest
    // and ordinary passengers are deliberately left unchanged in M2.4.
    internal static bool TickRestingPrefix(Pawn ___pawn)
    {
        VehiclePawn cart = MapCartFor(___pawn);
        return cart == null || !cart.vehiclePather.Moving;
    }

    // VF already dispatches its staggered rare tick (250 ticks). Inspect just
    // the two possible occupants, not all map animals or vehicles.
    internal static void RareTickPostfix(VehiclePawn __instance)
    {
        if (!DraftRolePolicy.IsTargetCart(__instance) || !__instance.Spawned)
            return;
        FeedRole(__instance.GetHandler(DraftRolePolicy.LeftRoleKey));
        FeedRole(__instance.GetHandler(DraftRolePolicy.RightRoleKey));
    }

    private static void FeedRole(VehicleRoleHandler role)
    {
        if (!DraftRolePolicy.IsDraftRole(role) || role.thingOwner.Count != 1)
            return;
        Pawn animal = role.thingOwner[0];
        VehiclePawn cart = MapCartFor(animal);
        Need_Food need = animal?.needs?.food;
        if (cart == null || need == null ||
            need.CurCategory < HungerCategory.Hungry || need.NutritionWanted <= 0f)
            return;

        var cargo = cart.inventory?.innerContainer;
        if (cargo == null) return;

        // Scan cargo only for a hungry hitched animal, and ingest at most one
        // suitable stack per rare tick. Preserve animal species food rules.
        for (int i = cargo.Count - 1; i >= 0; i--)
        {
            Thing food = cargo[i];
            if (food == null || food.Destroyed || food.def.ingestible == null ||
                !food.IngestibleNow || food.def.IsDrug ||
                !animal.RaceProps.CanEverEat(food.def))
                continue;

            int before = food.stackCount;
            float levelBefore = need.CurLevel;
            float eaten = food.Ingested(animal, need.NutritionWanted);

            // Ingested returns actual nutrition. Avoid a second gain if a
            // compatibility mod already credited that nutrition during intake.
            if (eaten > 0f)
            {
                float alreadyCredited = Math.Max(0f, need.CurLevel - levelBefore);
                float remaining = Math.Max(0f, eaten - alreadyCredited);
                need.CurLevel = Math.Min(need.MaxLevel, need.CurLevel + remaining);
            }
            if (food.Destroyed || food.stackCount != before ||
                !ReferenceEquals(food.holdingOwner, cargo))
                cart.EventRegistry[VehicleEventDefOf.CargoRemoved].ExecuteEvents();

            // Do not walk a mutated inventory or trigger repeated ingestion
            // in the same invocation. Next native rare tick can try again.
            return;
        }
    }
}
