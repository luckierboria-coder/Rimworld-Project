using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Vehicles;
using Vehicles.World;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Native formation retains vehicle-owned draft animals rather than making
/// them independent caravan pawns. No extra world registration or ticking.
/// </summary>
internal static class DraftCaravanFormationHooks
{
    internal static MethodInfo StartTarget() =>
        AccessTools.Method(typeof(VehicleCaravanFormingUtility),
            nameof(VehicleCaravanFormingUtility.StartFormingCaravan), new[]
            {
                typeof(List<VehiclePawn>), typeof(List<Pawn>),
                typeof(List<TransferableOneWay>),
                typeof(IntVec3).MakeByRefType(), typeof(IntVec3).MakeByRefType(),
                typeof(PlanetTile).MakeByRefType(), typeof(PlanetTile).MakeByRefType()
            });

    // Before VF creates a lord, require a real team and a valid explicitly
    // assigned driver. VF subtracts ALL seat assignments from its remaining
    // operator count; already-hitched roles can hide a missing driver.
    // Do not let that count substitute for per-role validation.
    internal static bool StartPrefix(List<VehiclePawn> __0, ref List<Pawn> __1)
    {
        if (__0 == null || __1 == null) return true;
        bool containsDraftCart = false;
        foreach (VehiclePawn cart in __0)
        {
            if (!DraftRolePolicy.IsTargetCart(cart)) continue;
            containsDraftCart = true;
            if (!cart.Spawned || !TeamReady(cart) || !DriverAssigned(cart, __1))
                return Reject();
            var requests = cart.Map.GetComponent<DraftHitchRequests>();
            if (requests != null)
                foreach (DraftHitchRequest request in requests.ForCart(cart))
                    if (request.Unhitch && requests.IsLive(request))
                        return Reject();
        }

        // Do not allow selection of an attached animal as an independent
        // traveller when its vehicle is not selected.
        foreach (Pawn pawn in __1)
            if (pawn?.ParentHolder is VehicleRoleHandler role &&
                DraftRolePolicy.IsDraftRole(role) && !__0.Contains(role.vehicle))
                return Reject();

        if (!containsDraftCart) return true;
        // Native lord only owns independent map pawns. Keep the original
        // global seat assignments for VF; exclude held animals from the
        // working pawn list so they are not roped, gathered or boarded again.
        __1 = __1.Where(pawn => !(pawn?.ParentHolder is VehicleRoleHandler role &&
            DraftRolePolicy.IsDraftRole(role) &&
            DraftRoleTransfer.IsHeldBy(role, pawn))).ToList();
        return true;
    }

    internal static bool TeamReady(VehiclePawn cart)
    {
        return Ready(cart.GetHandler(DraftRolePolicy.LeftRoleKey)) &&
            Ready(cart.GetHandler(DraftRolePolicy.RightRoleKey));

        static bool Ready(VehicleRoleHandler role)
        {
            if (!DraftRolePolicy.IsDraftRole(role) || role.thingOwner.Count != 1)
                return false;
            Pawn animal = role.thingOwner[0];
            return DraftRoleTransfer.IsHeldBy(role, animal) &&
                DraftRolePolicy.IsOperational(role, animal);
        }
    }

    private static bool DriverAssigned(VehiclePawn cart, List<Pawn> selected)
    {
        VehicleRoleHandler driver = cart.GetHandler("driver");
        if (driver == null) return false;

        foreach (AssignedSeat seat in CaravanHelper.assignedSeats.GetAssignments(cart))
        {
            Pawn pawn = seat.pawn;
            if (seat.handler == driver && pawn != null && selected.Contains(pawn) &&
                !pawn.Dead && !pawn.Downed && !pawn.InMentalState &&
                driver.CanOperateRole(pawn))
                return true;
        }
        // Explicit driver selection is required; never silently claim a
        // different caravan member or invent a new driver.
        return false;
    }

    private static bool Reject()
    {
        Messages.Message("MVRDA_FormationNeedsTeamAndDriver".Translate(),
            MessageTypeDefOf.RejectInput, false);
        return false;
    }

    // VF normally disembarks everyone immediately after making the lord.
    // Modify just this call site, leaving all other dismounts unchanged.
    internal static IEnumerable<CodeInstruction> FormationDismountTranspiler(
        IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo original = AccessTools.Method(typeof(VehiclePawn),
            nameof(VehiclePawn.DisembarkAll), Type.EmptyTypes);
        MethodInfo replacement = AccessTools.DeclaredMethod(typeof(DraftIdleHooks),
            nameof(DraftIdleHooks.DisembarkIdlePassengers));
        var code = instructions.ToList();
        int replaced = 0;
        foreach (CodeInstruction ins in code)
        {
            if (!ins.Calls(original)) continue;
            ins.opcode = OpCodes.Call;
            ins.operand = replacement;
            replaced++;
        }
        if (replaced != 1)
            throw new InvalidOperationException("[MVRDA] Unexpected formation dismount call count: " + replaced);
        return code;
    }
}
