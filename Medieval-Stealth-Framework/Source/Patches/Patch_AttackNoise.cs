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

        // Thread-local nested scope: only actual damage to this melee verb's
        // intended victim by its caster qualifies. Ranged/explosion damage does not.
        [ThreadStatic] internal static MeleeScope CurrentMelee;
        internal sealed class MeleeScope
        {
            internal Pawn Attacker, Victim;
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
        private static void Prefix(Verb __instance, out AttackNoiseHook.MeleeScope __state)
        {
            __state = AttackNoiseHook.CurrentMelee;
            var config = MedievalStealthMod.Config;
            AttackNoiseHook.CurrentMelee = config.Enabled && config.ExperimentalMeleeContact &&
                __instance.CasterPawn is Pawn attacker && __instance.CurrentTarget.Thing is Pawn victim
                ? new AttackNoiseHook.MeleeScope { Attacker = attacker, Victim = victim } : null;
        }

        private static void Postfix(Verb __instance, bool __result)
        {
            if (__result) AttackNoiseHook.Record(__instance, true);
        }

        private static Exception Finalizer(Exception __exception, AttackNoiseHook.MeleeScope __state)
        {
            AttackNoiseHook.CurrentMelee = __state;
            return __exception;
        }
    }
}
