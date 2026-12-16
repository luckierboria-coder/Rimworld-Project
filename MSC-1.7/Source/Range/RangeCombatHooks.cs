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
        [ThreadStatic] private static Pawn impactTarget;
        [ThreadStatic] private static ThingDef impactDef;
        [ThreadStatic] private static bool impactCharged;
        public struct ImpactScope
        {
            public Pawn target;
            public ThingDef source;
            public bool charged;
        }
        private static readonly ConditionalWeakTable<Thing, HashSet<int>> blastTargets = new();

        public static void Install(Harmony harmony)
        {
            Patch(harmony, "CombatExtended.Verb_LaunchProjectileCE", "TryCastShot", Type.EmptyTypes,
                null, nameof(ShotPostfix), null);
            Patch(harmony, "CombatExtended.BulletCE", "Impact", new[] { typeof(Thing) },
                nameof(ImpactPrefix), null, nameof(ImpactFinalizer));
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
            if (__result) GameComponent_RangedStanceRegistry.Instance?.RecordAttack(CombatAttackGate.Actor(__instance), WeaponStaminaCost.RangedAttack(__instance));
        }

        // Scope one actual primary CE damage submission per bullet impact.
        public static void ImpactPrefix(Thing __instance, Thing __0, out ImpactScope __state)
        {
            __state = new ImpactScope { target = impactTarget, source = impactDef, charged = impactCharged };
            impactTarget = __0 as Pawn;
            impactDef = __instance?.def;
            impactCharged = false;
        }

        public static Exception ImpactFinalizer(ImpactScope __state, Exception __exception)
        {
            impactTarget = __state.target; impactDef = __state.source; impactCharged = __state.charged;
            return __exception;
        }

        public static Pawn MasterAttacker(Pawn victim, DamageInfo info)
        {
            if (impactTarget != victim && activeExplosion == null) return null;
            var attacker = info.Instigator as Pawn;
            return GameComponent_RangedStanceRegistry.Instance?.IsMaster(attacker) == true ? attacker : null;
        }

        public static void RecordProjectileHit(Pawn pawn, DamageInfo info)
        {
            if (impactCharged || pawn != impactTarget || !CombatStamina.Eligible(pawn) || info.Amount <= 0f) return;
            impactCharged = true;
            GameComponent_RangedStanceRegistry.Instance?.RecordReceivedHit(pawn, WeaponStaminaCost.Hit(info, true, impactDef));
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
                GameComponent_RangedStanceRegistry.Instance?.RecordReceivedHit(pawn, WeaponStaminaCost.Hit(info, true));
        }
    }
}
