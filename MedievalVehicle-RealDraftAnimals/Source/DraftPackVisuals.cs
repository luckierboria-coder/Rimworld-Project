using System;
using HarmonyLib;
using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Visual-only integration. Preserve the existing AnimalPack node and its
/// GraphicFor/material pipeline, including texture replacement mods.
/// No added equipment, cargo, render loop or persistent state.
/// </summary>
internal static class DraftPackVisuals
{
    private const string HarmonyId = DraftPatchInstaller.HarmonyId + ".PackVisuals";
    // A stateless base worker preserves general render-node visibility
    // requirements without recursively invoking the animal-pack override.
    private static readonly PawnRenderNodeWorker BaseWorker = new();
    private static bool installed;

    internal static void Install()
    {
        if (installed) return;
        var harmony = new Harmony(HarmonyId);
        try
        {
            var target = AccessTools.DeclaredMethod(typeof(PawnRenderNodeWorker_AnimalPack),
                nameof(PawnRenderNodeWorker_AnimalPack.CanDrawNow),
                new[] { typeof(PawnRenderNode), typeof(PawnDrawParms) });
            var hook = AccessTools.DeclaredMethod(typeof(DraftPackVisuals), nameof(VisibilityPostfix));
            if (target == null || hook == null)
                throw new MissingMethodException("Animal pack visibility API");
            harmony.Patch(target, postfix: new HarmonyMethod(hook) { priority = Priority.Normal });
            installed = true;
            Log.Message("[MVRDA] Native draft pack visual hook installed.");
        }
        catch (Exception ex)
        {
            harmony.UnpatchAll(HarmonyId);
            Log.Warning("[MVRDA] Optional pack visual hook unavailable; retaining native appearance. " + ex);
        }
    }

    internal static void VisibilityPostfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
    {
        if (__result) return;
        Pawn pawn = parms.pawn;
        if (pawn == null || pawn.Dead || (parms.flags & PawnRenderFlags.Portrait) != 0 ||
            pawn.ParentHolder is not VehicleRoleHandler role ||
            !DraftRolePolicy.IsDraftRole(role) || !role.vehicle.Spawned ||
            !pawn.RaceProps.Animal || !DraftRoleTransfer.IsHeldBy(role, pawn))
            return;

        // Never invent a missing graphic or make an ordinary node visible.
        // The original node owns life-stage, shader and mod texture choice.
        if (node is PawnRenderNode_AnimalPack && node.PrimaryGraphic != null &&
            BaseWorker.CanDrawNow(node, parms))
            __result = true;
    }
}
