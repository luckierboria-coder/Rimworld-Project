using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace MedievalStealth.Patches
{
    // Never suppress TakeDamage itself. Scope only the synchronous visual
    // text creation for an identified hidden victim; unrelated/nested damage
    // replaces this scope until its finalizer restores the previous value.
    internal static class DamageTextScope
    {
        internal readonly struct State
        {
            internal readonly Map Map;
            internal readonly float X, Z;
            internal State(Map map, float x, float z) { Map = map; X = x; Z = z; }
        }

        [ThreadStatic] private static State current;

        internal static bool Enabled =>
            MedievalStealthMod.Config.ExperimentalHiddenDamageText && PawnPresentationPolicy.Enabled;

        internal static void Enter(Thing victim, out State previous)
        {
            previous = current;
            current = default;
            if (!Enabled || victim is not Pawn pawn || !pawn.Spawned ||
                PawnPresentationPolicy.Allows(pawn)) return;
            current = new State(pawn.Map, pawn.Position.x + .5f, pawn.Position.z + .5f);
        }

        internal static void Restore(State previous) => current = previous;

        internal static bool Suppress(Vector3 position, Map map) =>
            DamageTextPolicy.Suppress(Enabled, current.Map != null, map != null && map == current.Map,
                position.x - current.X, position.z - current.Z);
    }

    [HarmonyPatch]
    internal static class Patch_HiddenDamageTextScope
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(Thing), nameof(Thing.TakeDamage), new[] { typeof(DamageInfo) });
        private static bool Prepare() =>
            TargetMethod() is MethodInfo method && method.ReturnType == typeof(DamageWorker.DamageResult);

        private static void Prefix(Thing __instance, out DamageTextScope.State __state) =>
            DamageTextScope.Enter(__instance, out __state);
        private static Exception Finalizer(Exception __exception, DamageTextScope.State __state)
        {
            DamageTextScope.Restore(__state);
            return __exception;
        }
    }

    [HarmonyPatch]
    internal static class Patch_HiddenDamageTextMote
    {
        // Optional exact leading argument types and void return. A changed
        // or missing API leaves native rendering alone, without guessed fields.
        private static IEnumerable<MethodBase> Candidates()
        {
            var type = AccessTools.TypeByName("Verse.MoteMaker") ??
                AccessTools.TypeByName("RimWorld.MoteMaker");
            if (type == null) yield break;
            foreach (var method in AccessTools.GetDeclaredMethods(type))
            {
                if (method.Name != "ThrowText" || !method.IsStatic || method.ReturnType != typeof(void)) continue;
                var args = method.GetParameters();
                if (args.Length >= 3 && args[0].ParameterType == typeof(Vector3) &&
                    args[1].ParameterType == typeof(Map) && args[2].ParameterType == typeof(string))
                    yield return method;
            }
        }
        private static bool Prepare()
        {
            foreach (var unused in Candidates()) return true;
            Log.Warning("[MFSF] Optional hidden damage text adapter not found.");
            return false;
        }
        private static IEnumerable<MethodBase> TargetMethods() => Candidates();
        private static bool Prefix(Vector3 __0, Map __1) => !DamageTextScope.Suppress(__0, __1);
    }
}
