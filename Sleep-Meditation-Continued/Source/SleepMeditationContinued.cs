using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace SleepMeditationContinued
{
    [StaticConstructorOnStartup]
    internal static class Bootstrap
    {
        static Bootstrap()
        {
            var harmony = new Harmony("Allen.SleepMeditationContinued");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            Log.Message("[Sleep Meditation Continued] Initialized.");
        }
    }

    [HarmonyPatch(typeof(Pawn_PsychicEntropyTracker), nameof(Pawn_PsychicEntropyTracker.PsychicEntropyTrackerTickInterval))]
    internal static class Patch_PsychicEntropyTrackerTickInterval
    {
        private static readonly FieldInfo? AsleepField = AccessTools.Field(typeof(JobDriver), "asleep");

        [HarmonyPostfix]
        private static void Postfix(Pawn_PsychicEntropyTracker __instance, int delta)
        {
            Pawn? pawn = __instance.Pawn;
            if (pawn == null || delta <= 0)
                return;

            if (PawnUtility.GetPsylinkLevel(pawn) <= 0)
                return;

            JobDriver? driver = pawn.jobs?.curDriver;
            if (driver is not JobDriver_LayDown || AsleepField == null)
                return;

            if (AsleepField.GetValue(driver) is not true)
                return;

            // Reuse vanilla meditation's own gain calculation. VPE's Harmony
            // Postfix on GainPsyfocus_NewTemp observes this call and grants XP.
            __instance.GainPsyfocus_NewTemp(delta);
        }
    }
}
