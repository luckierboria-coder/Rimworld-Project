using System;
using HarmonyLib;
using UnityEngine;
using Verse;
using MSC.Core;

namespace MSC.Range
{
    internal static class RangedStanceEffects
    {
        public static void Install(Harmony harmony)
        {
            var type = AccessTools.TypeByName("CombatExtended.Verb_LaunchProjectileCE");
            if (type == null) { Log.Error("[MSC] CE ranged stance type missing."); return; }
            Patch(harmony, type, "AimingAccuracy", nameof(AccuracyPostfix));
            Patch(harmony, type, "WarmupTime", nameof(WarmupPostfix));
            // Patch only base sway; Verb_ShootCE uses base.SwayAmplitude.
            Patch(harmony, type, "SwayAmplitude", nameof(SwayPostfix));
        }
        private static void Patch(Harmony harmony, Type type, string property, string handler)
        {
            var getter = AccessTools.DeclaredPropertyGetter(type, property);
            if (getter == null || getter.ReturnType != typeof(float))
            { Log.Error("[MSC] CE ranged stance getter missing: " + property); return; }
            try { harmony.Patch(getter, postfix: new HarmonyMethod(typeof(RangedStanceEffects), handler)); }
            catch (Exception e) { Log.Error("[MSC] CE ranged stance patch failed: " + property + " " + e.Message); }
        }
        private static float Value(Pawn pawn, string key, float neutral)
        {
            var def = GameComponent_RangedStanceRegistry.Instance?.GetActiveStance(pawn);
            return def == null ? neutral : CombatStandsRangedMod.CurrentSettings?.GetEffect(def, key) ?? neutral;
        }
        public static void AccuracyPostfix(Verb __instance, ref float __result)
        {
            float offset = Value(CombatAttackGate.Actor(__instance), "accuracy", 0f);
            if (offset != 0f) __result = Mathf.Clamp(__result + offset, 0f, 1.5f);
        }
        public static void WarmupPostfix(Verb __instance, ref float __result)
            => __result *= Value(CombatAttackGate.Actor(__instance), "warmup", 1f);
        public static void SwayPostfix(Verb __instance, ref float __result)
            => __result *= Value(CombatAttackGate.Actor(__instance), "sway", 1f);
        public static float MovementFactor(Pawn pawn)
            => pawn?.equipment?.Primary?.def?.IsRangedWeapon == true ? Value(pawn, "move", 1f) : 1f;
    }
}
