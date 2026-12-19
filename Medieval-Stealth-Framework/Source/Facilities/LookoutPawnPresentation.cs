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
        // Measured from the static LookoutPost.png sprite with the
        // BunkerPatch-style drawSize (3, 6) and drawOffset z 1.5: the top
        // wooden platform centre sits at about (-0.05, 2.99) cells relative
        // to the building centre.
        private const float PawnProjection = 2.99f;
        private const float PawnOffsetX = -0.05f;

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

            // The static tower sprite is identical in all four rotations, so
            // the guard is always lifted onto the same top wooden platform.
            return tower.Position.ToVector3Shifted()
                + new Vector3(PawnOffsetX, 0f, PawnProjection)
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
            private static void Postfix(Pawn ___pawn, ref Vector3 __result)
            {
                if (drawingDepth > 0 && ___pawn != null)
                    __result += OffsetFor(___pawn);
            }
        }
    }
}
