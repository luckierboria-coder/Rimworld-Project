using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;
using RimWorld;
using MSC.Core;

namespace MSC.Melee
{
    internal static class MeleeHarmonyPatches
    {
        private static readonly Type ceShieldType = AccessTools.TypeByName("CombatExtended.Apparel_Shield");
        [ThreadStatic] private static Pawn activeTryCastCaster;
        [ThreadStatic] private static bool activeTryCastWasMaster;
        [ThreadStatic] private static Pawn activeRiposter;
        [ThreadStatic] private static bool activeRiposterWasMaster;
        [ThreadStatic] private static Pawn meleeHitTarget;
        [ThreadStatic] private static Pawn meleeHitAttacker;
        [ThreadStatic] private static bool meleeHitCharged;
        public struct HitScope
        {
            public Pawn previousTarget, previousAttacker;
            public bool previousCharged;
        }
        private static HitScope EnterHit(Pawn target, Pawn attacker)
        {
            var old = new HitScope { previousTarget = meleeHitTarget, previousAttacker = meleeHitAttacker, previousCharged = meleeHitCharged };
            meleeHitTarget = target; meleeHitAttacker = attacker; meleeHitCharged = false;
            return old;
        }
        private static void ExitHit(HitScope old)
        {
            meleeHitTarget = old.previousTarget; meleeHitAttacker = old.previousAttacker; meleeHitCharged = old.previousCharged;
        }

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
            public bool shieldScope;
            public HitScope hitScope;
        }

        public struct PawnTakeDamageState
        {
            public bool wasDowned;
            public bool wasDead;
            public Pawn meleeAttacker;
            public bool attackerWasMaster;
            public Pawn rangedMaster;
        }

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
                harmony.Patch(applyDamage,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(ApplyMeleeDamagePrefix)),
                    finalizer: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(ApplyMeleeDamageFinalizer)));
            else
                Log.Warning("[MSC: Melee] CE ApplyMeleeDamageToTarget(LocalTargetInfo) was not found; received-hit fatigue hook was not installed.");

            // CE explicitly invokes the vanilla Hediff melee verb for this riposte branch.
            var hediffType = AccessTools.TypeByName("Verse.Verb_MeleeApplyHediff")
                ?? AccessTools.TypeByName("RimWorld.Verb_MeleeApplyHediff");
            var hediffApply = hediffType == null ? null :
                AccessTools.DeclaredMethod(hediffType, "ApplyMeleeDamageToTarget", new[] { typeof(LocalTargetInfo) });
            if (hediffApply != null)
            {
                try { harmony.Patch(hediffApply,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(HediffRipostePrefix)),
                    finalizer: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(HediffRiposteFinalizer))); }
                catch (Exception e) { Log.Warning("[MSC] Hediff riposte hook unavailable: " + e.Message); }
            }
            else Log.Warning("[MSC] Hediff riposte signature not found; special direct-effect riposte needs verification.");

            MethodInfo doParry = AccessTools.Method(ceMeleeVerb, "DoParry", new[] { typeof(Pawn), typeof(Thing), typeof(bool), typeof(bool) });
            if (doParry != null)
            {
                harmony.Patch(doParry,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(DoParryPrefix)),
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
                harmony.Patch(comparativeChance, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(ComparativeChancePostfix)));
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
                Log.Warning("[MSC: Melee] Pawn.SpawnSetup(Map,bool) was not found; permanent unlock initialization was not installed.");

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

        public static bool TryCastShotPrefix(Verb __instance, ref bool __result, out TryCastState __state)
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

            if (!CombatStamina.CanAttack(caster))
            { __result = false; return false; }
            activeTryCastCaster = caster;
            activeTryCastWasMaster = caster != null &&
                MeleeGameComponent.Instance?.GetStance(caster) == MeleeStance.Master;

            if (validAttempt)
                MeleeGameComponent.Instance?.AddAttackFatigue(caster, WeaponStaminaCost.MeleeAttack(__instance));
            return true;
        }

        public static Exception TryCastShotFinalizer(TryCastState __state, Exception __exception)
        {
            activeTryCastCaster = __state.previousCaster;
            activeTryCastWasMaster = __state.previousWasMaster;
            return __exception;
        }

        public static void ApplyMeleeDamagePrefix(Verb __instance, LocalTargetInfo target, out HitScope __state)
        {
            var attacker = __instance?.CasterPawn;
            __state = EnterHit(target.Thing as Pawn, attacker);
            if (attacker != null && attacker == activeRiposter)
                MeleeGameComponent.Instance?.AddAttackFatigue(attacker, WeaponStaminaCost.MeleeAttack(__instance));
        }

        public static Exception ApplyMeleeDamageFinalizer(HitScope __state, Exception __exception)
        {
            ExitHit(__state);
            return __exception;
        }

        public struct HediffRiposteScope
        {
            public bool entered;
            public HitScope hit;
        }

        public static void HediffRipostePrefix(Verb __instance, LocalTargetInfo __0, out HediffRiposteScope __state)
        {
            __state = default;
            var attacker = __instance?.CasterPawn;
            if (attacker == null || attacker != activeRiposter) return;
            __state.entered = true;
            __state.hit = EnterHit(__0.Thing as Pawn, attacker);
            // A non-damaging Hediff application still costs the attacking pawn stamina.
            MeleeGameComponent.Instance?.AddAttackFatigue(attacker, WeaponStaminaCost.MeleeAttack(__instance));
        }

        public static Exception HediffRiposteFinalizer(HediffRiposteScope __state, Exception __exception)
        {
            if (__state.entered) ExitHit(__state.hit);
            return __exception;
        }

        public static void DoParryPrefix(Verb __instance, Pawn defender, Thing parryThing, ref bool isRiposte, out RiposteState __state)
        {
            __state = new RiposteState
            {
                previousRiposter = activeRiposter,
                previousWasMaster = activeRiposterWasMaster
            };

            if (defender == null)
                return;

            if (isRiposte && !CombatStamina.CanAttack(defender)) isRiposte = false;

            if (!isRiposte)
                return;

            activeRiposter = defender;
            activeRiposterWasMaster = MeleeGameComponent.Instance?.GetStance(defender) == MeleeStance.Master;
            if (parryThing != null && ceShieldType?.IsInstanceOfType(parryThing) == true)
            {
                __state.shieldScope = true;
                __state.hitScope = EnterHit(__instance?.CasterPawn, defender);
                MeleeGameComponent.Instance?.AddAttackFatigue(defender, WeaponStaminaCost.ShieldAttack(parryThing));
            }
        }

        public static Exception DoParryFinalizer(RiposteState __state, Exception __exception)
        {
            if (__state.shieldScope) ExitHit(__state.hitScope);
            activeRiposter = __state.previousRiposter;
            activeRiposterWasMaster = __state.previousWasMaster;
            return __exception;
        }

        public static void ComparativeChancePostfix(Pawn attacker, Pawn defender, StatDef stat, ref float __result)
        {
            if (activeTryCastCaster == null || attacker == null || attacker == activeTryCastCaster ||
                defender != activeTryCastCaster || stat?.defName != "MeleeCritChance") return;
            // CE uses its comparative crit roll for the defender's riposte.
            // Modify only that returned chance, never the active attacker's crit roll.
            if (!CombatStamina.CanAttack(attacker)) { __result = 0f; return; }
            MeleeStance stance = MeleeGameComponent.Instance?.GetStance(attacker) ?? MeleeStance.None;
            if (stance != MeleeStance.Counter && stance != MeleeStance.Skirmish) return;
            float offset = stance == MeleeStance.Counter ? Setting("Stance.Counter.RiposteChanceOffset", 0.10f)
                : Setting("Stance.Skirmish.RiposteChanceOffset", -0.10f);
            __result = UnityEngine.Mathf.Clamp01(__result + offset * MeleeWeaponMastery.GetWeaponFitCoefficient(attacker, stance));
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

            }
            else if (activeTryCastCaster != null && dinfo.Instigator == activeTryCastCaster)
            {
                meleeAttacker = activeTryCastCaster;
                attackerWasMaster = activeTryCastWasMaster;
            }

            if (!meleeHitCharged && victim == meleeHitTarget && meleeHitAttacker != null &&
                dinfo.Instigator == meleeHitAttacker && dinfo.Amount > 0f)
            {
                meleeHitCharged = true;
                MeleeGameComponent.Instance?.AddReceivedHitFatigue(victim, WeaponStaminaCost.Hit(dinfo, false));
            }
            global::MSC.Range.RangeCombatHooks.RecordProjectileHit(victim, dinfo);
            __state = new PawnTakeDamageState
            {
                wasDowned = victim.Downed,
                wasDead = victim.Dead,
                meleeAttacker = meleeAttacker,
                attackerWasMaster = attackerWasMaster,
                rangedMaster = global::MSC.Range.RangeCombatHooks.MasterAttacker(victim, dinfo)
            };
        }

        public static void TakeDamagePostfix(Thing __instance, PawnTakeDamageState __state)
        {
            if (!(__instance is Pawn victim)) return;
            if (__state.rangedMaster != null)
            {
                var range = global::MSC.Range.GameComponent_RangedStanceRegistry.Instance;
                if (!__state.wasDowned && victim.Downed) range?.RecoverMaster(__state.rangedMaster, false);
                if (!__state.wasDead && victim.Dead) range?.RecoverMaster(__state.rangedMaster, true);
            }
            if (__state.meleeAttacker == null || !__state.attackerWasMaster) return;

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
            global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?.ValidateActive(__instance);
            MeleeNpcStanceAI.OnPawnTick(__instance);
        }

        public static void PawnSpawnSetupPostfix(Pawn __instance)
        {
            PermanentStanceUnlocks.CaptureCurrent(__instance);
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
            __result = global::MSC.Range.RangedStanceGizmos.Append(MeleeGizmoUtility.Append(__result, __instance), __instance);
        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
