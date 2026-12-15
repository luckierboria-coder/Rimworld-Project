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
        public static void Install(Harmony harmony, Type ceMeleeVerb)
        {
            MethodInfo tryCastShot = AccessTools.Method(ceMeleeVerb, "TryCastShot");
            if (tryCastShot != null)
                harmony.Patch(tryCastShot, prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotPrefix)));
            else
                Log.Warning("[MSC: Melee] CE TryCastShot method was not found; attack fatigue hook was not installed.");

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
                    postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(DoParryPostfix)));
            }
            else
            {
                Log.Warning("[MSC: Melee] CE DoParry method was not found; riposte-specific fatigue hooks were not installed.");
            }

            MethodInfo pawnGetGizmos = AccessTools.Method(typeof(Pawn), nameof(Pawn.GetGizmos));
            if (pawnGetGizmos != null)
                harmony.Patch(pawnGetGizmos, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnGetGizmosPostfix)));
            else
                Log.Warning("[MSC: Melee] Pawn.GetGizmos was not found; stance Gizmos were not installed.");
        }

        public static void TryCastShotPrefix(Verb __instance)
        {
            Pawn caster = __instance?.CasterPawn;
            if (caster == null || (caster.stances != null && caster.stances.FullBodyBusy))
                return;

            MeleeGameComponent.Instance?.AddAttackFatigue(caster);
        }

        public static void ApplyMeleeDamagePostfix(Verb __instance, LocalTargetInfo target)
        {
            Pawn targetPawn = target.Thing as Pawn;
            if (targetPawn != null)
                MeleeGameComponent.Instance?.AddReceivedHitFatigue(targetPawn);
        }

        public static void DoParryPrefix(Verb __instance, Pawn defender, bool isRiposte)
        {
            if (isRiposte && defender != null)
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

        public static void PawnGetGizmosPostfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            __result = MeleeGizmoUtility.Append(__result, __instance);
        }
    }
}
