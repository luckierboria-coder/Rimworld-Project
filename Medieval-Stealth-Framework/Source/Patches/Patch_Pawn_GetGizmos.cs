using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    internal static class Patch_Pawn_GetGizmos
    {
        private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Pawn __instance)
        {
            foreach (Gizmo gizmo in values)
                yield return gizmo;

            Pawn pawn = __instance;
            if (pawn == null || !pawn.Spawned || pawn.Dead || !pawn.IsColonistPlayerControlled)
                yield break;

            if (!MedievalStealthMod.Config.Enabled)
                yield break;

            yield return new Command_Toggle
            {
                defaultLabel = "MSF_Gizmo_Sneak".Translate(),
                defaultDesc = "MSF_Gizmo_SneakDesc".Translate(),
                icon = TexCommand.Draft,
                isActive = () => MSFGameComponent.IsSneaking(pawn),
                toggleAction = () => MSFGameComponent.SetSneaking(pawn, !MSFGameComponent.IsSneaking(pawn))
            };
        }
    }
}
