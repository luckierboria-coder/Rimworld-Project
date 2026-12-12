using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth.Patches
{
    [HarmonyPatch]
    internal static class Patch_LostContactSearch
    {
        private static MethodBase TargetMethod() =>
            AccessTools.DeclaredMethod(typeof(JobGiver_AIFightEnemy), "TryGiveJob", new[] { typeof(Pawn) });

        private static bool Prepare()
        {
            if (TargetMethod() is MethodInfo method && method.ReturnType == typeof(Job)) return true;
            Log.Warning("[MFSF] JobGiver_AIFightEnemy.TryGiveJob hook unavailable; lost-contact search disabled.");
            return false;
        }

        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Pawn __0, ref Job __result)
        {
            // Never replace a vanilla or another mod's successful job.
            if (__result != null || !MedievalStealthMod.Config.ExperimentalLostContactSearch) return;
            var pawn = __0;
            if (pawn == null || !pawn.Spawned) return;
            var component = MSFSightMapComponent.Get(pawn.Map);
            if (component != null && component.TryGiveLostContactSearch(pawn, out Job search))
                __result = search;
        }
    }
}
