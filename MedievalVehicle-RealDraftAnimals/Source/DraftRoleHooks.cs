using System;
using System.Reflection;
using HarmonyLib;
using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Explicitly bound hooks, NOT discovered by PatchAll. Installation remains
/// deferred until XML, assignment UI, caravan and emergency paths are audited.
/// </summary>
internal static class DraftRoleHooks
{
    internal static MethodInfo EligibilityTarget() =>
        AccessTools.Method(typeof(VehicleRoleHandler), nameof(VehicleRoleHandler.CanOperateRole),
            new[] { typeof(Pawn) });

    internal static MethodInfo BoardingTarget() =>
        AccessTools.Method(typeof(VehiclePawn), nameof(VehiclePawn.TryAddPawn),
            new[] { typeof(Pawn), typeof(VehicleRoleHandler) });

    internal static MethodInfo ImplicitBoardingTarget() =>
        AccessTools.Method(typeof(VehiclePawn), nameof(VehiclePawn.TryAddPawn),
            new[] { typeof(Pawn) });

    // VF routes animals through the cargo fast path in this overload, before
    // checking roles. Never move a hitched animal to cargo implicitly.
    internal static bool ImplicitBoardingPrefix(VehiclePawn __instance, Pawn __0,
        ref bool __result)
    {
        if (__0?.ParentHolder is not VehicleRoleHandler source ||
            !DraftRolePolicy.IsDraftRole(source)) return true;
        __result = ReferenceEquals(source.vehicle, __instance) &&
            DraftRoleTransfer.IsHeldBy(source, __0);
        return false;
    }

    // Already hitched animals may operate their own role. A loose animal
    // must never be selected as an ordinary driver by VF auto boarding.
    // The static CanOperateRole(Pawn, HandlingType) overload is untouched.
    internal static bool EligibilityPrefix(VehicleRoleHandler __instance,
        Pawn __0, ref bool __result)
    {
        if (!DraftRolePolicy.IsDraftRole(__instance)) return true;
        __result = DraftRoleTransfer.IsHeldBy(__instance, __0) &&
            DraftRolePolicy.IsOperational(__instance, __0);
        return false;
    }

    // Explicit-role boarding bypasses CanOperateRole upstream. Only the
    // completed hitch job's synchronous transaction may fill a draft slot.
    // Also prohibit changing an already hitched animal's seat by this route.
    internal static bool BoardingPrefix(VehiclePawn __instance, Pawn __0,
        VehicleRoleHandler __1, ref bool __result)
    {
        Pawn animal = __0;
        VehicleRoleHandler destination = __1;
        if (animal == null) return true;

        if (animal.ParentHolder is VehicleRoleHandler source &&
            DraftRolePolicy.IsDraftRole(source))
        {
            if (ReferenceEquals(source, destination) &&
                ReferenceEquals(source.vehicle, __instance) &&
                DraftRoleTransfer.IsHeldBy(source, animal))
            {
                __result = true; // Idempotent: never despawn or re-add.
                return false;
            }
            __result = false; // Must unhitch first.
            return false;
        }

        if (!DraftRolePolicy.IsDraftRole(destination)) return true;

        if (ReferenceEquals(destination.vehicle, __instance) &&
            DraftRoleTransfer.IsAuthorized(destination, animal) &&
            DraftRolePolicy.IsMapCandidate(destination, animal))
            return true;

        __result = false;
        return false;
    }
}
