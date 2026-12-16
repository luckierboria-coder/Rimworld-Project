using System;
using System.Reflection;
using System.Collections.Generic;
using RimWorld;
using HarmonyLib;
using Verse;

namespace MSC.Core
{
    internal static class CombatAttackGate
    {
        private static Type ceLaunch, ceMelee;
        private static MethodInfo shooterGetter;
        private static bool actorReadFailed;
        private static readonly HashSet<MethodBase> installed = new();
        internal static Pawn Actor(Verb verb)
        {
            if (verb == null) return null;
            if (verb.CasterPawn is Pawn pawn) return pawn;
            if (shooterGetter == null || ceLaunch?.IsInstanceOfType(verb) != true) return null;
            try { return shooterGetter.Invoke(verb, null) as Pawn; }
            catch (Exception e)
            {
                if (!actorReadFailed) { actorReadFailed = true; Log.Warning("[MSC] CE ShooterPawn lookup failed: " + e.Message); }
                return null;
            }
        }
        // Only real attack execution is gated. Available, TryGetAttackVerb and
        // TryStartCastOn are used by native and third-party job/verb discovery.
        // Their results must remain native even when stamina is depleted.
        public static bool Gate(Verb __instance, ref bool __result)
        {
            if (CombatStamina.CanAttack(Actor(__instance))) return true;
            __result = false;
            return false;
        }
        internal static void Install(Harmony harmony, Type meleeType)
        {
            ceMelee = meleeType;
            ceLaunch = AccessTools.TypeByName("CombatExtended.Verb_LaunchProjectileCE");
            if (ceLaunch != null) shooterGetter = AccessTools.PropertyGetter(ceLaunch, "ShooterPawn");
            var ceShoot = AccessTools.TypeByName("CombatExtended.Verb_ShootCE");
            var vanillaMelee = AccessTools.TypeByName("Verse.Verb_MeleeAttack");
            var vanillaLaunch = AccessTools.TypeByName("Verse.Verb_LaunchProjectile");
            var types = new[] { ceLaunch, ceShoot, vanillaMelee, vanillaLaunch,
                AccessTools.TypeByName("CombatExtended.Verb_ThrowGrenade"),
                AccessTools.TypeByName("CombatExtended.Verb_ShootMortarCE") };
            foreach (var type in types) PatchVerbType(harmony, type);
            // Discover custom weapon Verb overrides once after Def loading, never in combat ticks.
            LongEventHandler.ExecuteWhenFinished(() => {
                var discovered = new HashSet<Type>();
                foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
                {
                    if (!def.IsWeapon || def.Verbs == null) continue;
                    foreach (var props in def.Verbs)
                    {
                        Type type = props?.verbClass;
                        if (type == null || !typeof(Verb).IsAssignableFrom(type) ||
                            !(props.IsMeleeAttack || props.defaultProjectile != null ||
                              ceLaunch?.IsAssignableFrom(type) == true || ceMelee?.IsAssignableFrom(type) == true)) continue;
                        for (var t = type; t != null && t != typeof(Verb); t = t.BaseType)
                            if (discovered.Add(t))
                            {
                                PatchVerbType(harmony, t);
                                global::MSC.Range.RangeCombatHooks.RegisterShotOverride(harmony, t);
                            }
                    }
                }
                Log.Message("[MSC] Exhaustion gate audited " + discovered.Count + " loaded weapon Verb types.");
            });
        }
        private static void PatchVerbType(Harmony harmony, Type type)
        {
            if (type == null || type == typeof(Verb) || type == ceMelee) return;
            // The base CE melee action already gates and accounts for itself.
            // Never patch shared availability or target-selection methods.
            var method = AccessTools.DeclaredMethod(type, "TryCastShot", Type.EmptyTypes);
            if (method == null || method.IsAbstract || method.IsStatic ||
                method.ReturnType != typeof(bool) || !installed.Add(method)) return;
            try
            {
                harmony.Patch(method, prefix: new HarmonyMethod(typeof(CombatAttackGate), nameof(Gate))
                { priority = Priority.First });
            }
            catch (Exception e) { Log.Error("[MSC] Attack execution gate failed: " + method + " " + e.Message); }
        }
    }
}
