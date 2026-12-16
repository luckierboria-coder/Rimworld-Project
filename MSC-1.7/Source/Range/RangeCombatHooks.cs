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
        [ThreadStatic] private static int impactMasterId, explodingMasterId;
        private sealed class LaunchCredit { public int pawnId; }
        private static ConditionalWeakTable<object, LaunchCredit> launchCredits = new();
        internal static void ClearLaunchCredits() => launchCredits = new();
        private static int MasterId(object thing) => thing != null && launchCredits.TryGetValue(thing, out var credit) ? credit.pawnId : 0;
        private static void Mark(object thing, int id)
        {
            if (thing == null) return;
            if (id > 0) launchCredits.GetValue(thing, static _ => new LaunchCredit()).pawnId = id;
            else launchCredits.Remove(thing);
        }
        public static void MarkLaunchPrefix(Thing __instance, Thing __0)
        {
            int id = currentShot.actor == __0 ? currentShot.masterId : 0;
            if (id == 0 && explodingMasterId > 0 && __0?.thingIDNumber == explodingMasterId) id = explodingMasterId;
            if (id > 0) Mark(__instance, id);
        }
        public static void CreditExposePostfix(object __instance)
        {
            if (SafeUninstall.Prepared) return;
            int id = MasterId(__instance);
            Scribe_Values.Look(ref id, "mscLaunchMasterId", 0);
            if (Scribe.mode == LoadSaveMode.LoadingVars) Mark(__instance, id);
        }
        public static void ProjectileExplosionPrefix(object __instance, out int __state)
        { __state = explodingMasterId; explodingMasterId = MasterId(__instance); }
        public static Exception ProjectileExplosionFinalizer(int __state, Exception __exception)
        { explodingMasterId = __state; return __exception; }
        private static Type travelingShell;
        private static readonly FieldInfo explosionInstigator = AccessTools.Field(typeof(Explosion), "instigator");
        public static void MarkExplosionPrefix(Thing __instance)
        {
            int id = explodingMasterId > 0 ? explodingMasterId : impactMasterId;
            if (id > 0 && explosionInstigator?.GetValue(__instance) is Pawn pawn && pawn.thingIDNumber == id)
                Mark(__instance, id);
        }
        public static void MarkWorldShellPostfix(object __result)
        {
            int id = explodingMasterId > 0 ? explodingMasterId : currentShot.masterId;
            if (id > 0 && travelingShell?.IsInstanceOfType(__result) == true) Mark(__result, id);
        }
        public static void RewardMaster(Pawn pawn, bool killed)
        {
            var settings = CombatStandsRangedMod.CurrentSettings;
            float percent = killed ? settings?.masterKillRecovery ?? 10f : settings?.masterDownRecovery ?? 10f;
            float reward = CombatStamina.Maximum * UnityEngine.Mathf.Clamp(percent, 0f, 100f) / 100f;
            if (currentShot.actor == pawn) currentShot.reward += reward;
            else CombatStamina.Restore(pawn, reward);
        }
        [ThreadStatic] private static Pawn impactTarget;
        [ThreadStatic] private static ThingDef impactDef;
        [ThreadStatic] private static bool impactCharged;
        public struct ImpactScope
        {
            public Pawn target;
            public ThingDef source;
            public bool charged;
            public int masterId;
        }
        private struct ShotFrame
        {
            public Verb verb;
            public Pawn actor;
            public float factor;
            public bool succeeded;
            public int masterId;
            public float reward;
        }
        public struct ShotScope
        {
            internal bool owns, entered;
            internal Verb previousVerb;
            internal Pawn previousActor;
            internal float previousFactor;
            internal bool previousSucceeded;
            internal int previousMasterId;
            internal float previousReward;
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
            var projectile = AccessTools.TypeByName("CombatExtended.ProjectileCE");
            if (projectile != null)
            {
                foreach (var method in AccessTools.GetDeclaredMethods(projectile))
                {
                    if (method.Name != "Launch" && method.Name != "Throw" && method.Name != "RayCast") continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length == 0 || parameters[0].ParameterType != typeof(Thing)) continue;
                    try { harmony.Patch(method, prefix: new HarmonyMethod(typeof(RangeCombatHooks), nameof(MarkLaunchPrefix))); }
                    catch (Exception e) { Log.Warning("[MSC] CE projectile credit hook failed: " + e.Message); }
                }
            }
            // Preserve launch credit through native CE world shell conversion and arrival.
            travelingShell = AccessTools.TypeByName("CombatExtended.TravelingShell");
            var maker = AccessTools.TypeByName("RimWorld.Planet.WorldObjectMaker");
            if (travelingShell != null && maker != null)
            {
                foreach (var method in AccessTools.GetDeclaredMethods(maker))
                {
                    if (method.Name != "MakeWorldObject" || !method.IsStatic || method.ReturnType == typeof(void)) continue;
                    try { harmony.Patch(method, postfix: new HarmonyMethod(typeof(RangeCombatHooks), nameof(MarkWorldShellPostfix))); }
                    catch (Exception e) { Log.Warning("[MSC] World shell credit hook failed: " + e.Message); }
                }
                Patch(harmony, "CombatExtended.ProjectileCE", "CreateShellWorldObject", Type.EmptyTypes,
                    nameof(ProjectileExplosionPrefix), null, nameof(ProjectileExplosionFinalizer));
                Patch(harmony, "CombatExtended.TravelingShell", "LaunchProjectile",
                    new[] { typeof(IntVec3), typeof(LocalTargetInfo), typeof(Map) }, nameof(ProjectileExplosionPrefix), null, nameof(ProjectileExplosionFinalizer));
                Patch(harmony, "CombatExtended.TravelingRaycast", "LaunchProjectile",
                    new[] { typeof(IntVec3), typeof(LocalTargetInfo), typeof(Map) }, nameof(ProjectileExplosionPrefix), null, nameof(ProjectileExplosionFinalizer));
                Patch(harmony, "CombatExtended.TravelingShell", "ExposeData", Type.EmptyTypes, null, nameof(CreditExposePostfix), null);
            }
            Patch(harmony, "CombatExtended.ProjectileCE", "ExposeData", Type.EmptyTypes, null, nameof(CreditExposePostfix), null);
            Patch(harmony, "CombatExtended.ProjectileCE", "Impact", new[] { typeof(Thing) }, nameof(ProjectileExplosionPrefix), null, nameof(ProjectileExplosionFinalizer));
            Patch(harmony, "CombatExtended.ExplosionCE", "StartExplosionCE", new[] { typeof(SoundDef), typeof(List<Thing>) }, nameof(MarkExplosionPrefix), null, null);
            Patch(harmony, "CombatExtended.ExplosionCE", "ExposeData", Type.EmptyTypes, null, nameof(CreditExposePostfix), null);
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
                previousActor = currentShot.actor, previousFactor = currentShot.factor, previousSucceeded = currentShot.succeeded,
                previousMasterId = currentShot.masterId, previousReward = currentShot.reward };
            // Snapshot equipment/ammo before single-use weapons destroy themselves or reload.
            currentShot = new ShotFrame { verb = __instance, actor = actor,
                factor = GameComponent_RangedStanceRegistry.Instance?.QuoteEvent(actor, false, WeaponStaminaCost.RangedAttack(__instance)) ?? 0f,
                masterId = GameComponent_RangedStanceRegistry.Instance?.IsMaster(actor) == true ? actor.thingIDNumber : 0 };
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
                factor = __state.previousFactor, succeeded = __state.previousSucceeded,
                masterId = __state.previousMasterId, reward = __state.previousReward };
            if (done.succeeded) { CombatStamina.Spend(done.actor, done.factor); CombatStamina.Restore(done.actor, done.reward); }
            return __exception;
        }

        // Scope one actual primary CE damage submission per bullet impact.
        public static void ImpactPrefix(Thing __instance, Thing __0, out ImpactScope __state)
        {
            __state = new ImpactScope { target = impactTarget, source = impactDef, charged = impactCharged, masterId = impactMasterId };
            impactTarget = __0 as Pawn;
            impactDef = __instance?.def;
            impactCharged = false;
            impactMasterId = MasterId(__instance);
        }

        public static Exception ImpactFinalizer(ImpactScope __state, Exception __exception)
        {
            impactTarget = __state.target; impactDef = __state.source; impactCharged = __state.charged; impactMasterId = __state.masterId;
            return __exception;
        }

        public static Pawn MasterAttacker(Pawn victim, DamageInfo info)
        {
            if (impactTarget != victim && activeExplosion == null) return null;
            var attacker = info.Instigator as Pawn;
            int id = activeExplosion != null ? MasterId(activeExplosion) : impactMasterId;
            return id > 0 && attacker?.thingIDNumber == id ? attacker : null;
        }

        public static float QuoteProjectileHit(Pawn pawn, DamageInfo info)
        {
            if (activeExplosion != null || impactCharged || pawn != impactTarget || !CombatStamina.Eligible(pawn) || info.Amount <= 0f) return 0f;
            impactCharged = true;
            return GameComponent_RangedStanceRegistry.Instance?.QuoteEvent(pawn, true, WeaponStaminaCost.Hit(info, true, impactDef)) ?? 0f;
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
        public static float QuoteExplosionHit(Pawn pawn, DamageInfo info)
        {
            if (activeExplosion == null || !CombatStamina.Eligible(pawn) || info.Amount <= 0f) return 0f;
            if (blastTargets.GetOrCreateValue(activeExplosion).Add(pawn.thingIDNumber))
            {
                // Preserve actual explosive projectile identity, if CE supplies one.
                var source = explosionProjectile?.GetValue(activeExplosion) as ThingDef;
                return GameComponent_RangedStanceRegistry.Instance?.QuoteEvent(pawn, true, WeaponStaminaCost.Hit(info, true, source)) ?? 0f;
            }
            return 0f;
        }
    }
}
