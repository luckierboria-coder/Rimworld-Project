using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Vehicles;
using Vehicles.World;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// VF already computes NightResting but its pather omits the check.
/// Use that decision at the existing movement gate, and report the same
/// state to native caravan needs/UI. No separate tick or pathfinding loop.
/// </summary>
internal static class DraftWorldRestHooks
{
    private sealed class CartPresence
    {
        internal bool HasDraftCart;
    }

    private static readonly ConditionalWeakTable<VehicleCaravan, CartPresence> cache = new();

    private static CartPresence ReadPresence(VehicleCaravan caravan)
    {
        return new CartPresence { HasDraftCart = ContainsDraftCart(caravan) };
    }

    private static bool ContainsDraftCart(VehicleCaravan caravan)
    {
        foreach (VehiclePawn cart in caravan.VehiclesListForReading)
            if (DraftRolePolicy.IsTargetCart(cart)) return true;
        return false;
    }

    // VF's existing roster refresh, not a new polling loop. Weak keys
    // don't retain deleted caravans or survive as persistent game state.
    internal static void RecacheVehiclesPostfix(VehicleCaravan __instance)
    {
        if (cache.TryGetValue(__instance, out CartPresence entry))
            entry.HasDraftCart = ContainsDraftCart(__instance);
        else
            cache.Add(__instance, ReadPresence(__instance));
    }

    private static bool RestRequired(VehicleCaravan caravan) =>
        caravan != null && caravan.Spawned &&
        cache.GetValue(caravan, ReadPresence).HasDraftCart &&
        caravan.NightResting;

    internal static MethodInfo PatherTickTarget() =>
        AccessTools.DeclaredMethod(typeof(VehicleCaravan_PathFollower),
            nameof(VehicleCaravan_PathFollower.PatherTick), Type.EmptyTypes);

    internal static MethodInfo MovingNowTarget() =>
        AccessTools.PropertyGetter(typeof(VehicleCaravan_PathFollower),
            nameof(VehicleCaravan_PathFollower.MovingNow));

    internal static void MovingNowPostfix(VehicleCaravan ___caravan, ref bool __result)
    {
        if (__result && RestRequired(___caravan)) __result = false;
    }

    // Retain arrival-action validation, path receipt handling and the
    // normal immobility/fuel/pause checks. Only extend the existing
    // VehicleCantMove condition inside PatherTick, not the property itself.
    internal static IEnumerable<CodeInstruction> PatherTickTranspiler(
        IEnumerable<CodeInstruction> instructions)
    {
        var original = AccessTools.PropertyGetter(typeof(VehicleCaravan),
            nameof(VehicleCaravan.VehicleCantMove));
        var replacement = AccessTools.DeclaredMethod(typeof(DraftWorldRestHooks),
            nameof(BlockMovementThisTick));
        var code = instructions.ToList();
        int replaced = 0;
        foreach (CodeInstruction instruction in code)
        {
            if (!instruction.Calls(original)) continue;
            instruction.opcode = OpCodes.Call;
            instruction.operand = replacement;
            replaced++;
        }
        if (replaced != 1)
            throw new InvalidOperationException("[MVRDA] Unexpected VF world movement gate: " + replaced);
        return code;
    }

    internal static bool BlockMovementThisTick(VehicleCaravan caravan) =>
        caravan.VehicleCantMove || RestRequired(caravan);
}
