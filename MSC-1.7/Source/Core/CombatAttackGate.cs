using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace MSC.Core
{
    internal static class CombatAttackGate
    {
        private static Type ceLaunch, ceMelee;
        private static MethodInfo shooterGetter;
        private static bool actorReadFailed;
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
        private static bool IsAttack(Verb verb)
        {
            if (verb?.verbProps == null) return false;
            return ceLaunch?.IsInstanceOfType(verb) == true || ceMelee?.IsInstanceOfType(verb) == true ||
                verb.verbProps.IsMeleeAttack || verb.verbProps.defaultProjectile != null ||
                verb.EquipmentSource?.def?.IsRangedWeapon == true;
        }
        public static bool Gate(Verb __instance, ref bool __result)
        {
            if (!IsAttack(__instance) || CombatStamina.CanAttack(Actor(__instance))) return true;
            __result = false; return false;
        }
        internal static void Install(Harmony harmony, Type meleeType)
        {
            ceMelee = meleeType;
            ceLaunch = AccessTools.TypeByName("CombatExtended.Verb_LaunchProjectileCE");
            if (ceLaunch != null) shooterGetter = AccessTools.PropertyGetter(ceLaunch, "ShooterPawn");
            var ceShoot = AccessTools.TypeByName("CombatExtended.Verb_ShootCE");
            var vanillaMelee = AccessTools.TypeByName("Verse.Verb_MeleeAttack");
            var vanillaLaunch = AccessTools.TypeByName("Verse.Verb_LaunchProjectile");
            var types = new[] { typeof(Verb), ceMelee, ceLaunch, ceShoot, vanillaMelee, vanillaLaunch };
            foreach (var type in types)
            {
                if (type == null) continue;
                foreach (var method in AccessTools.GetDeclaredMethods(type))
                {
                    if (method.IsAbstract || method.ReturnType != typeof(bool)) continue;
                    bool availability = method.Name == "Available" || method.Name == "TryStartCastOn";
                    bool execution = method.Name == "TryCastShot" && type != ceMelee && type != typeof(Verb);
                    if (!availability && !execution) continue;
                    try { harmony.Patch(method, prefix: new HarmonyMethod(typeof(CombatAttackGate), nameof(Gate))); }
                    catch (Exception e) { Log.Error("[MSC] Attack gate patch failed: " + method + " " + e.Message); }
                }
            }
        }
    }
}
