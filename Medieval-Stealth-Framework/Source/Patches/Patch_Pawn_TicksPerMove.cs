using HarmonyLib;
using UnityEngine;
using Verse;

namespace MedievalStealth.Patches
{
    [HarmonyPatch(typeof(Pawn), "TicksPerMove")]
    internal static class Patch_Pawn_TicksPerMove
    {
        private static void Postfix(Pawn __instance, ref float __result)
        {
            if (!MedievalStealthMod.Config.Enabled || !MSFGameComponent.IsSneaking(__instance))
                return;

            __result /= Mathf.Max(0.05f, MedievalStealthMod.Config.SneakSpeedFactor);
        }
    }
}
