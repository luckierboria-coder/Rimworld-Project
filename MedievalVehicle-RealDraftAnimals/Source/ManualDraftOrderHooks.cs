using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Adds an explicit right-click order for one selected colonist and one
/// already-requested draft animal. Existing request tokens, reservations
/// and JobDrivers remain the sole execution path.
/// </summary>
internal static class ManualDraftOrderHooks
{
    internal static MethodInfo Target() =>
        AccessTools.Method(typeof(FloatMenuMakerMap), nameof(FloatMenuMakerMap.AddHumanlikeOrders),
            new[] { typeof(Vector3), typeof(Pawn), typeof(List<FloatMenuOption>), typeof(bool) });

    internal static void AddHumanlikeOrdersPostfix(
        Vector3 __0, Pawn __1, List<FloatMenuOption> __2)
    {
        Pawn worker = __1;
        if (worker == null || __2 == null || !worker.Spawned ||
            worker.Map == null || worker.Faction != Faction.OfPlayer ||
            !worker.IsColonistPlayerControlled || worker.Dead || worker.Downed ||
            worker.Drafted || worker.jobs == null || worker.roping == null)
            return;

        IntVec3 clickedCell = IntVec3.FromVector3(__0);
        if (!clickedCell.InBounds(worker.Map)) return;

        List<Thing> things = worker.Map.thingGrid.ThingsListAt(clickedCell);
        foreach (Thing thing in things)
        {
            if (!(thing is VehiclePawn cart) ||
                !DraftRolePolicy.IsTargetCart(cart) ||
                !cart.Spawned || cart.Faction != Faction.OfPlayer ||
                cart.vehiclePather.Moving || cart.IsForbidden(worker))
                continue;

            DraftHitchRequests requests = worker.Map.GetComponent<DraftHitchRequests>();
            if (requests == null) continue;

            foreach (DraftHitchRequest request in requests.ForCart(cart))
            {
                if (request == null || request.Unhitch ||
                    !requests.IsLive(request) ||
                    !WorkGiver_HitchDraftAnimal.TryCreateManualJob(worker, cart, request, out _))
                    continue;

                DraftHitchRequest captured = request;
                VehiclePawn capturedCart = cart;
                string slot = (request.RoleKey == DraftRolePolicy.LeftRoleKey
                    ? "MVRDA_Left" : "MVRDA_Right").Translate().ToString();
                __2.Add(new FloatMenuOption(
                    "MVRDA_ManualHitch".Translate(slot, request.Animal.LabelShortCap),
                    () => Dispatch(worker, capturedCart, captured)));
            }
        }
    }

    private static void Dispatch(Pawn worker, VehiclePawn cart, DraftHitchRequest request)
    {
        if (!WorkGiver_HitchDraftAnimal.TryCreateManualJob(worker, cart, request, out Job job))
        {
            Reject();
            return;
        }

        // Ordered jobs bypass Handling priority while retaining physical,
        // pathing, reservation and role-transfer checks in the shared driver.
        worker.jobs.TryTakeOrderedJob(job, JobTag.Misc);
    }

    private static void Reject() =>
        Messages.Message("MVRDA_RequestRejected".Translate(),
            MessageTypeDefOf.RejectInput, false);
}
