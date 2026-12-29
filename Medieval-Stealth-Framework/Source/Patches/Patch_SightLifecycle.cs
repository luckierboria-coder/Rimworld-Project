using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    // These hooks only enqueue invalidations or withdraw sources. They never
    // modify original game results, reservations, reachability or FogGrid.
    internal static class SightLifecycle
    {
        internal static void Changed(Map map, CellRect rect)
        {
            if (map == null || !MedievalStealthMod.Config.Enabled) return;
            var component = MSFSightMapComponent.Get(map);
            if (component == null) return;
            foreach (IntVec3 cell in rect) component.NotifyOpacityChanged(cell);
        }

        internal static bool Blocker(Thing t) => t is Building && t.def.blockLight;
    }

    [HarmonyPatch]
    internal static class Patch_Sight_CoverRegister
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(CoverGrid), "Register", new[] { typeof(Thing) });

        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Cover registration hook unavailable; bounded opacity audit remains active.");
            return false;
        }

        private static void Postfix(Thing __0)
        {
            if (SightLifecycle.Blocker(__0))
                SightLifecycle.Changed(__0.Map, __0.OccupiedRect());
        }
    }

    [HarmonyPatch]
    internal static class Patch_Sight_CoverDeregister
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(CoverGrid), "DeRegister", new[] { typeof(Thing) });

        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Cover deregistration hook unavailable; bounded opacity audit remains active.");
            return false;
        }

        private static void Prefix(Thing __0, out (Map map, CellRect rect) __state)
        {
            __state = SightLifecycle.Blocker(__0)
                ? (__0.Map, __0.OccupiedRect())
                : (null, default);
        }

        private static void Postfix((Map map, CellRect rect) __state) =>
            SightLifecycle.Changed(__state.map, __state.rect);
    }

    [HarmonyPatch]
    internal static class Patch_Sight_Door
    {
        // RimWorld 1.7.5028: ClearReachabilityCache(Map) only runs on DeSpawn; door open/close
        // state changes call CheckClearReachabilityCacheBecauseOpenedOrClosed() from DoorOpen/DoorTryClose.
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(Building_Door), "CheckClearReachabilityCacheBecauseOpenedOrClosed", Type.EmptyTypes);

        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Door state hook unavailable; bounded opacity audit remains active.");
            return false;
        }

        private static void Postfix(Building_Door __instance)
        {
            if (__instance.Spawned)
                SightLifecycle.Changed(__instance.Map, __instance.OccupiedRect());
        }
    }

    [HarmonyPatch]
    internal static class Patch_Sight_Roof
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(RoofGrid), "SetRoof", new[] { typeof(IntVec3), typeof(RoofDef) });
        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Roof change hook unavailable; bounded hard-opacity audit remains active.");
            return false;
        }
        private static readonly FieldInfo MapField = AccessTools.Field(typeof(RoofGrid), "map");
        private static void Postfix(RoofGrid __instance, IntVec3 __0)
        {
            if (!MedievalStealthMod.Config.Enabled || MapField == null) return;
            if (MapField.GetValue(__instance) is Map map)
                MSFSightMapComponent.Get(map)?.NotifyOpacityChanged(__0);
        }
    }

    [HarmonyPatch]
    internal static class Patch_Sight_PawnDespawn
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(Pawn), "DeSpawn", new[] { typeof(DestroyMode) });

        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Pawn despawn hook unavailable; bounded source reconciliation remains active.");
            return false;
        }

        private static void Prefix(Pawn __instance, out Map __state) => __state = __instance.Map;
        private static void Postfix(Pawn __instance, Map __state) =>
            MSFSightMapComponent.Get(__state)?.WithdrawPawn(__instance);
    }
}
