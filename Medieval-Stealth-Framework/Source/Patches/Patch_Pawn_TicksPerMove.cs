using System.Reflection;
using HarmonyLib;
using Verse;

namespace MedievalStealth.Patches
{
    [HarmonyPatch]
    internal static class Patch_Pawn_TicksPerMove
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(Pawn), "TicksPerMove", new[] { typeof(bool) });

        private static bool Prepare()
        {
            if (TargetMethod() is MethodInfo method && method.ReturnType == typeof(float)) return true;
            Log.Warning("[MFSF] Pawn.TicksPerMove(bool) float API not found; sneak speed hook skipped.");
            return false;
        }

        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Pawn __instance, ref float __result)
        {
            if (!MSFGameComponent.IsSneaking(__instance)) return;
            __result = SneakMovementPolicy.Apply(__result, true, MedievalStealthMod.Config.SneakSpeedFactor);
        }
    }
}
