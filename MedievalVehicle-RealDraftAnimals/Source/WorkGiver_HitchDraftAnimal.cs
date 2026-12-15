using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Request-indexed work dispatch. Uses WorkGiver.NonScanJob so the small,
/// explicit pending-cart index is the authoritative scheduler; it does not
/// depend on scanner ThingRequest defaults or scanThings enumeration.
/// </summary>
public sealed class WorkGiver_HitchDraftAnimal : WorkGiver_Scanner
{
    internal const string JobDefName = "MVRDA_HitchDraftAnimal";
    internal const string UnhitchJobDefName = "MVRDA_UnhitchDraftAnimal";

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    // RimWorld calls NonScanJob before scanner enumeration for every enabled
    // WorkGiver. Only pending carts (at most two requests each) are considered.
    public override Job NonScanJob(Pawn pawn)
    {
        if (pawn?.Map == null) return null;
        DraftHitchRequests requests = pawn.Map.GetComponent<DraftHitchRequests>();
        if (requests == null) return null;

        DraftHitchRequest bestRequest = null;
        IntVec3 bestCell = IntVec3.Invalid;
        float bestDistance = float.MaxValue;

        foreach (VehiclePawn cart in requests.PendingCarts)
        {
            if (!TryFind(pawn, cart, false,
                out DraftHitchRequest candidate, out IntVec3 cell, out _))
                continue;

            float distance = (cell - pawn.Position).LengthHorizontalSquared;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            bestRequest = candidate;
            bestCell = cell;
        }

        return bestRequest == null ? null : MakeJob(bestRequest, bestCell);
    }

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (pawn?.Map == null) yield break;
        DraftHitchRequests requests = pawn.Map.GetComponent<DraftHitchRequests>();
        if (requests == null) yield break;
        foreach (VehiclePawn cart in requests.PendingCarts)
            if (cart != null && cart.Spawned && cart.Map == pawn.Map)
                yield return cart;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        return TryFind(pawn, t as VehiclePawn, forced, out _, out _, out _);
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!TryFind(pawn, t as VehiclePawn, forced,
            out DraftHitchRequest request, out IntVec3 cell, out _))
            return null;
        return MakeJob(request, cell);
    }

    private static Job MakeJob(DraftHitchRequest request, IntVec3 cell)
    {
        JobDef def = DefFor(request);
        if (def == null) return null;
        Job job = JobMaker.MakeJob(def, request.Animal, request.Cart, cell);
        // Unique generation token, not a stack count. Old interrupted jobs
        // cannot complete a subsequently cancelled/recreated request.
        job.count = request.Id;
        return job;
    }

    private static JobDef DefFor(DraftHitchRequest request) =>
        request == null ? null : DefDatabase<JobDef>.GetNamedSilentFail(
            request.Unhitch ? UnhitchJobDefName : JobDefName);

    internal static bool TryFind(Pawn pawn, VehiclePawn cart, bool forced,
        out DraftHitchRequest request, out IntVec3 cell, out string reason) =>
        TryFind(pawn, cart, forced, null, out request, out cell, out reason);

    internal static bool TryCreateManualJob(Pawn pawn, VehiclePawn cart,
        DraftHitchRequest requested, out Job job)
    {
        job = null;
        if (requested == null || requested.Unhitch ||
            !TryFind(pawn, cart, false, requested,
                out DraftHitchRequest validated, out IntVec3 cell, out _) ||
            !ReferenceEquals(validated, requested))
            return false;
        job = MakeJob(validated, cell);
        return job != null;
    }

    internal static bool TryFind(Pawn pawn, VehiclePawn cart, bool forced,
        DraftHitchRequest onlyRequest,
        out DraftHitchRequest request, out IntVec3 cell, out string reason)
    {
        request = null;
        cell = IntVec3.Invalid;
        reason = "no matching pending request";

        if (pawn?.Map == null) { reason = "worker has no map"; return false; }
        if (pawn.roping == null) { reason = "worker has no roping tracker"; return false; }
        if (!DraftRolePolicy.IsTargetCart(cart)) { reason = "target is not an RX97 draft cart"; return false; }
        if (!cart.Spawned || cart.Map != pawn.Map) { reason = "cart is not spawned on worker map"; return false; }
        if (cart.Faction != pawn.Faction) { reason = "cart faction differs from worker"; return false; }
        if (cart.vehiclePather.Moving) { reason = "cart is moving"; return false; }
        if (cart.IsForbidden(pawn)) { reason = "cart is forbidden"; return false; }
        if (!pawn.CanReserve(cart, ignoreOtherReservations: forced))
        { reason = "cart is reserved by another pawn"; return false; }

        DraftHitchRequests requests = pawn.Map.GetComponent<DraftHitchRequests>();
        if (requests == null) { reason = "map request component missing"; return false; }
        IReadOnlyList<DraftHitchRequest> pending = requests.ForCart(cart);
        if (pending.Count == 0) { reason = "cart has no indexed pending request"; return false; }

        string lastFailure = "no request passed validation";
        foreach (DraftHitchRequest candidate in pending)
        {
            if (onlyRequest != null && !ReferenceEquals(candidate, onlyRequest))
                continue;
            if (!requests.IsLive(candidate))
            {
                lastFailure = "request is stale or no longer eligible";
                continue;
            }
            if (DefFor(candidate) == null)
            {
                lastFailure = candidate.Unhitch ? "unhitch JobDef missing" : "hitch JobDef missing";
                continue;
            }

            Pawn animal = candidate.Animal;
            if (candidate.Unhitch)
            {
                // A held animal is not a map target. Never test its map-cell
                // walkability; reserve only the cart and worker's approach.
                if (pawn.roping.IsRopingOthers)
                {
                    lastFailure = "worker is already leading another animal";
                    continue;
                }
            }
            else
            {
                if (animal == null || !animal.Spawned || animal.Map != pawn.Map)
                { lastFailure = "draft animal is not spawned on this map"; continue; }
                if (animal.roping == null)
                { lastFailure = "animal has no roping tracker"; continue; }
                if (animal.IsForbidden(pawn))
                { lastFailure = "animal is forbidden"; continue; }
                if (!CanLeadOnly(pawn, animal))
                { lastFailure = "worker is leading a different animal"; continue; }
                if (animal.roping.RopedByPawn != null && animal.roping.RopedByPawn != pawn)
                { lastFailure = "animal is already roped by another pawn"; continue; }
                if (!pawn.CanReserve(animal, ignoreOtherReservations: forced))
                { lastFailure = "animal is reserved by another pawn"; continue; }
                if (!pawn.CanReach(animal, PathEndMode.Touch, Danger.Some))
                { lastFailure = "worker cannot reach animal"; continue; }
            }

            foreach (IntVec3 approach in cart.SurroundingCells)
            {
                if (!approach.IsValid || !approach.InBounds(pawn.Map) ||
                    !approach.WalkableBy(pawn.Map, pawn) ||
                    !pawn.CanReserve(approach, ignoreOtherReservations: forced) ||
                    !pawn.CanReach(approach, PathEndMode.OnCell, Danger.Some))
                    continue;

                if (!candidate.Unhitch &&
                    (!approach.WalkableBy(pawn.Map, animal) ||
                     !animal.CanReach(approach, PathEndMode.OnCell, Danger.Some)))
                    continue;

                request = candidate;
                cell = approach;
                reason = "eligible";
                return true;
            }

            lastFailure = candidate.Unhitch
                ? "no reachable worker approach cell beside cart"
                : "no shared reachable approach cell for worker and animal";
        }

        reason = lastFailure;
        return false;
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
