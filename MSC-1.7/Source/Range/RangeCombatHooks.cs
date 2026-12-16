using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MSC.Core;
using Verse;

namespace MSC.Range
{
    // Audited CE Development source bc7503827000a336c1aaec6016ef865cf34bfc6b.
    internal static class RangeCombatHooks
    {
        [ThreadStatic] private static Thing activeExplosion;
        private static readonly ConditionalWeakTable<Thing, HashSet<int>> blastTargets = new();

        public static void Install(Harmony harmony)
        {
            Patch(harmony, "CombatExtended.Verb_LaunchProjectileCE", "TryCastShot", Type.EmptyTypes,
                null, nameof(ShotPostfix), null);
            Patch(harmony, "CombatExtended.BulletCE", "Impact", new[] { typeof(Thing) },
                nameof(ImpactPrefix), null, null);
            Patch(harmony, "CombatExtended.ExplosionCE", "Tick", Type.EmptyTypes,
                nameof(ExplosionPrefix), null, nameof(ExplosionFinalizer));
        }

        private static void Patch(Harmony harmony, string typeName, string methodName, Type[] signature,
            string prefix, string postfix, string finalizer)
        {
            var type = AccessTools.TypeByName(typeName);
            var method = type == null ? null : AccessTools.DeclaredMethod(type, methodName, signature);
            if (method == null)
            {
                Log.Error("[MSC] Required CE stamina hook missing: " + typeName + "." + methodName);
                return;
            }
            HarmonyMethod H(string name) => name == null ? null : new HarmonyMethod(typeof(RangeCombatHooks), name);
            try { harmony.Patch(method, prefix: H(prefix), postfix: H(postfix), finalizer: H(finalizer)); }
            catch (Exception e) { Log.Error("[MSC] CE stamina hook failed: " + method + " : " + e); }
        }

        // CE's base launch method returns true only after a shot is launched;
        // patch the base, not Verb_ShootCE as well, and do not count each pellet.
        public static void ShotPostfix(Verb __instance, bool __result)
        {
            if (__result) GameComponent_RangedStanceRegistry.Instance?.RecordAttack(__instance.CasterPawn);
        }

        // Count the collision once before direct and secondary damage resolution.
        public static void ImpactPrefix(Thing __0)
        {
            if (__0 is Pawn pawn) GameComponent_RangedStanceRegistry.Instance?.RecordReceivedHit(pawn);
        }

        public static void ExplosionPrefix(Thing __instance, out Thing __state)
        {
            __state = activeExplosion;
            activeExplosion = __instance;
        }

        public static Exception ExplosionFinalizer(Thing __state, Exception __exception)
        {
            activeExplosion = __state;
            return __exception;
        }

        // Called from the existing damage patch, not a second TakeDamage patch.
        public static void RecordExplosionHit(Pawn pawn, DamageInfo info)
        {
            if (activeExplosion == null || !CombatStamina.Eligible(pawn) || info.Amount <= 0f) return;
            if (blastTargets.GetOrCreateValue(activeExplosion).Add(pawn.thingIDNumber))
                GameComponent_RangedStanceRegistry.Instance?.RecordReceivedHit(pawn);
        }
    }
}
