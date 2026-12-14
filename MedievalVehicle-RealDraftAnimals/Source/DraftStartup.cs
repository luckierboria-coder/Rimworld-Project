#if MVRDA_RUNTIME_TEST
using System;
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
}
#endif
