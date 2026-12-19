using HarmonyLib;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Presentation-only elevation for the assigned lookout guard.
    /// The Pawn stays on its native map cell for jobs, pathing, reservations,
    /// reachability, combat and save data. Only the draw origin is projected
    /// onto the lookout platform, following Total Fog's proven map-space method.
    /// </summary>
    [HarmonyPatch]
    internal static class LookoutPawnPresentation
    {
        private const float PawnProjection = 1.65f;

        [System.ThreadStatic]
        private static int drawingDepth;

        private static Building_MSFLookout TowerFor(Thing thing)
        {
            if (thing?.Spawned != true || thing.Map == null)
                return null;
            return thing.Position.GetEdifice(thing.Map) as Building_MSFLookout;
        }

        private static Vector3 OffsetFor(Pawn pawn)
        {
            var tower = TowerFor(pawn);
            if (tower == null)
                return Vector3.zero;
            var comp = tower.TryGetComp<CompMSFLookout>();
            if (comp?.HasElevatedGuard(pawn) != true)
                return Vector3.zero;

            // Platform projection is deliberately along map Z, not Unity Y.
            // RimWorld's top-down/isometric map renderer uses map-space Z to
            // project elevated structures toward screen north, exactly as
            // Total Fog's WatchtowerGraphic does. Keep native simulation cells.
            return tower.Position.ToVector3Shifted()
                + new Vector3(0f, 0f, PawnProjection)
                - pawn.Position.ToVector3Shifted();
        }

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod() =>
            AccessTools.Method(typeof(Pawn), nameof(Pawn.DynamicDrawPhaseAt));

        [HarmonyPrefix]
        private static void DynamicDrawPrefix(Pawn __instance, ref Vector3 drawLoc, out bool __state)
        {
            __state = false;
            var offset = OffsetFor(__instance);
            if (offset == Vector3.zero)
                return;
            drawLoc += offset;
            drawingDepth++;
            __state = true;
        }

        [HarmonyFinalizer]
        private static System.Exception DynamicDrawFinalizer(System.Exception __exception, bool __state)
        {
            if (__state)
                drawingDepth--;
            return __exception;
        }

        [HarmonyPatch(typeof(Pawn_DrawTracker), nameof(Pawn_DrawTracker.DrawPos), MethodType.Getter)]
        private static class DrawTrackerPatch
        {
            [HarmonyPostfix]
            private static void Postfix(Pawn_DrawTracker __instance, ref Vector3 __result)
            {
                if (drawingDepth <= 0)
                    return;
                var pawn = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();
                if (pawn != null)
                    __result += OffsetFor(pawn);
            }
        }
    }
}
