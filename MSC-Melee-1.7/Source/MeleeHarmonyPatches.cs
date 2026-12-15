using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;
using RimWorld;

namespace MSC.Melee
{
    internal static class MeleeHarmonyPatches
    {
        [ThreadStatic] private static Pawn activeTryCastCaster;
        [ThreadStatic] private static Pawn activeRiposter;

        public static void Install(Harmony harmony, Type ceMeleeVerb)
        {
            MethodInfo tryCastShot = AccessTools.Method(ceMeleeVerb, "TryCastShot");
            if (tryCastShot != null)
            {
                harmony.Patch(tryCastShot,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotPrefix)),
                    finalizer: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotFinalizer)));
            }
            else
            {
                Log.Warning("[MSC: Melee] CE TryCastShot method was not found; attack fatigue hook was not installed.");
            }

            MethodInfo applyDamage = AccessTools.Method(ceMeleeVerb, "ApplyMeleeDamageToTarget", new[] { typeof(LocalTargetInfo) });
            if (applyDamage != null)
                harmony.Patch(applyDamage, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(ApplyMeleeDamagePostfix)));
            else
                Log.Warning("[MSC: Melee] CE ApplyMeleeDamageToTarget(LocalTargetInfo) was not found; received-hit fatigue hook was not installed.");

            MethodInfo doParry = AccessTools.Method(ceMeleeVerb, "DoParry", new[] { typeof(Pawn), typeof(Thing), typeof(bool), typeof(bool) });
            if (doParry != null)
            {
                harmony.Patch(doParry,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(DoParryPrefix)),
                    postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(DoParryPostfix)),
                    finalizer: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(DoParryFinalizer)));
            }
            else
            {
                Log.Warning("[MSC: Melee] CE DoParry method was not found; riposte-specific fatigue hooks were not installed.");
            }

            MethodInfo comparativeChance = AccessTools.Method(
                ceMeleeVerb,
                "GetComparativeChanceAgainst",
                new[] { typeof(Pawn), typeof(Pawn), typeof(StatDef), typeof(float), typeof(float) });
            if (comparativeChance != null)
                harmony.Patch(comparativeChance, prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(ComparativeChancePrefix)));
            else
                Log.Warning("[MSC: Melee] CE GetComparativeChanceAgainst method was not found; stance riposte chance modifiers were not installed.");

            MethodInfo takeDamage = AccessTools.Method(typeof(Thing), nameof(Thing.TakeDamage), new[] { typeof(DamageInfo) });
            if (takeDamage != null)
                harmony.Patch(takeDamage, prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TakeDamagePrefix)));
            else
                Log.Warning("[MSC: Melee] Thing.TakeDamage(DamageInfo) was not found; stance riposte damage modifiers were not installed.");

            MethodInfo pawnGetGizmos = AccessTools.Method(typeof(Pawn), nameof(Pawn.GetGizmos));
            if (pawnGetGizmos != null)
                harmony.Patch(pawnGetGizmos, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnGetGizmosPostfix)));
            else
                Log.Warning("[MSC: Melee] Pawn.GetGizmos was not found; stance Gizmos were not installed.");
        }

        public static void TryCastShotPrefix(Verb __instance, out Pawn __state)
        {
            __state = activeTryCastCaster;
            Pawn caster = __instance?.CasterPawn;
            activeTryCastCaster = caster;

            if (caster == null || (caster.stances != null && caster.stances.FullBodyBusy))
                return;

            MeleeGameComponent.Instance?.AddAttackFatigue(caster);
        }

        public static Exception TryCastShotFinalizer(Pawn __state, Exception __exception)
        {
            activeTryCastCaster = __state;
            return __exception;
        }

        public static void ApplyMeleeDamagePostfix(Verb __instance, LocalTargetInfo target)
        {
            Pawn targetPawn = target.Thing as Pawn;
            if (targetPawn != null)
                MeleeGameComponent.Instance?.AddReceivedHitFatigue(targetPawn);
        }

        public static void DoParryPrefix(Verb __instance, Pawn defender, bool isRiposte, out Pawn __state)
        {
            __state = activeRiposter;
            if (!isRiposte || defender == null)
                return;

            activeRiposter = defender;
            MeleeGameComponent.Instance?.AddAttackFatigue(defender);
        }

        public static void DoParryPostfix(Verb __instance, Pawn defender, Thing parryThing, bool isRiposte)
        {
            if (!isRiposte || !(parryThing is Apparel))
                return;

            // CE shield-bash ripostes call caster.TakeDamage directly and bypass ApplyMeleeDamageToTarget.
            Pawn originalAttacker = __instance?.CasterPawn;
            if (originalAttacker != null)
                MeleeGameComponent.Instance?.AddReceivedHitFatigue(originalAttacker);
        }

        public static Exception DoParryFinalizer(Pawn __state, Exception __exception)
        {
            activeRiposter = __state;
            return __exception;
        }

        public static void ComparativeChancePrefix(Pawn attacker, Pawn defender, StatDef stat, ref float baseChance)
        {
            if (activeTryCastCaster == null || attacker == null || attacker == activeTryCastCaster ||
                stat == null || stat.defName != "MeleeCritChance")
                return;

            MeleeStance stance = MeleeGameComponent.Instance?.GetStance(attacker) ?? MeleeStance.None;
            if (stance == MeleeStance.Counter)
                baseChance += Setting("Stance.Counter.RiposteChanceOffset", 0.10f);
            else if (stance == MeleeStance.Skirmish)
                baseChance *= Setting("Stance.Skirmish.CounterFactor", 0.80f);
        }

        public static void TakeDamagePrefix(Thing __instance, ref DamageInfo dinfo)
        {
            if (activeRiposter == null || !(__instance is Pawn) || dinfo.Instigator != activeRiposter)
                return;

            float factor = MeleeGameComponent.Instance?.GetRiposteDamageFactor(activeRiposter) ?? 1f;
            if (factor != 1f)
                dinfo.SetAmount(dinfo.Amount * factor);
        }

        public static void PawnGetGizmosPostfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            __result = MeleeGizmoUtility.Append(__result, __instance);
        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
