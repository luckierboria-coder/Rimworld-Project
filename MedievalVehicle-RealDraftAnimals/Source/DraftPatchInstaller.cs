using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Vehicles;
using Vehicles.World;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Centralized, narrowly scoped Harmony hook registrar.
/// Invoked by DraftStartup only in the MVRDA_RUNTIME_TEST build; the ordinary
/// compile-only assembly does not auto-install hooks. This remains an
/// unvalidated gameplay test entry, not a formal release.
/// </summary>
internal static class DraftPatchInstaller
{
    internal const string HarmonyId = "Allen.MedievalVehicle.RealDraftAnimals";
    private static bool installed;

    internal static void Install()
    {
        if (installed) return;
        var harmony = new Harmony(HarmonyId);

        // Validate method resolution before mutating any upstream method.
        // These are API requirements, not assembly hash/version restrictions.
        var bindings = new List<(MethodInfo Target, MethodInfo Hook, Kind Type)>
        {
            Bind(DraftRoleHooks.EligibilityTarget(), typeof(DraftRoleHooks), nameof(DraftRoleHooks.EligibilityPrefix), Kind.Prefix),
            Bind(DraftRoleHooks.BoardingTarget(), typeof(DraftRoleHooks), nameof(DraftRoleHooks.BoardingPrefix), Kind.Prefix),
            Bind(DraftRoleHooks.ImplicitBoardingTarget(), typeof(DraftRoleHooks), nameof(DraftRoleHooks.ImplicitBoardingPrefix), Kind.Prefix),
            Bind(DraftAssignmentHooks.AutoAssignTarget(), typeof(DraftAssignmentHooks), nameof(DraftAssignmentHooks.AutoAssignTranspiler), Kind.Transpiler),
            Bind(DraftAssignmentHooks.FinalizeSeatsTarget(), typeof(DraftAssignmentHooks), nameof(DraftAssignmentHooks.FinalizeSeatsPrefix), Kind.Prefix),
            Bind(DraftAssignmentHooks.TransferPawnTarget(), typeof(DraftAssignmentHooks), nameof(DraftAssignmentHooks.TransferPawnPrefix), Kind.Prefix),
            Bind(AccessTools.Method(typeof(VehiclePawn), nameof(VehiclePawn.GetAnyAvailableHandler), Type.EmptyTypes), typeof(DraftAssignmentHooks), nameof(DraftAssignmentHooks.GetAnyAvailableHandlerPrefix), Kind.Prefix),
            Bind(AccessTools.Method(typeof(VehicleAssignment), nameof(VehicleAssignment.SetAssignment), new[] { typeof(AssignedSeat) }), typeof(DraftAssignmentHooks), nameof(DraftAssignmentHooks.SetAssignmentPrefix), Kind.Prefix),
            Bind(DraftCaravanFormationHooks.PreflightTarget(), typeof(DraftCaravanFormationHooks), nameof(DraftCaravanFormationHooks.PreflightPrefix), Kind.Prefix),
            Bind(DraftCaravanFormationHooks.DebugInstantTarget(), typeof(DraftCaravanFormationHooks), nameof(DraftCaravanFormationHooks.DebugInstantPrefix), Kind.Prefix),
            Bind(DraftCaravanFormationHooks.StartTarget(), typeof(DraftCaravanFormationHooks), nameof(DraftCaravanFormationHooks.StartPrefix), Kind.Prefix),
            Bind(DraftCaravanFormationHooks.StartTarget(), typeof(DraftCaravanFormationHooks), nameof(DraftCaravanFormationHooks.FormationDismountTranspiler), Kind.Transpiler),
            Bind(DraftIdleHooks.TickIntervalTarget(), typeof(DraftIdleHooks), nameof(DraftIdleHooks.IdleDismountTranspiler), Kind.Transpiler),
            Bind(AccessTools.DeclaredMethod(typeof(VehicleCaravan), nameof(VehicleCaravan.RecacheVehicles), Type.EmptyTypes), typeof(DraftWorldRestHooks), nameof(DraftWorldRestHooks.RecacheVehiclesPostfix), Kind.Postfix),
            Bind(DraftWorldRestHooks.PatherTickTarget(), typeof(DraftWorldRestHooks), nameof(DraftWorldRestHooks.PatherTickTranspiler), Kind.Transpiler),
            Bind(DraftWorldRestHooks.MovingNowTarget(), typeof(DraftWorldRestHooks), nameof(DraftWorldRestHooks.MovingNowPostfix), Kind.Postfix),
            Bind(DraftNeedsHooks.RareTickTarget(), typeof(DraftNeedsHooks), nameof(DraftNeedsHooks.RareTickPostfix), Kind.Postfix),
            Bind(DraftNeedsHooks.RestIntervalTarget(), typeof(DraftNeedsHooks), nameof(DraftNeedsHooks.RestIntervalPrefix), Kind.Prefix),
            Bind(DraftNeedsHooks.TickRestingTarget(), typeof(DraftNeedsHooks), nameof(DraftNeedsHooks.TickRestingPrefix), Kind.Prefix),
            Bind(AccessTools.DeclaredMethod(typeof(VehiclePawn), nameof(VehiclePawn.GetGizmos), Type.EmptyTypes), typeof(DraftGizmoHooks), nameof(DraftGizmoHooks.GetGizmosPostfix), Kind.Postfix),
            Bind(AccessTools.DeclaredMethod(typeof(VehicleCaravan), nameof(VehicleCaravan.GetGizmos), Type.EmptyTypes), typeof(DraftRuntimeDiagnostics), nameof(DraftRuntimeDiagnostics.CaravanGizmosPostfix), Kind.Postfix),
            Bind(AccessTools.DeclaredMethod(typeof(VehiclePawn), "PostLoad", Type.EmptyTypes), typeof(DraftLifecycleHooks), nameof(DraftLifecycleHooks.PostLoadPrefix), Kind.Prefix),
            Bind(AccessTools.DeclaredMethod(typeof(VehiclePawn), nameof(VehiclePawn.DeSpawn), new[] { typeof(DestroyMode) }), typeof(DraftLifecycleHooks), nameof(DraftLifecycleHooks.DeSpawnPrefix), Kind.Prefix)
        };

        try
        {
            foreach (var binding in bindings)
            {
                var method = new HarmonyMethod(binding.Hook);
                switch (binding.Type)
                {
                    case Kind.Prefix:
                        harmony.Patch(binding.Target, prefix: method);
                        break;
                    case Kind.Postfix:
                        harmony.Patch(binding.Target, postfix: method);
                        break;
                    case Kind.Transpiler:
                        harmony.Patch(binding.Target, transpiler: method);
                        break;
                }
            }
            installed = true;
            Log.Message("[MVRDA] Installed " + bindings.Count + " scoped hook bindings.");

        }
        catch
        {
            // Roll back only this mod's partial registration; never remove
            // another mod's patches. Propagate the real API/IL failure.
            harmony.UnpatchAll(HarmonyId);
            throw;
        }

        // Cosmetic integration is independent of the gameplay hook set.
        try { DraftPackVisuals.Install(); }
        catch (Exception ex) { Log.Warning("[MVRDA] Pack visuals failed: " + ex); }
        InstallManualOrders();
    }

    private static void InstallManualOrders()
    {
        const string id = HarmonyId + ".ManualOrders";
        try
        {
            var target = ManualDraftOrderHooks.Target();
            var hook = AccessTools.DeclaredMethod(typeof(ManualDraftOrderHooks),
                nameof(ManualDraftOrderHooks.AddHumanlikeOrdersPostfix));
            if (target == null || hook == null)
            {
                Log.Warning("[MVRDA] Manual order API unavailable; core remains active.");
                return;
            }
            new Harmony(id).Patch(target, postfix: new HarmonyMethod(hook));
            Log.Message("[MVRDA] Manual right-click order hook installed.");
        }
        catch (Exception ex)
        {
            try { new Harmony(id).UnpatchAll(id); }
            catch (Exception cleanup) { Log.Warning("[MVRDA] Manual cleanup failed: " + cleanup); }
            Log.Warning("[MVRDA] Manual order installation failed; core remains active: " + ex);
        }
    }

    private enum Kind { Prefix, Postfix, Transpiler }

    private static (MethodInfo Target, MethodInfo Hook, Kind Type) Bind(
        MethodInfo target, Type owner, string hookName, Kind kind)
    {
        MethodInfo hook = AccessTools.DeclaredMethod(owner, hookName);
        if (target == null || hook == null)
            throw new MissingMethodException("[MVRDA] Could not resolve " + owner.Name + "." + hookName);
        return (target, hook, kind);
    }
}
