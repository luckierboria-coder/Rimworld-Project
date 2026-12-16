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

        private static void InstallStage(string name, Action install)
        {
            try { install(); }
            catch (Exception e) { Log.Error("[MSC] Bootstrap stage failed (" + name + "): " + e); }
        }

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
            InstallStage("stat parts", () => MeleeStatPartRegistrar.Schedule());
            InstallStage("weapon classifier", () => MeleeWeaponClassifier.Schedule());
            InstallStage("melee hooks", () => MeleeHarmonyPatches.Install(harmony, ceMeleeVerb));
            InstallStage("ranged hooks", () => global::MSC.Range.RangeCombatHooks.Install(harmony));
            InstallStage("ranged effects", () => global::MSC.Range.RangedStanceEffects.Install(harmony));
            InstallStage("attack gate", () => CombatAttackGate.Install(harmony, ceMeleeVerb));
            InstallStage("permanent unlocks", () => PermanentStanceUnlocks.Install(harmony));
            InstallStage("health row", () => HealthStaminaRow.Install(harmony));
            InstallStage("transient health stance marker", () => StanceHealthMarker.Install(harmony));
            // Mastery UI is dormant.
            Log.Message("[MSC: Melee] Bootstrap initialized. CE melee entry point found: " + ceMeleeVerb.FullName);
            Log.Message("[MSC: Melee] Settings registry contains " + MeleeSettingsCatalog.All.Count + " numeric parameters.");
        }
    }
}
