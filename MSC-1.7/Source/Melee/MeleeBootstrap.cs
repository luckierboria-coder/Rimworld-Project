using System;
using HarmonyLib;
using Verse;
using MSC.Core;

namespace MSC.Melee
{
    internal static class MeleeBootstrap
    {
        private static bool initialized;
        private static Harmony harmony;

        public static void Initialize()
        {
            if (initialized)
                return;

            initialized = true;
            harmony = new Harmony("allen.msc");

            Type ceMeleeVerb = AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE");
            if (ceMeleeVerb == null)
            {
                Log.Warning("[MSC: Melee] Combat Extended melee verb was not found during bootstrap. Verify the CE dependency and load order.");
                return;
            }

            CombatStamina.Depleted += pawn => MeleeGameComponent.Instance?.ClearDepletedStance(pawn);
            MeleeStatPartRegistrar.Schedule();
            MeleeWeaponClassifier.Schedule();
            MeleeHarmonyPatches.Install(harmony, ceMeleeVerb);
            global::MSC.Range.RangeCombatHooks.Install(harmony);
            global::MSC.Range.RangedStanceEffects.Install(harmony);
            CombatAttackGate.Install(harmony, ceMeleeVerb);
            PermanentStanceUnlocks.Install(harmony);
            HealthStaminaRow.Install(harmony);
            // Mastery UI is dormant.
            Log.Message("[MSC: Melee] Bootstrap initialized. CE melee entry point found: " + ceMeleeVerb.FullName);
            Log.Message("[MSC: Melee] Settings registry contains " + MeleeSettingsCatalog.All.Count + " numeric parameters.");
        }
    }
}
