using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Existing RX97 carts without the legacy custom holder can acquire the
/// two new empty roles before VF rebuilds its native caches. No migration
/// of old custom-held animals or other vehicles.
/// </summary>
internal static class DraftLifecycleHooks
{
    internal static void PostLoadPrefix(VehiclePawn __instance)
    {
        if (!DraftRolePolicy.IsTargetCart(__instance) || __instance.Handlers == null)
            return;

        bool changed = AddMissingRole(__instance, DraftRolePolicy.LeftRoleKey);
        changed |= AddMissingRole(__instance, DraftRolePolicy.RightRoleKey);
        if (changed) __instance.Handlers.Sort();
        // VF PostLoad immediately rebuilds caches and renderer. Do not call
        // AddRole here, which resets rendering before DrawTracker is ready.
    }

    private static bool AddMissingRole(VehiclePawn cart, string key)
    {
        if (cart.GetHandler(key) != null) return false;
        VehicleRole source = cart.VehicleDef.GetRole(key);
        if (source == null || (source.HandlingTypes & HandlingType.Movement) == 0 ||
            source.Slots != 1 || source.SlotsToOperate != 1)
        {
            Log.Error("[MVRDA] Missing valid draft role definition for " + cart.def.defName + "/" + key);
            return false;
        }
        cart.Handlers.Add(new VehicleRoleHandler(cart, source));
        return true;
    }

    internal static void DeSpawnPrefix(VehiclePawn __instance)
    {
        if (!DraftRolePolicy.IsTargetCart(__instance) || !__instance.Spawned) return;
        __instance.Map.GetComponent<DraftHitchRequests>()?.CancelCart(__instance);
    }
}
