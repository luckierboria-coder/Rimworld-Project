using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    internal static class EnvironmentalNoiseHook
    {
        // Resolve only a unique concrete original method. Missing or ambiguous
        // runtime APIs leave vanilla untouched; no guessed overload is patched.
        internal static MethodBase UniqueVoid(Type type, string name)
        {
            MethodInfo match = null;
            foreach (var method in AccessTools.GetDeclaredMethods(type))
            {
                if (method.Name != name || method.IsAbstract || method.IsStatic ||
                    method.ReturnType != typeof(void)) continue;
                if (match != null) return null;
                match = method;
            }
            return match;
        }

        internal static bool Enabled => MedievalStealthMod.Config.Enabled &&
            MedievalStealthMod.Config.ExperimentalHearing;

        internal static void Record(Thing thing, NoiseKind kind)
        {
            if (Enabled && thing != null && thing.Spawned)
                MSFSightMapComponent.Get(thing.Map)?.RecordEnvironmentalNoise(thing.Position, kind);
        }
    }

    [HarmonyPatch]
    internal static class Patch_ExplosionNoise
    {
        private static MethodBase TargetMethod() =>
            EnvironmentalNoiseHook.UniqueVoid(typeof(Explosion), "StartExplosion");
        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Explosion.StartExplosion hook unavailable; explosion noise disabled.");
            return false;
        }
        private static void Postfix(Explosion __instance) =>
            EnvironmentalNoiseHook.Record(__instance, NoiseKind.Explosion);
    }

    [HarmonyPatch]
    internal static class Patch_DoorNoise
    {
        private static MethodBase TargetMethod() =>
            EnvironmentalNoiseHook.UniqueVoid(typeof(Building_Door), "DoorOpen");
        private static bool Prepare()
        {
            if (TargetMethod() != null) return true;
            Log.Warning("[MFSF] Building_Door.DoorOpen hook unavailable; door noise disabled.");
            return false;
        }
        private static void Prefix(Building_Door __instance, out bool __state) =>
            __state = EnvironmentalNoiseHook.Enabled && !__instance.Open;
        private static void Postfix(Building_Door __instance, bool __state)
        {
            if (__state && __instance.Open)
                EnvironmentalNoiseHook.Record(__instance, NoiseKind.Door);
        }
    }

    [HarmonyPatch]
    internal static class Patch_MeleeDamageContact
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(Thing), nameof(Thing.TakeDamage), new[] { typeof(DamageInfo) });
        private static bool Prepare()
        {
            if (TargetMethod() is MethodInfo method &&
                method.ReturnType == typeof(DamageWorker.DamageResult)) return true;
            Log.Warning("[MFSF] Thing.TakeDamage result hook unavailable; direct melee contact disabled.");
            return false;
        }
        private static void Postfix(Thing __instance, DamageInfo __0, DamageWorker.DamageResult __result)
        {
            var scope = AttackNoiseHook.CurrentMelee;
            if (scope == null || __instance != scope.Victim || __0.Instigator != scope.Attacker ||
                __result == null || __result.totalDamageDealt <= 0f) return;
            if (scope.Victim.Spawned && scope.Attacker.Spawned)
                MSFSightMapComponent.Get(scope.Victim.Map)?.RecordMeleeContact(scope.Victim, scope.Attacker);
        }
    }
}
