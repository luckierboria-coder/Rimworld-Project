using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Preserve ordinary idle dismount behavior except for the two harness roles.
/// Emergency DisembarkAll, destruction, caravan transitions and other call sites
/// are not intercepted. No extra polling or timers.
/// </summary>
internal static class DraftIdleHooks
{
    internal static MethodInfo TickIntervalTarget() =>
        AccessTools.DeclaredMethod(typeof(VehiclePawn), "TickInterval",
            new[] { typeof(int) });

    internal static IEnumerable<CodeInstruction> IdleDismountTranspiler(
        IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo original = AccessTools.Method(typeof(VehiclePawn),
            nameof(VehiclePawn.DisembarkAll), Type.EmptyTypes);
        MethodInfo replacement = AccessTools.Method(typeof(DraftIdleHooks),
            nameof(DisembarkIdlePassengers));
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
            throw new InvalidOperationException("[MVRDA] Unexpected VF idle dismount call layout: " + replaced);
        return code;
    }

    internal static void DisembarkIdlePassengers(VehiclePawn cart)
    {
        if (!DraftRolePolicy.IsTargetCart(cart) || !cart.Spawned)
        {
            cart.DisembarkAll();
            return;
        }

        // Native DisembarkPawn updates the holder and recaches the manifest.
        // Iterate a snapshot only when VF actually reaches its idle timeout;
        // not on every TickInterval.
        Pawn[] aboard = cart.AllPawnsAboard.ToArray();
        foreach (Pawn pawn in aboard)
        {
            if (pawn.ParentHolder is VehicleRoleHandler role &&
                ReferenceEquals(role.vehicle, cart))
            {
                if (DraftRolePolicy.IsDraftRole(role))
                    continue;
                cart.DisembarkPawn(pawn);
            }
        }
        // The subsequent VF DisembarkAllFromInventory and ResetIdleTicks
        // calls remain unchanged.
    }
}
