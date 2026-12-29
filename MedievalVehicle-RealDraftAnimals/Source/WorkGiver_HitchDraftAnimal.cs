using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Only scans carts with explicit pending requests. XML registration is deferred
/// until the concrete hitch driver and verified VF transfer adapter are ready.
/// </summary>
public sealed class WorkGiver_HitchDraftAnimal : WorkGiver_Scanner
{
    internal const string JobDefName = "MVRDA_HitchDraftAnimal";
    internal const string UnhitchJobDefName = "MVRDA_UnhitchDraftAnimal";

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (pawn?.Map == null) yield break;
        var requests = pawn.Map.GetComponent<DraftHitchRequests>();
        if (requests == null) yield break;
        foreach (VehiclePawn cart in requests.PendingCarts)
            if (cart != null && cart.Spawned && cart.Map == pawn.Map)
                yield return cart;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        return TryFind(pawn, t as VehiclePawn, forced, out _, out _);
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!TryFind(pawn, t as VehiclePawn, forced,
            out DraftHitchRequest request, out IntVec3 cell))
            return null;
        JobDef def = DefFor(request);
        if (def == null) return null;
        Job job = JobMaker.MakeJob(def, request.Animal, request.Cart, cell);
        // Unique generation token, not a stack count. Old interrupted jobs
        // cannot complete a subsequently cancelled/recreated request.
        job.count = request.Id;
        return job;
    }

    private static JobDef DefFor(DraftHitchRequest request) =>
        DefDatabase<JobDef>.GetNamedSilentFail(request.Unhitch ? UnhitchJobDefName : JobDefName);

    private static bool TryFind(Pawn pawn, VehiclePawn cart, bool forced,
        out DraftHitchRequest request, out IntVec3 cell) =>
        TryFind(pawn, cart, forced, null, out request, out cell);

    private static bool TryFind(Pawn pawn, VehiclePawn cart, bool forced,
        DraftHitchRequest onlyRequest,
        out DraftHitchRequest request, out IntVec3 cell)
    {
        request = null;
        cell = IntVec3.Invalid;
        if (pawn?.Map == null || pawn.roping == null ||
            !DraftRolePolicy.IsTargetCart(cart) || !cart.Spawned ||
            cart.Map != pawn.Map || cart.Faction != pawn.Faction ||
            cart.vehiclePather.Moving || cart.IsForbidden(pawn) ||
            !pawn.CanReserve(cart, ignoreOtherReservations: forced))
            return false;

        var requests = pawn.Map.GetComponent<DraftHitchRequests>();
        if (requests == null) return false;
        foreach (DraftHitchRequest candidate in requests.ForCart(cart))
        {
            if (onlyRequest != null && !object.ReferenceEquals(candidate, onlyRequest))
                continue;
            if (!requests.IsLive(candidate) || DefFor(candidate) == null) continue;
            Pawn animal = candidate.Animal;
            if (candidate.Unhitch)
            {
                // The animal remains in the cart holder until work completes.
                // Reserve the cart and the interaction cell, never path to or
                // reserve a despawned animal as if it were a map target.
                if (pawn.roping.IsRopingOthers) continue;
            }
            else if (animal.roping == null || animal.IsForbidden(pawn) ||
                !CanLeadOnly(pawn, animal) ||
                (animal.roping.RopedByPawn != null && animal.roping.RopedByPawn != pawn) ||
                !pawn.CanReserve(animal, ignoreOtherReservations: forced) ||
                !pawn.CanReach(animal, PathEndMode.Touch, Danger.Some))
                continue;

            foreach (IntVec3 approach in cart.SurroundingCells)
            {
                if (!approach.IsValid || !approach.InBounds(pawn.Map) ||
                    !approach.WalkableBy(pawn.Map, pawn) ||
                    !approach.WalkableBy(pawn.Map, animal) ||
                    !pawn.CanReserve(approach, ignoreOtherReservations: forced) ||
                    !pawn.CanReach(approach, PathEndMode.OnCell, Danger.Some) ||
                    (!candidate.Unhitch &&
                     !animal.CanReach(approach, PathEndMode.OnCell, Danger.Some)))
                    continue;
                request = candidate;
                cell = approach;
                return true;
            }
        }
        return false;
    }

    internal static bool TryCreateManualJob(Pawn pawn, VehiclePawn cart,
        DraftHitchRequest requested, out Job job)
    {
        job = null;
        if (pawn == null || !pawn.Spawned || pawn.Faction != Faction.OfPlayer ||
            !pawn.IsColonistPlayerControlled || pawn.Dead || pawn.Downed || pawn.Drafted ||
            requested == null || requested.Unhitch || requested.Animal == null ||
            pawn.health?.capacities == null ||
            !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) ||
            !TryFind(pawn, cart, false, requested,
                out DraftHitchRequest validated, out IntVec3 cell) ||
            !object.ReferenceEquals(validated, requested))
            return false;

        JobDef def = DefFor(validated);
        if (def == null) return false;
        job = JobMaker.MakeJob(def, validated.Animal, validated.Cart, cell);
        job.count = validated.Id;
        return true;
    }

    internal static bool CanLeadOnly(Pawn handler, Pawn animal)
    {
        if (handler?.roping == null) return false;
        if (!handler.roping.IsRopingOthers) return true;
        foreach (Pawn ropee in handler.roping.Ropees)
            if (ropee != animal) return false;
        return true;
    }
}
