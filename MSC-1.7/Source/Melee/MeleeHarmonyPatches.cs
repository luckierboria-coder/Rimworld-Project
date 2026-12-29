using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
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
        [ThreadStatic] private static Verb activeAttackVerb;
        [ThreadStatic] private static Verb statAttackVerb;
        [ThreadStatic] private static Verb activeRiposteVerb;
        [ThreadStatic] private static Pawn dodger;
        [ThreadStatic] private static float dodgeCost;
        [ThreadStatic] private static float attackReward, riposteReward;
        internal static Verb ActualAttackVerb(Pawn pawn)
            => statAttackVerb?.CasterPawn == pawn && statAttackVerb != null ? statAttackVerb :
               pawn == activeRiposter && activeRiposteVerb != null ? activeRiposteVerb :
               pawn == activeTryCastCaster ? activeAttackVerb : null;
        [ThreadStatic] private static bool activeTryCastWasMaster;
        [ThreadStatic] private static Pawn activeRiposter;
        [ThreadStatic] private static Pawn activeParryDefender;
        internal static bool InDefenseScope(Pawn pawn) => pawn != null && (pawn == activeRiposter || pawn == activeParryDefender);
        [ThreadStatic] private static bool activeRiposterWasMaster;
        [ThreadStatic] private static Pawn meleeHitTarget;
        [ThreadStatic] private static Pawn meleeHitAttacker;
        [ThreadStatic] private static bool meleeHitCharged;
        public struct HitScope
        {
            public Pawn previousTarget, previousAttacker;
            public bool previousCharged;
            public Verb previousRiposteVerb;
            public Pawn chargedActor;
            public float cost;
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
            public Pawn target;
            public bool validAttempt, entered, executed;
            public Verb previousVerb;
            public Pawn previousDodger;
            public float previousDodgeCost, previousReward, cost;
        }

        public struct RiposteState
        {
            public Pawn previousRiposter;
            public Pawn previousParryDefender;
            public bool previousWasMaster;
            public bool shieldScope;
            public Pawn defender;
            public float defenseCost, shieldCost, previousReward;
            public HitScope hitScope;
        }

        public struct PawnTakeDamageState
        {
            public bool wasDowned;
            public bool wasDead;
            public Pawn meleeAttacker;
            public bool attackerWasMaster;
            public Pawn rangedMaster;
            public float receivedCost;
        }

        private static void InstallPatch(Harmony harmony, MethodInfo original, HarmonyMethod prefix = null,
            HarmonyMethod postfix = null, HarmonyMethod transpiler = null, HarmonyMethod finalizer = null)
        {
            try
            {
                if (original.ReflectedType != original.DeclaringType)
                {
                    var declared = original.DeclaringType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
                    MethodInfo resolved = null;
                    foreach (var method in declared)
                        if (method.Module == original.Module && method.MetadataToken == original.MetadataToken)
                        { resolved = method; break; }
                    if (resolved == null) throw new InvalidOperationException("Cannot resolve declaring method");
                    original = resolved;
                }
                harmony.Patch(original, prefix: prefix, postfix: postfix, transpiler: transpiler, finalizer: finalizer);
            }
            catch (Exception e)
            {
                Log.Error("[MSC] Melee hook failed (feature unavailable): " + original + " : " + e);
            }
        }

        public static void Install(Harmony harmony, Type ceMeleeVerb)
        {
            MethodInfo tryCastShot = AccessTools.Method(ceMeleeVerb, "TryCastShot");
            if (tryCastShot != null)
            {
                InstallPatch(harmony, tryCastShot,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotPrefix)) { priority = Priority.Last },
                    postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotPostfix)),
                    finalizer: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TryCastShotFinalizer)),
                    transpiler: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(MeleeRollTranspiler)));
            }
            else
            {
                Log.Warning("[MSC: Melee] CE TryCastShot method was not found; attack fatigue hook was not installed.");
            }

            // Native CE dodge/parry eligibility and actual successful dodge branch.
            PatchDefense(harmony, ceMeleeVerb, "GetDodgeChance", nameof(DodgeChancePostfix));
            PatchDefense(harmony, ceMeleeVerb, "SoundDodge", nameof(DodgeExecutedPostfix));

            // Cooldown and damage stat lookups may occur outside TryCastShot.
            // Only use the actual melee Verb when its owner is the requesting Pawn.
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(VerbProperties)))
            {
                if (method.Name != "AdjustedCooldown" && method.Name != "AdjustedCooldownTicks" &&
                    method.Name != "AdjustedFullCycleTime" && method.Name != "AdjustedMeleeDamageAmount") continue;
                var parameters = method.GetParameters();
                if (parameters.Length < 2 || parameters[0].ParameterType != typeof(Verb) ||
                    parameters[1].ParameterType != typeof(Pawn)) continue;
                try { InstallPatch(harmony, method,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(StatVerbPrefix)),
                    finalizer: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(StatVerbFinalizer))); }
                catch (Exception e) { Log.Warning("[MSC] Actual melee Verb stat scope unavailable: " + e.Message); }
            }

            MethodInfo applyDamage = AccessTools.Method(ceMeleeVerb, "ApplyMeleeDamageToTarget", new[] { typeof(LocalTargetInfo) });
            if (applyDamage != null)
                InstallPatch(harmony, applyDamage,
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
                try { InstallPatch(harmony, hediffApply,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(HediffRipostePrefix)),
                    finalizer: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(HediffRiposteFinalizer))); }
                catch (Exception e) { Log.Warning("[MSC] Hediff riposte hook unavailable: " + e.Message); }
            }
            else Log.Warning("[MSC] Hediff riposte signature not found; special direct-effect riposte needs verification.");

            MethodInfo doParry = AccessTools.Method(ceMeleeVerb, "DoParry", new[] { typeof(Pawn), typeof(Thing), typeof(bool), typeof(bool) });
            if (doParry != null)
            {
                InstallPatch(harmony, doParry,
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
                InstallPatch(harmony, comparativeChance, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(ComparativeChancePostfix)));
            else
                Log.Warning("[MSC: Melee] CE GetComparativeChanceAgainst method was not found; stance riposte chance modifiers were not installed.");

            // Pawn inherits this method in Waylith 1.7. Harmony 3 rejects a
            // MethodInfo reflected through a derived type. Patch its declaring type.
            MethodInfo takeDamage = AccessTools.DeclaredMethod(typeof(Thing), nameof(Thing.TakeDamage), new[] { typeof(DamageInfo) });
            if (takeDamage != null)
            {
                InstallPatch(harmony, takeDamage,
                    prefix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TakeDamagePrefix)),
                    postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(TakeDamagePostfix)));
            }
            else
            {
                Log.Warning("[MSC: Melee] Thing.TakeDamage(DamageInfo) was not found; riposte damage and Master event hooks were not installed.");
            }

            MethodInfo pawnTick = AccessTools.DeclaredMethod(typeof(Pawn), "Tick");
            if (pawnTick != null)
                InstallPatch(harmony, pawnTick, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnTickPostfix)));
            else
                Log.Warning("[MSC: Melee] Pawn.Tick was not found; NPC stance AI will not be scheduled.");

            MethodInfo pawnSpawnSetup = AccessTools.Method(typeof(Pawn), nameof(Pawn.SpawnSetup), new[] { typeof(Map), typeof(bool) });
            if (pawnSpawnSetup != null)
                InstallPatch(harmony, pawnSpawnSetup, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnSpawnSetupPostfix)));
            else
                Log.Warning("[MSC: Melee] Pawn.SpawnSetup(Map,bool) was not found; permanent unlock initialization was not installed.");

            MethodInfo pawnDestroy = AccessTools.DeclaredMethod(typeof(Pawn), nameof(Pawn.Destroy), new[] { typeof(DestroyMode) });
            if (pawnDestroy != null)
                InstallPatch(harmony, pawnDestroy, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnDestroyPostfix)));
            else
            {
                MethodInfo thingDestroy = AccessTools.Method(typeof(Thing), nameof(Thing.Destroy), new[] { typeof(DestroyMode) });
                if (thingDestroy != null)
                    InstallPatch(harmony, thingDestroy, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(ThingDestroyPostfix)));
                else
                    Log.Warning("[MSC: Melee] Destroy(DestroyMode) was not found; destroyed-Pawn mastery cleanup was not installed.");
            }

            MethodInfo pawnGetGizmos = AccessTools.Method(typeof(Pawn), nameof(Pawn.GetGizmos));
            if (pawnGetGizmos != null)
                InstallPatch(harmony, pawnGetGizmos, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), nameof(PawnGetGizmosPostfix)));
            else
                Log.Warning("[MSC: Melee] Pawn.GetGizmos was not found; stance Gizmos were not installed.");
        }

        private static void PatchDefense(Harmony harmony, Type type, string name, string handler)
        {
            var method = AccessTools.Method(type, name, new[] { typeof(Pawn) });
            if (method == null) { Log.Warning("[MSC] CE defense hook unavailable: " + name); return; }
            try { InstallPatch(harmony, method, postfix: new HarmonyMethod(typeof(MeleeHarmonyPatches), handler)); }
            catch (Exception e) { Log.Warning("[MSC] CE defense hook failed: " + name + " " + e.Message); }
        }

        public static void DodgeChancePostfix(Pawn __0, ref float __result)
        { if (!CombatStamina.CanAttack(__0)) __result = 0f; }
        // CE selects a shield inside its native parry branch. Suppress only that
        // selection below N, retaining CE's weapon/unarmed parry and its tracker.
        public static IEnumerable<CodeInstruction> ShieldEligibilityTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            int match = -1;
            if (ceShieldType != null)
            {
                for (int i = 0; i < code.Count; i++)
                {
                    if (code[i].opcode != OpCodes.Isinst || !Equals(code[i].operand, ceShieldType)) continue;
                    if (match >= 0)
                    {
                        Log.Warning("[MSC] CE shield selection is ambiguous; using DoParry fallback.");
                        return code;
                    }
                    match = i;
                }
            }
            if (match < 0)
            {
                Log.Warning("[MSC] CE shield selection not found; using DoParry fallback.");
                return code;
            }
            code.Insert(match + 1, new CodeInstruction(OpCodes.Call,
                AccessTools.Method(typeof(MeleeHarmonyPatches), nameof(FilterShield))));
            return code;
        }

        // CE computes one deflectChance local, then uses it for two distinct rolls:
        // first damage deflection, then riposte. Preserve the first roll and patch
        // only the second. Require a unique verified IL pattern; never guess.
        internal static bool RiposteRollBound { get; private set; }
        public static IEnumerable<CodeInstruction> MeleeRollTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(ShieldEligibilityTranspiler(instructions));
            var chance = AccessTools.Method(typeof(Rand), nameof(Rand.Chance), new[] { typeof(float) });
            var adjust = AccessTools.Method(typeof(MeleeHarmonyPatches), nameof(AdjustRiposteChance));
            int lastRoll = -1, match = -1;
            for (int i = 1; i < code.Count; i++)
            {
                if (!code[i].Calls(chance)) continue;
                if (lastRoll >= 1)
                {
                    int local = LocalIndex(code[i - 1], false);
                    if (local >= 0 && local == LocalIndex(code[lastRoll - 1], false) &&
                        lastRoll + 1 < code.Count && LocalIndex(code[lastRoll + 1], true) >= 0 &&
                        i + 1 < code.Count && code[i + 1].opcode.FlowControl == FlowControl.Cond_Branch &&
                        IsDeflectChanceLocal(code, lastRoll, local) && HasNativeRiposteCall(code, i))
                    {
                        if (match >= 0)
                        {
                            Log.Warning("[MSC] Ambiguous CE riposte roll; stance-specific riposte probability left native.");
                            return code;
                        }
                        match = i;
                    }
                }
                lastRoll = i;
            }
            if (match < 0)
            {
                Log.Warning("[MSC] CE riposte roll pattern not found; stance-specific riposte probability left native. DoParry still gates exhaustion.");
                return code;
            }
            if (code[match].blocks.Count != 0)
            {
                Log.Warning("[MSC] CE riposte roll has exception boundaries; leaving native chance unchanged.");
                return code;
            }
            var call = new CodeInstruction(OpCodes.Call, adjust);
            call.labels.AddRange(code[match].labels);
            code[match].labels.Clear();
            code.Insert(match, call);
            RiposteRollBound = true;
            Log.Message("[MSC] CE deflection and riposte probability rolls separated.");
            return code;
        }

        private static int LocalIndex(CodeInstruction instruction, bool store)
        {
            var op = instruction.opcode;
            if (op == (store ? OpCodes.Stloc_0 : OpCodes.Ldloc_0)) return 0;
            if (op == (store ? OpCodes.Stloc_1 : OpCodes.Ldloc_1)) return 1;
            if (op == (store ? OpCodes.Stloc_2 : OpCodes.Ldloc_2)) return 2;
            if (op == (store ? OpCodes.Stloc_3 : OpCodes.Ldloc_3)) return 3;
            if (op != (store ? OpCodes.Stloc : OpCodes.Ldloc) &&
                op != (store ? OpCodes.Stloc_S : OpCodes.Ldloc_S)) return -1;
            return instruction.operand switch {
                LocalVariableInfo variable => variable.LocalIndex,
                int index => index,
                byte index => index,
                sbyte index => index,
                short index => index,
                ushort index => index,
                _ => -1
            };
        }

        private static bool IsDeflectChanceLocal(List<CodeInstruction> code, int firstRoll, int local)
        {
            // Confirm the last assignment to this local is CE's comparative crit
            // computation, not some other pair of random checks.
            for (int i = firstRoll - 2; i > 0; i--)
            {
                if (LocalIndex(code[i], true) != local) continue;
                if (!(code[i - 1].operand is MethodInfo method) || method.Name != "GetComparativeChanceAgainst")
                    return false;
                for (int j = i - 2; j >= Math.Max(0, i - 12); j--)
                    if (code[j].operand is FieldInfo field && field.Name == "MeleeCritChance") return true;
                return false;
            }
            return false;
        }

        private static bool HasNativeRiposteCall(List<CodeInstruction> code, int roll)
        {
            // The true branch passes isRiposte=true to native DoParry. No new roll.
            for (int i = roll + 2; i < Math.Min(code.Count, roll + 18); i++)
                if (code[i].operand is MethodInfo method && method.Name == "DoParry" &&
                    i >= 2 && code[i - 2].opcode == OpCodes.Ldc_I4_1) return true;
            return false;
        }

        public static float AdjustRiposteChance(float nativeChance)
        {
            Pawn pawn = activeAttackVerb?.CurrentTarget.Pawn;
            if (pawn == null || pawn == activeTryCastCaster || !CombatStamina.Eligible(pawn)) return nativeChance;
            if (!CombatStamina.CanAttack(pawn)) return 0f;
            MeleeStance stance = MeleeGameComponent.Instance?.GetStance(pawn) ?? MeleeStance.None;
            if (stance != MeleeStance.Counter && stance != MeleeStance.Skirmish) return nativeChance;
            float offset = stance == MeleeStance.Counter ? Setting("Stance.Counter.RiposteChanceOffset", 0.10f)
                : Setting("Stance.Skirmish.RiposteChanceOffset", -0.10f);
            return StaminaMath.RiposteChance(nativeChance, offset, MeleeWeaponMastery.GetWeaponFitCoefficient(pawn, stance), true);
        }

        public static Apparel FilterShield(Apparel shield)
            => shield != null && !CombatStamina.CanAttack(shield.Wearer) ? null : shield;
        public static void StatVerbPrefix(Verb __0, Pawn __1, out Verb __state)
        {
            __state = statAttackVerb;
            if (__0?.verbProps?.IsMeleeAttack == true && __0.CasterPawn == __1)
                statAttackVerb = __0;
        }
        public static Exception StatVerbFinalizer(Verb __state, Exception __exception)
        { statAttackVerb = __state; return __exception; }
        public static void DodgeExecutedPostfix(Pawn __0)
        {
            // CE calls SoundDodge only from the successful dodge branch. No roll duplication.
            if (activeAttackVerb == null || activeTryCastCaster == null || !CombatStamina.Eligible(__0) || dodger != null) return;
            dodger = __0;
            dodgeCost = MeleeGameComponent.QuoteDefense(__0, "Dodge");
        }

        public static bool TryCastShotPrefix(Verb __instance, ref bool __result, out TryCastState __state)
        {
            Pawn caster = __instance?.CasterPawn;
            __state = new TryCastState
            {
                previousCaster = activeTryCastCaster, previousWasMaster = activeTryCastWasMaster,
                previousVerb = activeAttackVerb, previousDodger = dodger, previousDodgeCost = dodgeCost,
                previousReward = attackReward, caster = caster
            };
            if (!CombatStamina.CanAttack(caster)) { __result = false; return false; }
            __state.entered = true;
            activeTryCastCaster = caster;
            activeAttackVerb = __instance;
            activeTryCastWasMaster = caster != null && MeleeGameComponent.Instance?.GetStance(caster) == MeleeStance.Master;
            dodger = null; dodgeCost = 0f; attackReward = 0f;
            __state.validAttempt = caster != null && !(caster.stances?.FullBodyBusy ?? false);
            if (__state.validAttempt)
            {
                __state.target = __instance.CurrentTarget.Pawn;
                __state.cost = MeleeGameComponent.QuoteAttack(caster, WeaponStaminaCost.MeleeAttack(__instance));
            }
            return true;
        }

        public static void TryCastShotPostfix(bool __runOriginal, ref TryCastState __state)
        { __state.executed = __runOriginal; }

        public static Exception TryCastShotFinalizer(TryCastState __state, Exception __exception)
        {
            if (!__state.entered) return __exception;
            var defender = dodger; float defenseCost = dodgeCost, reward = attackReward;
            activeTryCastCaster = __state.previousCaster; activeTryCastWasMaster = __state.previousWasMaster;
            activeAttackVerb = __state.previousVerb; dodger = __state.previousDodger;
            dodgeCost = __state.previousDodgeCost; attackReward = __state.previousReward;
            if (__exception == null && __state.validAttempt && __state.executed)
            {
                CombatStamina.MarkCombat(__state.target);
                CombatStamina.Spend(__state.caster, __state.cost);
                CombatStamina.Spend(defender, defenseCost);
                CombatStamina.Restore(__state.caster, reward);
            }
            return __exception;
        }

        public static void ApplyMeleeDamagePrefix(Verb __instance, LocalTargetInfo target, out HitScope __state)
        {
            var attacker = __instance?.CasterPawn;
            __state = EnterHit(target.Thing as Pawn, attacker);
            __state.previousRiposteVerb = activeRiposteVerb;
            if (attacker != null && attacker == activeRiposter)
            {
                activeRiposteVerb = __instance;
                __state.chargedActor = attacker;
                __state.cost = MeleeGameComponent.QuoteDefense(attacker, "Riposte", WeaponStaminaCost.MeleeAttack(__instance));
            }
        }

        public static Exception ApplyMeleeDamageFinalizer(HitScope __state, Exception __exception)
        {
            ExitHit(__state);
            activeRiposteVerb = __state.previousRiposteVerb;
            if (__exception == null) CombatStamina.Spend(__state.chargedActor, __state.cost);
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
            ApplyMeleeDamagePrefix(__instance, __0, out __state.hit);
        }

        public static Exception HediffRiposteFinalizer(HediffRiposteScope __state, Exception __exception)
        {
            if (__state.entered) ApplyMeleeDamageFinalizer(__state.hit, __exception);
            return __exception;
        }

        public static void DoParryPrefix(Verb __instance, Pawn defender, ref Thing parryThing, ref bool isRiposte, out RiposteState __state)
        {
            __state = new RiposteState
            {
                previousRiposter = activeRiposter, previousWasMaster = activeRiposterWasMaster,
                previousReward = riposteReward, defender = defender, previousParryDefender = activeParryDefender
            };
            riposteReward = 0f;
            activeParryDefender = defender;
            if (defender == null) return;
            bool shield = parryThing != null && ceShieldType?.IsInstanceOfType(parryThing) == true;
            if (shield && !CombatStamina.CanAttack(defender))
            {
                // Fallback for a changed CE selection method or another CE-derived caller.
                // This is CE's own non-shield parry object selection, not a new defense roll.
                parryThing = (Thing)defender.equipment?.Primary ?? defender;
                shield = false;
            }
            // Weapon/unarmed parry is always free. Only shield blocking spends stamina.
            __state.defenseCost = shield ? MeleeGameComponent.QuoteDefense(defender, "Block") : 0f;
            // A riposte is a separate stamina-consuming action after the native defense.
            if (isRiposte && CombatStamina.Eligible(defender) &&
                !StaminaMath.CanRiposteAfterDefense(CombatStamina.Read(defender), __state.defenseCost, CombatStamina.AttackMinimum))
                isRiposte = false;
            if (!isRiposte) return;
            activeRiposter = defender;
            activeRiposterWasMaster = MeleeGameComponent.Instance?.GetStance(defender) == MeleeStance.Master;
            if (shield)
            {
                __state.shieldScope = true;
                __state.hitScope = EnterHit(__instance?.CasterPawn, defender);
                __state.shieldCost = MeleeGameComponent.QuoteDefense(defender, "Riposte", WeaponStaminaCost.ShieldAttack(parryThing));
            }
        }

        public static Exception DoParryFinalizer(RiposteState __state, Exception __exception)
        {
            if (__state.shieldScope) ExitHit(__state.hitScope);
            float reward = riposteReward;
            activeRiposter = __state.previousRiposter; activeRiposterWasMaster = __state.previousWasMaster;
            riposteReward = __state.previousReward;
            activeParryDefender = __state.previousParryDefender;
            if (__exception == null)
            {
                CombatStamina.MarkCombat(__state.defender); // Free parry is still combat activity.
                CombatStamina.Spend(__state.defender, __state.defenseCost);
                CombatStamina.Spend(__state.defender, __state.shieldCost);
                CombatStamina.Restore(__state.defender, reward);
            }
            return __exception;
        }

        public static void ComparativeChancePostfix(Pawn attacker, Pawn defender, StatDef stat, ref float __result)
        {
            // CE's comparative parry result is the shared native defensive roll.
            // Do not change skill, raw stats, native parry capacity, or consume stamina here.
            if (stat?.defName == "MeleeParryChance")
            {
                if (__result > 0f) __result *= CombatStamina.ParryEfficiency(attacker);
                return;
            }
            // Critical/deflection values remain native. Only the actual riposte
            // roll is modified by MeleeRollTranspiler.
        }

        public static void TakeDamagePrefix(Thing __instance, ref DamageInfo dinfo, out PawnTakeDamageState __state)
        {
            if (!(__instance is Pawn victim)) { __state = default; return; }
            float receivedCost = global::MSC.Range.RangeCombatHooks.QuoteExplosionHit(victim, dinfo);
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
                receivedCost += MeleeGameComponent.QuoteReceived(victim, WeaponStaminaCost.Hit(dinfo, false));
            }
            receivedCost += global::MSC.Range.RangeCombatHooks.QuoteProjectileHit(victim, dinfo);
            __state = new PawnTakeDamageState
            {
                receivedCost = receivedCost,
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
            CombatStamina.Spend(victim, __state.receivedCost);
            if (__state.rangedMaster != null)
            {
                if (!__state.wasDowned && victim.Downed) global::MSC.Range.RangeCombatHooks.RewardMaster(__state.rangedMaster, false);
                if (!__state.wasDead && victim.Dead) global::MSC.Range.RangeCombatHooks.RewardMaster(__state.rangedMaster, true);
            }
            if (__state.meleeAttacker == null || !__state.attackerWasMaster) return;

            float reward = 0f;
            if (!__state.wasDowned && victim.Downed)
                reward += CombatStamina.Maximum * Setting("Fatigue.Master.DownedRecoveryPercent", 10f) / 100f;
            if (!__state.wasDead && victim.Dead)
                reward += CombatStamina.Maximum * Setting("Fatigue.Master.KillRecoveryPercent", 10f) / 100f;
            if (__state.meleeAttacker == activeRiposter) riposteReward += reward;
            else if (__state.meleeAttacker == activeTryCastCaster) attackReward += reward;
        }

        public static void PawnTickPostfix(Pawn __instance)
        {
            if (SafeUninstall.Prepared || __instance?.RaceProps?.Humanlike != true) return;
            global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?.ValidateActive(__instance);
            MeleeNpcStanceAI.OnPawnTick(__instance);
        }

        public static void PawnSpawnSetupPostfix(Pawn __instance)
        {
            PermanentStanceUnlocks.CaptureCurrent(__instance);
            StanceHealthMarker.Sync(__instance);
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
