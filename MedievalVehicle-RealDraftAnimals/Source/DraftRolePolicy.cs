using RimWorld;
using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Narrow role policy for the RX97 horse/yak carts. No Harmony registration,
/// ticking, allocation, ownership change, or teleportation in this module.
/// Pending jobs must independently reserve both animal and cart/slot.
/// </summary>
internal static class DraftRolePolicy
{
    internal const string LeftRoleKey = "MVRDA_DraftAnimalLeft";
    internal const string RightRoleKey = "MVRDA_DraftAnimalRight";
    internal const float MinimumBodySize = 1f;
    // Provisional exhaustion cutoff, not a second stamina system.
    internal const float ExhaustedRestLevel = 0.05f;

    internal static bool IsTargetCart(VehiclePawn vehicle)
    {
        if (vehicle?.def == null) return false;
        string name = vehicle.def.defName;
        return name == "RX97_HorseCart" || name == "RX97_YackCart";
    }

    internal static bool IsDraftRole(VehicleRoleHandler handler)
    {
        if (handler == null || !IsTargetCart(handler.vehicle) || handler.role == null)
            return false;
        string key = handler.role.key;
        return (key == LeftRoleKey || key == RightRoleKey)
            && (handler.role.HandlingTypes & HandlingType.Movement) != 0;
    }

    // May be used for both a candidate and an already contained animal.
    // Do not require Spawned or a human Manipulation capacity here.
    internal static bool IsOperational(VehicleRoleHandler handler, Pawn animal)
    {
        if (!IsDraftRole(handler) || animal == null || animal.Destroyed ||
            animal.Dead || animal.Downed || animal.InMentalState ||
            !animal.RaceProps.Animal || animal.BodySize < MinimumBodySize)
            return false;

        if (handler.vehicle.Faction == null ||
            animal.Faction != handler.vehicle.Faction)
            return false;

        if (animal.health == null ||
            !animal.health.capacities.CapableOf(PawnCapacityDefOf.Moving) ||
            !animal.health.capacities.CapableOf(PawnCapacityDefOf.Consciousness))
            return false;

        // Already hitched local animals cannot pull on an empty food need
        // or while exhausted. Read existing levels only. Permit hitching an
        // exhausted candidate, so it can be fed/rested at the stationary cart.
        // World movement/rest gating is deferred until M4: VF MovingNow itself
        // depends on CanMoveFinal, so avoid a premature circular rest policy.
        if (handler.vehicle.Spawned && DraftRoleTransfer.IsHeldBy(handler, animal))
        {
            if (animal.needs?.food is Need_Food food && food.CurLevel <= 0f)
                return false;
            if (animal.needs?.rest is Need_Rest rest &&
                rest.CurLevelPercentage <= ExhaustedRestLevel)
                return false;
        }
        return true;
    }

    // Only for explicit hitch requests / handler jobs. No scanning or side effects.
    // Recheck reservations, physical arrival, current request and roping
    // lifecycle at job completion before calling any VF containment API.
    internal static bool IsMapCandidate(VehicleRoleHandler handler, Pawn animal)
    {
        if (!IsOperational(handler, animal)) return false;
        VehiclePawn vehicle = handler.vehicle;
        return vehicle.Spawned && animal.Spawned && vehicle.Map == animal.Map &&
            handler.AreSlotsAvailable &&
            AnimalPenUtility.NeedsToBeManagedByRope(animal);
    }
}
