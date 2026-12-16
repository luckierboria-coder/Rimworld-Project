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
        [ThreadStatic] private static bool activeTryCastWasMaster;
        [ThreadStatic] private static Pawn activeRiposter;
        [ThreadStatic] private static bool activeRiposterWasMaster;

        public struct TryCastState
        {
            public Pawn previousCaster;
            public bool previousWasMaster;
            public Pawn caster;
            public bool validAttempt;
        }

        public struct RiposteState
        {
            public Pawn previousRiposter;
            public bool previousWasMaster;
        }

        public struct PawnTakeDamageState
        {
            public bool wasDowned;
            public bool wasDead;
            public Pawn meleeAttacker;
            public bool attackerWasMaster;
        }

        public static void Install(Harmony harmony, Type ceMeleeVerb)
        {
            MethodInfo tryCastShot = AccessTools.Method(ceMeleeVerb, "TryCastShot");
            if (tryCastShot != null)
            {
                harmony.Patch(tryCastShot,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotPrefix)),
                    finalizer: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotFinalizer)),
                    postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotPostfix)));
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

            MethodInfo takeDamage = AccessTools.Method(typeof(Pawn), nameof(Pawn.TakeDamage), new[] { typeof(DamageInfo) });
            if (takeDamage != null)
            {
                harmony.Patch(takeDamage,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TakeDamagePrefix)),
                    postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TakeDamagePostfix)));
            }
            else
            {
                Log.Warning("[MSC: Melee] Pawn.TakeDamage(DamageInfo) was not found; riposte damage and Master event hooks were not installed.");
            }

            MethodInfo pawnTick = AccessTools.DeclaredMethod(typeof(Pawn), "Tick");
            if (pawnTick != null)
                harmony.Patch(pawnTick, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnTickPostfix)));
            else
                Log.Warning("[MSC: Melee] Pawn.Tick was not found; NPC stance AI will not be scheduled.");

            MethodInfo pawnSpawnSetup = AccessTools.Method(typeof(Pawn), nameof(Pawn.SpawnSetup), new[] { typeof(Map), typeof(bool) });
            if (pawnSpawnSetup != null)
                harmony.Patch(pawnSpawnSetup, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnSpawnSetupPostfix)));
            else
                Log.Warning("[MSC: Melee] Pawn.SpawnSetup(Map,bool) was not found; generated-Pawn mastery initialization was not installed.");

            MethodInfo pawnDestroy = AccessTools.DeclaredMethod(typeof(Pawn), nameof(Pawn.Destroy), new[] { typeof(DestroyMode) });
            if (pawnDestroy != null)
                harmony.Patch(pawnDestroy, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnDestroyPostfix)));
            else
            {
                MethodInfo thingDestroy = AccessTools.Method(typeof(Thing), nameof(Thing.Destroy), new[] { typeof(DestroyMode) });
                if (thingDestroy != null)
                    harmony.Patch(thingDestroy, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(ThingDestroyPostfix)));
                else
                    Log.Warning("[MSC: Melee] Destroy(DestroyMode) was not found; destroyed-Pawn mastery cleanup was not installed.");
            }

            MethodInfo pawnGetGizmos = AccessTools.Method(typeof(Pawn), nameof(Pawn.GetGizmos));
            if (pawnGetGizmos != null)
                harmony.Patch(pawnGetGizmos, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnGetGizmosPostfix)));
            else
                Log.Warning("[MSC: Melee] Pawn.GetGizmos was not found; stance Gizmos were not installed.");
        }

        public static void TryCastShotPrefix(Verb __instance, out TryCastState __state)
        {
            Pawn caster = __instance?.CasterPawn;
            bool validAttempt = caster != null && !(caster.stances != null && caster.stances.FullBodyBusy);

            __state = new TryCastState
            {
                previousCaster = activeTryCastCaster,
                previousWasMaster = activeTryCastWasMaster,
                caster = caster,
                validAttempt = validAttempt
            };

            activeTryCastCaster = caster;
            activeTryCastWasMaster = caster != null &&
                MeleeGameComponent.Instance?.GetStance(caster) == MeleeStance.Master;

            if (validAttempt)
                MeleeGameComponent.Instance?.AddAttackFatigue(caster);
        }

        public static void TryCastShotPostfix(bool __result, TryCastState __state)
        {
            if (!__result && __state.validAttempt)
                MeleeWeaponMastery.RecordMiss(__state.caster);
        }

        public static Exception TryCastShotFinalizer(TryCastState __state, Exception __exception)
        {
            activeTryCastCaster = __state.previousCaster;
            activeTryCastWasMaster = __state.previousWasMaster;
            return __exception;
        }

        public static void ApplyMeleeDamagePostfix(Verb __instance, LocalTargetInfo target)
        {
            Pawn attacker = __instance?.CasterPawn;
            if (attacker != null)
                MeleeWeaponMastery.RecordHit(attacker);

            Pawn targetPawn = target.Thing as Pawn;
            if (targetPawn != null)
                MeleeGameComponent.Instance?.AddReceivedHitFatigue(targetPawn);
        }

        public static void DoParryPrefix(Verb __instance, Pawn defender, Thing parryThing, bool isRiposte, out RiposteState __state)
        {
            __state = new RiposteState
            {
                previousRiposter = activeRiposter,
                previousWasMaster = activeRiposterWasMaster
            };

            if (defender == null)
                return;

            MeleeWeaponMastery.RecordParry(defender, parryThing);

            if (!isRiposte)
                return;

            activeRiposter = defender;
            activeRiposterWasMaster = MeleeGameComponent.Instance?.GetStance(defender) == MeleeStance.Master;
            MeleeGameComponent.Instance?.AddAttackFatigue(defender);
        }

        public static void DoParryPostfix(Verb __instance, Pawn defender, Thing parryThing, bool isRiposte)
        {
            if (!isRiposte || !(parryThing is Apparel))
                return;

            // CE shield-bash ripostes call caster.TakeDamage directly and bypass ApplyMeleeDamageToTarget.
            Pawn originalAttacker = __instance?.CasterPawn;
            if (originalAttacker != null)
            {
                MeleeGameComponent.Instance?.AddReceivedHitFatigue(originalAttacker);
                MeleeWeaponMastery.RecordHit(defender, parryThing);
            }
        }

        public static Exception DoParryFinalizer(RiposteState __state, Exception __exception)
        {
            activeRiposter = __state.previousRiposter;
            activeRiposterWasMaster = __state.previousWasMaster;
            return __exception;
        }

        public static void ComparativeChancePrefix(Pawn attacker, Pawn defender, StatDef stat, ref float baseChance)
        {
            if (activeTryCastCaster == null || attacker == null || attacker == activeTryCastCaster ||
                stat == null || stat.defName != "MeleeCritChance")
                return;

            MeleeStance stance = MeleeGameComponent.Instance?.GetStance(attacker) ?? MeleeStance.None;
            float fit = MeleeWeaponMastery.GetWeaponFitCoefficient(attacker, stance);
            if (stance == MeleeStance.Counter)
                baseChance += Setting("Stance.Counter.RiposteChanceOffset", 0.10f) * fit;
            else if (stance == MeleeStance.Skirmish)
            {
                float factor = Setting("Stance.Skirmish.CounterFactor", 0.80f);
                baseChance *= 1f + (factor - 1f) * fit;
            }
        }

        public static void TakeDamagePrefix(Thing __instance, ref DamageInfo dinfo, out PawnTakeDamageState __state)
        {
            if (!(__instance is Pawn victim)) { __state = default; return; }
            global::MSC.Range.RangeCombatHooks.RecordExplosionHit(victim, dinfo);
            Pawn meleeAttacker = null;
            bool attackerWasMaster = false;

            if (activeRiposter != null && dinfo.Instigator == activeRiposter)
            {
                meleeAttacker = activeRiposter;
                attackerWasMaster = activeRiposterWasMaster;

                float factor = MeleeGameComponent.Instance?.GetRiposteDamageFactor(activeRiposter) ?? 1f;
                if (factor != 1f)
                    dinfo.SetAmount(dinfo.Amount * factor);
            }
            else if (activeTryCastCaster != null && dinfo.Instigator == activeTryCastCaster)
            {
                meleeAttacker = activeTryCastCaster;
                attackerWasMaster = activeTryCastWasMaster;
            }

            __state = new PawnTakeDamageState
            {
                wasDowned = victim.Downed,
                wasDead = victim.Dead,
                meleeAttacker = meleeAttacker,
                attackerWasMaster = attackerWasMaster
            };
        }

        public static void TakeDamagePostfix(Thing __instance, PawnTakeDamageState __state)
        {
            if (!(__instance is Pawn victim) || __state.meleeAttacker == null || !__state.attackerWasMaster)
                return;

            MeleeGameComponent component = MeleeGameComponent.Instance;
            if (component == null)
                return;

            if (!__state.wasDowned && victim.Downed)
                component.RecoverMasterEventFatigue(__state.meleeAttacker, false);

            if (!__state.wasDead && victim.Dead)
                component.RecoverMasterEventFatigue(__state.meleeAttacker, true);
        }

        public static void PawnTickPostfix(Pawn __instance)
        {
            MeleeNpcStanceAI.OnPawnTick(__instance);
        }

        public static void PawnSpawnSetupPostfix(Pawn __instance)
        {
            MeleeWeaponMastery.InitializeGeneratedPawn(__instance);
        }

        public static void PawnDestroyPostfix(Pawn __instance)
        {
            ForgetPawn(__instance);
        }

        public static void ThingDestroyPostfix(Thing __instance)
        {
            if (__instance is Pawn pawn)
                ForgetPawn(pawn);
        }

        private static void ForgetPawn(Pawn pawn)
        {
            MeleeGameComponent.Instance?.ForgetPawn(pawn);
            MSC.Core.CombatStamina.Forget(pawn);
            MSC.Range.GameComponent_RangedStanceRegistry.Instance?.ForgetPawn(pawn);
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
