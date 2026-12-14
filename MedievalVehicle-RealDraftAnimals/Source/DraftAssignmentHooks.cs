using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;
using Vehicles;
using Vehicles.World;

namespace MedievalVehicleDraftAnimals;

/// <summary>Hooks are explicitly installed later, not PatchAll-discovered.</summary>
internal static class DraftAssignmentHooks
{
    internal static MethodInfo AutoAssignTarget() =>
        AccessTools.Method(typeof(Dialog_AssignSeats), "AutoAssign", Type.EmptyTypes);
    internal static MethodInfo FinalizeSeatsTarget() =>
        AccessTools.Method(typeof(Dialog_AssignSeats), "FinalizeSeats",
            new[] { typeof(string).MakeByRefType() });
    internal static MethodInfo TransferPawnTarget() =>
        AccessTools.Method(typeof(VehicleTabHelper_Passenger), "TransferPawn",
            new[] { typeof(Pawn), typeof(Pawn), typeof(IThingHolder) });

    // Scope the skip to the two AutoAssign call sites. A global TryPull prefix
    // returning false would make the dialog return early and abandon valid seats.
    internal static IEnumerable<CodeInstruction> AutoAssignTranspiler(
        IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo original = AccessTools.Method(typeof(RoleAssignment),
            nameof(RoleAssignment.TryPull),
            new[] { typeof(VehicleRoleHandler), typeof(Pawn).MakeByRefType() });
        MethodInfo replacement = AccessTools.Method(typeof(DraftAssignmentHooks),
            nameof(TryPullForDialog));
        var code = instructions.ToList();
        int replaced = 0;
        foreach (CodeInstruction ins in code)
        {
            if (!ins.Calls(original)) continue;
            ins.opcode = OpCodes.Call;
            ins.operand = replacement;
            replaced++;
        }
        if (replaced != 2)
            throw new InvalidOperationException("[MVRDA] Unexpected VF AutoAssign call layout: " + replaced);
        return code;
    }

    internal static bool TryPullForDialog(RoleAssignment assignment,
        VehicleRoleHandler role, out Pawn pawn)
    {
        if (!DraftRolePolicy.IsDraftRole(role))
            return assignment.TryPull(role, out pawn);
        // In this specific caller true/null skips assignment and continues
        // without consuming a human candidate. Physical hitching is mandatory.
        pawn = null;
        return true;
    }

    internal static bool GetAnyAvailableHandlerPrefix(VehiclePawn __instance,
        ref VehicleRoleHandler __result)
    {
        if (!DraftRolePolicy.IsTargetCart(__instance)) return true;
        foreach (VehicleRoleHandler handler in __instance.Handlers)
        {
            if (!DraftRolePolicy.IsDraftRole(handler) &&
                handler.AreSlotsAvailableAndReservable)
            {
                __result = handler;
                return false;
            }
        }
        __result = null;
        return false;
    }

    // The dialog seeds assignments from actual holders, then imports any saved
    // assignments. Permit the exact actual draft occupant, not a loose animal.
    internal static bool SetAssignmentPrefix(AssignedSeat __0) =>
        __0 == null || MayAssign(__0.pawn, __0.handler);

    private static bool MayAssign(Pawn pawn, VehicleRoleHandler destination)
    {
        if (pawn == null) return true;
        if (pawn.ParentHolder is VehicleRoleHandler source &&
            DraftRolePolicy.IsDraftRole(source))
            return ReferenceEquals(source, destination) &&
                DraftRoleTransfer.IsHeldBy(source, pawn);
        return !DraftRolePolicy.IsDraftRole(destination);
    }

    internal static bool FinalizeSeatsPrefix(VehiclePawn ___vehicle,
        VehicleAssignment ___assigner, ref string __0, ref bool __result)
    {
        if (!DraftRolePolicy.IsTargetCart(___vehicle)) return true;

        // Validate before VF mutates caravan transferables/global assignment.
        // Both roles must already contain their qualified animals and be
        // assigned to those exact same animals in the dialog.
        foreach (string key in new[] { DraftRolePolicy.LeftRoleKey, DraftRolePolicy.RightRoleKey })
        {
            VehicleRoleHandler role = ___vehicle.GetHandler(key);
            if (!DraftRolePolicy.IsDraftRole(role) || role.thingOwner.Count != 1)
                return Reject(ref __0, ref __result);
            Pawn animal = role.thingOwner[0];
            if (!DraftRoleTransfer.IsHeldBy(role, animal) ||
                !DraftRolePolicy.IsOperational(role, animal) ||
                !ReferenceEquals(___assigner.GetAssignment(animal)?.handler, role))
                return Reject(ref __0, ref __result);
        }
        foreach (AssignedSeat seat in ___assigner.GetAssignments(___vehicle))
            if (!MayAssign(seat.pawn, seat.handler))
                return Reject(ref __0, ref __result);
        return true;
    }

    private static bool Reject(ref string reason, ref bool result)
    {
        reason = "MVRDA_CaravanRequiresHitchedAnimals".Translate().ToString();
        result = false;
        return false;
    }

    // VF passenger tab directly swaps/transfers ThingOwner contents, bypassing
    // VehiclePawn.TryAddPawn. Guard both map and world manifest drag operations.
    internal static bool TransferPawnPrefix(Pawn __0, Pawn __1, IThingHolder __2)
    {
        if (__0?.ParentHolder is VehicleRoleHandler source &&
            DraftRolePolicy.IsDraftRole(source))
            return false;
        if (__2 is VehicleRoleHandler destination &&
            DraftRolePolicy.IsDraftRole(destination))
            return false;
        if (__1?.ParentHolder is VehicleRoleHandler hovered &&
            DraftRolePolicy.IsDraftRole(hovered))
            return false;
        return true;
    }
}
