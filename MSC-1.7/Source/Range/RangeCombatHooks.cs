using System;
using System.Collections.Generic;
using System.Reflection;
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
        private struct ShotFrame
        {
            public Verb verb;
            public Pawn actor;
            public float factor;
            public bool succeeded;
        }
        public struct ShotScope
        {
            internal bool owns, entered;
            internal Verb previousVerb;
            internal Pawn previousActor;
            internal float previousFactor;
            internal bool previousSucceeded;
        }
        [ThreadStatic] private static ShotFrame currentShot;
        private static Type launchType;
        private static readonly HashSet<MethodBase> shotMethods = new();
        private static readonly FieldInfo explosionProjectile = AccessTools.Field(typeof(Explosion), "projectile");
        private static readonly ConditionalWeakTable<Thing, HashSet<int>> blastTargets = new();

        public static void Install(Harmony harmony)
        {
            launchType = AccessTools.TypeByName("CombatExtended.Verb_LaunchProjectileCE");
            if (launchType == null) Log.Error("[MSC] Required CE launch class missing.");
            else RegisterShotOverride(harmony, launchType);
            // CE grenade and world-target mortar overrides can bypass the base launch method.
            RegisterShotOverride(harmony, AccessTools.TypeByName("CombatExtended.Verb_ThrowGrenade"));
            RegisterShotOverride(harmony, AccessTools.TypeByName("CombatExtended.Verb_ShootMortarCE"));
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

        // Discover derived CE weapon verbs during the existing one-time Def audit.
        internal static void RegisterShotOverride(Harmony harmony, Type type)
        {
            if (launchType == null || type == null || !launchType.IsAssignableFrom(type)) return;
            var method = AccessTools.DeclaredMethod(type, "TryCastShot", Type.EmptyTypes);
            if (method == null || method.IsAbstract || method.ReturnType != typeof(bool) || !shotMethods.Add(method)) return;
            try
            {
                harmony.Patch(method,
                    prefix: new HarmonyMethod(typeof(RangeCombatHooks), nameof(ShotPrefix)) { priority = Priority.Last },
                    postfix: new HarmonyMethod(typeof(RangeCombatHooks), nameof(ShotPostfix)),
                    finalizer: new HarmonyMethod(typeof(RangeCombatHooks), nameof(ShotFinalizer)));
            }
            catch (Exception e) { Log.Error("[MSC] CE launch accounting hook failed: " + method + " : " + e.Message); }
        }

        public static void ShotPrefix(Verb __instance, out ShotScope __state)
        {
            __state = default;
            if (currentShot.verb == __instance)
            {
                __state.entered = true;
                return;
            }
            var actor = CombatAttackGate.Actor(__instance);
            if (!CombatStamina.Eligible(actor) || !CombatStamina.CanAttack(actor)) return;
            __state = new ShotScope { entered = true, owns = true, previousVerb = currentShot.verb,
                previousActor = currentShot.actor, previousFactor = currentShot.factor, previousSucceeded = currentShot.succeeded };
            // Snapshot equipment/ammo before single-use weapons destroy themselves or reload.
            currentShot = new ShotFrame { verb = __instance, actor = actor,
                factor = WeaponStaminaCost.RangedAttack(__instance) };
        }

        public static void ShotPostfix(Verb __instance, bool __result, ShotScope __state)
        {
            if (__state.entered && __result && currentShot.verb == __instance) currentShot.succeeded = true;
        }

        public static Exception ShotFinalizer(ShotScope __state, Exception __exception)
        {
            if (!__state.owns) return __exception;
            var done = currentShot;
            currentShot = new ShotFrame { verb = __state.previousVerb, actor = __state.previousActor,
                factor = __state.previousFactor, succeeded = __state.previousSucceeded };
            if (done.succeeded) GameComponent_RangedStanceRegistry.Instance?.RecordAttack(done.actor, done.factor);
            return __exception;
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
            {
                // Preserve actual explosive projectile identity, if CE supplies one.
                var source = explosionProjectile?.GetValue(activeExplosion) as ThingDef;
                GameComponent_RangedStanceRegistry.Instance?.RecordReceivedHit(pawn, WeaponStaminaCost.Hit(info, true, source));
            }
        }
    }
}
