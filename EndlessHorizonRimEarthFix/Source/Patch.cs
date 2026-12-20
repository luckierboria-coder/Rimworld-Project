using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace EndlessHorizonRimEarthFix
{
    /// <summary>
    /// Compatibility patch for Endless Horizon + RimEarth.
    ///
    /// RimEarth's EA_RealCoast uses RimEarth.TileMutatorWorker_EarthCoast, which overrides
    /// TileMutatorWorker_Coast.Init(Map). When the tile has a real-coast shape it returns
    /// without calling base.Init, so the inherited coastNoise field stays null.
    /// Endless Horizon's CoastSearch.Step calls worker.Init(map) and then evaluates
    /// TileMutatorWorker_Coast.GetNoiseValue, which dereferences coastNoise and throws a
    /// NullReferenceException. That aborts the horizon draw for the whole session.
    ///
    /// This patch does not touch RimEarth. It only lets Endless Horizon's coast search finish
    /// without a recovered noise when the worker has no coast noise, so Endless Horizon falls
    /// back to its built-in world-data coast prediction (CoastFallback).
    /// </summary>
    public static class PatchBootstrap
    {
        private const string HarmonyId = "allen.ehrimearthfix";

        [StaticConstructorOnStartup]
        static PatchBootstrap()
        {
            try
            {
                MethodInfo step = AccessTools.Method("EndlessHorizon.CoastSearch:Step");
                if (step == null)
                {
                    Log.Warning("[Endless Horizon x RimEarth Fix] EndlessHorizon.CoastSearch.Step not found; nothing patched.");
                    return;
                }

                Harmony harmony = new Harmony(HarmonyId);
                harmony.Patch(
                    step,
                    prefix: new HarmonyMethod(typeof(CoastSearchStepPatch), nameof(CoastSearchStepPatch.Prefix)),
                    finalizer: new HarmonyMethod(typeof(CoastSearchStepPatch), nameof(CoastSearchStepPatch.Finalizer)));
                Log.Message("[Endless Horizon x RimEarth Fix] patched EndlessHorizon.CoastSearch.Step.");
            }
            catch (Exception ex)
            {
                Log.Error("[Endless Horizon x RimEarth Fix] failed to apply patch: " + ex);
            }
        }
    }

    public static class CoastSearchStepPatch
    {
        private static readonly FieldInfo CoastNoiseField = AccessTools.Field(typeof(TileMutatorWorker_Coast), "coastNoise");

        private static bool triedLookup;
        private static bool lookupOk;
        private static FieldInfo workerField;
        private static FieldInfo doneField;
        private static FieldInfo reportField;
        private static FieldInfo resultField;

        private static void EnsureLookup()
        {
            if (triedLookup) return;
            triedLookup = true;
            try
            {
                Type searchType = AccessTools.TypeByName("EndlessHorizon.CoastSearch");
                if (searchType == null) return;
                workerField = AccessTools.Field(searchType, "worker");
                doneField = AccessTools.Field(searchType, "Done");
                reportField = AccessTools.Field(searchType, "Report");
                resultField = AccessTools.Field(searchType, "Result");
                lookupOk = workerField != null && doneField != null && reportField != null && resultField != null;
                if (!lookupOk)
                {
                    Log.Warning("[Endless Horizon x RimEarth Fix] CoastSearch fields not found; patch inactive.");
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[Endless Horizon x RimEarth Fix] field lookup failed: " + ex.Message);
            }
        }

        private static void Finish(object search, string report)
        {
            doneField.SetValue(search, true);
            resultField.SetValue(search, null);
            reportField.SetValue(search, report);
        }

        public static bool Prefix(object __instance)
        {
            try
            {
                if (__instance == null || CoastNoiseField == null) return true;
                EnsureLookup();
                if (!lookupOk) return true;

                object worker = workerField.GetValue(__instance);
                if (!(worker is TileMutatorWorker_Coast)) return true;
                if (CoastNoiseField.GetValue(worker) != null) return true;

                // coastNoise is null (e.g. RimEarth EA_RealCoast): GetNoiseValue would throw.
                Finish(__instance, "no coast noise (worker leaves coastNoise unset)");
                return false;
            }
            catch (Exception ex)
            {
                Log.Warning("[Endless Horizon x RimEarth Fix] prefix check failed, running unpatched: " + ex.Message);
                return true;
            }
        }

        public static Exception Finalizer(object __instance, Exception __exception)
        {
            if (__exception == null || __instance == null) return __exception;
            try
            {
                EnsureLookup();
                if (!lookupOk) return __exception;
                Finish(__instance, "coast search aborted: " + __exception.GetType().Name + ": " + __exception.Message);
                Log.Warning("[Endless Horizon x RimEarth Fix] CoastSearch.Step threw, using predicted coast instead: " + __exception);
                return null;
            }
            catch
            {
                return __exception;
            }
        }
    }
}
