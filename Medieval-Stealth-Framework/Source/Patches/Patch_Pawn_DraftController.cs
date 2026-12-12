using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    [HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.Drafted), MethodType.Setter)]
    internal static class Patch_Pawn_DraftController
    {
        // Undrafting clears player intent even while the mod is disabled.
        private static void Postfix(Pawn_DraftController __instance)
        {
            if (!__instance.Drafted) MSFGameComponent.SetSneaking(__instance.pawn, false);
        }
    }
}
