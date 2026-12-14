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

    // Preflight the selected roster before native packing/reforming changes
    // ownership. VF uses this private validation from both normal and reform
    // paths. Debug instant formation has its own separate entry point.
    internal static MethodInfo PreflightTarget() =>
        AccessTools.DeclaredMethod(typeof(CaravanFormation), "CheckForErrors", Type.EmptyTypes);

    internal static bool PreflightPrefix(ref bool __result)
    {
        FormationInfo formation = CaravanFormation.formation;
        if (formation == null ||
            ValidateSelection(formation.vehicles, formation.pawns)) return true;
        __result = false;
        return false;
    }

    internal static MethodInfo DebugInstantTarget() =>
        AccessTools.DeclaredMethod(typeof(Dialog_FormCaravan), "DebugTryFormCaravanInstantly", Type.EmptyTypes);

    [HarmonyPriority(Priority.First)]
    internal static bool DebugInstantPrefix(Dialog_FormCaravan __instance)
    {
        // Use the actual current selection, not potentially stale global
        // FormationInfo data. Leave ordinary developer instant send intact.
        var vehicles = new List<VehiclePawn>();
        var pawns = new List<Pawn>();
        foreach (TransferableOneWay transferable in __instance.transferables)
        {
            if (transferable.CountToTransfer <= 0) continue;
            foreach (Thing thing in transferable.things)
                if (thing is VehiclePawn vehicle) vehicles.Add(vehicle);
                else if (thing is Pawn pawn) pawns.Add(pawn);
        }
        return ValidateSelection(vehicles, pawns);
    }

    private static bool ValidateSelection(List<VehiclePawn> vehicles, List<Pawn> pawns)
    {
        foreach (VehiclePawn cart in vehicles)
        {
            if (!DraftRolePolicy.IsTargetCart(cart)) continue;
            if (!cart.Spawned || !TeamReady(cart) || !DriverAssigned(cart, pawns))
                return Reject();
            var requests = cart.Map.GetComponent<DraftHitchRequests>();
            if (requests != null)
                foreach (DraftHitchRequest request in requests.ForCart(cart))
                    if (request.Unhitch && requests.IsLive(request))
                        return Reject();
        }

        // Do not allow selection of an attached animal as an independent
        // traveller when its vehicle is not selected.
        foreach (Pawn pawn in pawns)
            if (pawn?.ParentHolder is VehicleRoleHandler role &&
                DraftRolePolicy.IsDraftRole(role) && !vehicles.Contains(role.vehicle))
                return Reject();
        return true;
    }

    // Before VF creates a lord, revalidate (the warning dialog can defer
    // formation). Already-hitched roles must not conceal a missing driver.
    internal static bool StartPrefix(List<VehiclePawn> __0, ref List<Pawn> __1)
    {
        if (__0 == null || __1 == null) return true;
        if (!ValidateSelection(__0, __1)) return false;
        if (!__0.Exists(DraftRolePolicy.IsTargetCart)) return true;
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
