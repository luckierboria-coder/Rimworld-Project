#if MVRDA_RUNTIME_TEST
using System;
using RimWorld;
using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>Test-package entry, never compiled into the ordinary CI DLL.</summary>
[StaticConstructorOnStartup]
internal static class DraftStartup
{
    static DraftStartup()
    {
        // Wait for the definitions and upstream startup work. VF schedules
        // completion of its async patch task through this same long-event queue.
        LongEventHandler.ExecuteWhenFinished(Initialize);
    }

    private static void Initialize()
    {
        try
        {
            VerifyRoles("RX97_HorseCart");
            VerifyRoles("RX97_YackCart");
            VerifyWorkGiver();
            DraftPatchInstaller.Install();
            Log.Message("[MVRDA] Runtime test build initialized. Original RX97 graphics retained; no art acceptance. Use a NEW test save.");
        }
        catch (Exception ex)
        {
            // A failed load is actionable; do not silently advertise working
            // traction on XML-only carts. No version/hash whitelist.
            Log.Error("[MVRDA] Runtime test initialization FAILED. Do not load or save a colony with this test build. " + ex);
        }
    }

    private static void VerifyRoles(string defName)
    {
        VehicleDef def = DefDatabase<VehicleDef>.GetNamedSilentFail(defName);
        if (def == null)
            throw new InvalidOperationException("Missing RX97 definition: " + defName);
        foreach (string key in new[] { DraftRolePolicy.LeftRoleKey, DraftRolePolicy.RightRoleKey })
        {
            VehicleRole role = def.GetRole(key);
            if (role == null || role.Slots != 1 || role.SlotsToOperate != 1 ||
                (role.HandlingTypes & HandlingType.Movement) == 0)
                throw new InvalidOperationException("Missing/invalid draft role: " + defName + "/" + key);
        }
    }

    private static void VerifyWorkGiver()
    {
        WorkGiverDef giver = DefDatabase<WorkGiverDef>.GetNamedSilentFail("MVRDA_HandleDraftAnimals");
        if (giver == null)
            throw new InvalidOperationException("Missing WorkGiverDef: MVRDA_HandleDraftAnimals");
        if (giver.giverClass != typeof(WorkGiver_HitchDraftAnimal))
            throw new InvalidOperationException("MVRDA_HandleDraftAnimals has an unexpected giverClass");

        WorkTypeDef handling = DefDatabase<WorkTypeDef>.GetNamedSilentFail("Handling");
        if (handling == null || !handling.workGiversByPriority.Contains(giver))
            throw new InvalidOperationException("MVRDA WorkGiver is not registered in WorkTypeDef Handling");

        if (giver.scanThings)
            throw new InvalidOperationException("MVRDA WorkGiver must use indexed NonScanJob dispatch, not scanThings");

        if (giver.Worker is not WorkGiver_HitchDraftAnimal)
            throw new InvalidOperationException("MVRDA WorkGiver worker instance failed to initialize");

        Log.Message("[MVRDA] WorkGiver verified: def=MVRDA_HandleDraftAnimals, workType=Handling, dispatch=NonScanJob, scanThings=false.");
    }
}
#endif
