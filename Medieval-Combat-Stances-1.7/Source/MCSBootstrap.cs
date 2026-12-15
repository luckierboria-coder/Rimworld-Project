using System;
using HarmonyLib;
using Verse;

namespace MedievalCombatStances
{
    internal static class MCSBootstrap
    {
        private static bool initialized;
        private static Harmony harmony;

        public static void Initialize()
        {
            if (initialized)
                return;

            initialized = true;
            harmony = new Harmony("allen.medievalcombatstances");

            Type ceMeleeVerb = AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE");
            if (ceMeleeVerb == null)
            {
                Log.Warning("[MCS] Combat Extended melee verb was not found during bootstrap. Verify the CE dependency and load order.");
                return;
            }

            Log.Message("[MCS] Bootstrap initialized. CE melee entry point found: " + ceMeleeVerb.FullName);
            Log.Message("[MCS] M0 settings registry contains " + MCSSettingsCatalog.All.Count + " numeric parameters.");
        }
    }
}
