using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    internal static class AttackNoiseHook
    {
        internal static MethodInfo FindShot(Type type)
        {
            var method = AccessTools.DeclaredMethod(type, "TryCastShot", Type.EmptyTypes);
            return method != null && !method.IsAbstract && method.ReturnType == typeof(bool) ? method : null;
        }

        internal static void Record(Verb verb, bool melee)
        {
            var config = MedievalStealthMod.Config;
            if (!config.Enabled || (!config.ExperimentalHearing && !config.ExperimentalAttackExposure)) return;
            Pawn pawn = verb.CasterPawn;
            if (pawn == null || !pawn.Spawned) return;
            var kind = melee ? NoiseKind.Melee : NoisePolicy.ClassifyRanged(
                verb.EquipmentSource?.def?.defName, config.NoiseBowOverrides,
                config.NoiseCrossbowOverrides, config.NoiseFirearmOverrides);
            MSFSightMapComponent.Get(pawn.Map)?.RecordAttack(pawn, kind);
        }
    }

    [HarmonyPatch]
    internal static class Patch_ProjectileAttackNoise
    {
        private static MethodBase TargetMethod() => AttackNoiseHook.FindShot(typeof(Verb_LaunchProjectile));
        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Projectile TryCastShot hook unavailable; projectile attack noise disabled.");
            return false;
        }
        private static void Postfix(Verb __instance, bool __result)
        {
            if (__result) AttackNoiseHook.Record(__instance, false);
        }
    }

    [HarmonyPatch]
    internal static class Patch_MeleeAttackNoise
    {
        private static MethodBase TargetMethod() => AttackNoiseHook.FindShot(typeof(Verb_MeleeAttack));
        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Melee TryCastShot hook unavailable; melee attack noise disabled.");
            return false;
        }
        private static void Postfix(Verb __instance, bool __result)
        {
            if (__result) AttackNoiseHook.Record(__instance, true);
        }
    }
}
