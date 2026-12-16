using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MSC.Core
{
    public sealed class CoreSettings : IExposable
    {
        public float maximum = 100f, activationMinimum = 25f, recoveryPerSecond = 0.5f;
        public float attackMinimum = 10f, slowThreshold = 30f, lowMovementFactor = 0.5f;
        public float minimumParryEfficiency = 0.5f;
        public float combatRecoveryFactor = 0.5f, stanceCombatRecoveryFactor = 0.25f;
        public int recoveryCombatMemoryTicks = 300;
        public WeaponStaminaSettings weaponCosts = new WeaponStaminaSettings();
        public void ExposeData()
        {
            Scribe_Deep.Look(ref weaponCosts, "weaponCosts");
            weaponCosts ??= new WeaponStaminaSettings();
            Scribe_Values.Look(ref maximum, "maximum", 100f);
            Scribe_Values.Look(ref attackMinimum, "attackMinimum", 10f);
            Scribe_Values.Look(ref slowThreshold, "slowThreshold", 30f);
            Scribe_Values.Look(ref lowMovementFactor, "lowMovementFactor", 0.5f);
            Scribe_Values.Look(ref activationMinimum, "activationMinimum", 25f);
            Scribe_Values.Look(ref recoveryPerSecond, "recoveryPerSecond", 0.5f);
            Scribe_Values.Look(ref minimumParryEfficiency, "minimumParryEfficiency", 0.5f);
            Scribe_Values.Look(ref combatRecoveryFactor, "combatRecoveryFactor", 0.5f);
            Scribe_Values.Look(ref stanceCombatRecoveryFactor, "stanceCombatRecoveryFactor", 0.25f);
            Scribe_Values.Look(ref recoveryCombatMemoryTicks, "recoveryCombatMemoryTicks", 300);
        }
    }

    public static class CoreMod
    {
        internal static CoreSettings Settings => global::MSC.MSCMod.Settings?.core;
    }

    public static class CombatStamina
    {
        public static float Maximum => Mathf.Clamp(StaminaMath.FiniteOr(CoreMod.Settings?.maximum ?? 100f, 100f), 1f, 1000f);
        public static float ActivationMinimum => Mathf.Clamp(StaminaMath.FiniteOr(CoreMod.Settings?.activationMinimum ?? 25f, 25f), 0f, Maximum);
        public static float Recovery => Mathf.Clamp(StaminaMath.FiniteOr(CoreMod.Settings?.recoveryPerSecond ?? 0.5f, 0.5f), 0f, 100f);
        public static float MinimumParryEfficiency => Mathf.Clamp(StaminaMath.FiniteOr(CoreMod.Settings?.minimumParryEfficiency ?? 0.5f, 0.5f), 0.01f, 1f);
        public static float CombatRecoveryFactor => Mathf.Clamp01(StaminaMath.FiniteOr(CoreMod.Settings?.combatRecoveryFactor ?? 0.5f, 0.5f));
        public static float StanceCombatRecoveryFactor => Mathf.Clamp(StaminaMath.FiniteOr(CoreMod.Settings?.stanceCombatRecoveryFactor ?? 0.25f, 0.25f), 0f, CombatRecoveryFactor);
        public static int RecoveryCombatMemoryTicks => Mathf.Clamp(CoreMod.Settings?.recoveryCombatMemoryTicks ?? 300, 1, 36000);
        public static float ParryEfficiency(Pawn pawn)
            => !Eligible(pawn) || Pool == null ? 1f : StaminaMath.ParryEfficiency(Pool.Read(pawn), SlowThreshold, MinimumParryEfficiency);
        internal static bool HasRecoveryRecord(Pawn pawn) => Eligible(pawn) && Pool?.Contains(pawn) == true;
        internal static void MarkCombat(Pawn pawn, int minimumWindow = 0)
        {
            if (Eligible(pawn)) Pool?.MarkCombat(pawn, Mathf.Max(RecoveryCombatMemoryTicks, minimumWindow));
        }
        internal static bool HasRawStance(Pawn pawn)
            => (global::MSC.Melee.MeleeGameComponent.Instance?.GetStance(pawn) ?? global::MSC.Melee.MeleeStance.None)
                != global::MSC.Melee.MeleeStance.None ||
                global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?.HasRawStance(pawn) == true;
        internal static void StanceChanged(Pawn pawn)
        {
            if (Eligible(pawn)) Pool?.SetStance(pawn);
            StanceHealthMarker.Queue(pawn);
        }
        public static float AttackMinimum => StaminaMath.AttackThreshold(StaminaMath.FiniteOr(CoreMod.Settings?.attackMinimum ?? 10f, 10f), Maximum);
        public static float SlowThreshold => StaminaMath.SlowThreshold(StaminaMath.FiniteOr(CoreMod.Settings?.slowThreshold ?? 30f, 30f), AttackMinimum, Maximum);
        public static float LowMovementFactor => Mathf.Clamp(StaminaMath.FiniteOr(CoreMod.Settings?.lowMovementFactor ?? 0.5f, 0.5f), 0.05f, 1f);
        public static bool CanAttack(Pawn pawn)
        {
            if (!Eligible(pawn)) return true;
            var pool = Pool;
            return pool == null || StaminaMath.CanAttack(pool.Read(pawn), AttackMinimum);
        }
        public static float MovementFactor(Pawn pawn)
        {
            if (!Eligible(pawn)) return 1f;
            var pool = Pool;
            return pool == null ? 1f : StaminaMath.MovementFactor(pool.Read(pawn), SlowThreshold, LowMovementFactor);
        }
        public static event Action<Pawn> Depleted;
        private static Game cachedGame;
        private static StaminaGameComponent cachedPool;
        private static StaminaGameComponent Pool
        {
            get
            {
                if (SafeUninstall.Prepared) return null;
                Game game = Current.Game;
                if (game != cachedGame || cachedPool == null)
                { cachedGame = game; cachedPool = game?.GetComponent<StaminaGameComponent>(); }
                return cachedPool;
            }
        }
        public static float Read(Pawn pawn) => Pool?.Read(pawn) ?? 0f;
        public static bool CanActivate(Pawn pawn)
        {
            if (!Eligible(pawn) || Pool == null) return false;
            float stamina = Read(pawn);
            return StaminaMath.CanActivate(stamina, ActivationMinimum);
        }
        // A single cost policy for all four combat event types; no stance gate.
        public static float ActiveStanceCostMultiplier(Pawn pawn)
        {
            if (!Eligible(pawn)) return 1f;
            var melee = global::MSC.Melee.MeleeGameComponent.Instance?.GetStance(pawn)
                ?? global::MSC.Melee.MeleeStance.None;
            float meleeMultiplier = melee == global::MSC.Melee.MeleeStance.None ? 1f :
                Mathf.Clamp(global::MSC.Melee.MeleeMod.Settings?.GetValue("Fatigue.Multiplier." + melee)
                    ?? (melee == global::MSC.Melee.MeleeStance.Skirmish ||
                        melee == global::MSC.Melee.MeleeStance.Counter ? 1.5f : 1.25f), 1.05f, 10f);
            float rangedMultiplier = global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?
                .GetActiveStanceCostMultiplier(pawn) ?? 1f;
            // One stance globally; max also tolerates legacy saves before reconciliation.
            return StaminaMath.StanceMultiplier(meleeMultiplier, rangedMultiplier);
        }

        // Quote at action start, settle only after the CE action completes.
        public static float Quote(Pawn pawn, float baseCost)
            => Eligible(pawn) && float.IsFinite(baseCost) && baseCost > 0f
                ? baseCost * ActiveStanceCostMultiplier(pawn) : 0f;

        public static void SpendCombatEvent(Pawn pawn, float baseCost)
        {
            if (!Eligible(pawn) || !float.IsFinite(baseCost) || baseCost <= 0f) return;
            Spend(pawn, Quote(pawn, baseCost));
        }

        public static void Spend(Pawn pawn, float amount)
        {
            var pool = Pool;
            if (pool == null || amount <= 0f || !float.IsFinite(amount) || !Eligible(pawn)) return;
            if (pool.Adjust(pawn, -amount, true) <= 0f) Depleted?.Invoke(pawn);
        }
        public static void Restore(Pawn pawn, float amount)
        {
            if (amount > 0f && float.IsFinite(amount) && Eligible(pawn)) Pool?.Adjust(pawn, amount);
        }
        public static void Forget(Pawn pawn) => Pool?.Forget(pawn);
        internal static bool Eligible(Pawn pawn) => !SafeUninstall.Prepared && pawn != null && !pawn.Dead && !pawn.Destroyed && pawn.RaceProps?.Humanlike == true;
    }

    public sealed class StaminaRecord : IExposable
    {
        public float remaining;
        public int lastTick;
        public int combatUntil;
        public bool activeStance;
        public bool stanceKnown;
        public void ExposeData()
        {
            Scribe_Values.Look(ref remaining, "remaining");
            Scribe_Values.Look(ref lastTick, "lastTick");
            Scribe_Values.Look(ref combatUntil, "combatUntil", 0);
            Scribe_Values.Look(ref activeStance, "recoveryActiveStance", false);
            Scribe_Values.Look(ref stanceKnown, "recoveryStanceKnown", false);
        }
    }

    public sealed class StaminaGameComponent : GameComponent
    {
        private Dictionary<int, StaminaRecord> records = new Dictionary<int, StaminaRecord>();
        public StaminaGameComponent(Game game) {}
        private static int Now => Find.TickManager?.TicksGame ?? 0;
        internal bool Contains(Pawn pawn) => pawn != null && records.ContainsKey(pawn.thingIDNumber);
        private static StaminaRecord NewRecord(Pawn pawn, float remaining, int now)
            => new StaminaRecord { remaining = remaining, lastTick = now,
                activeStance = CombatStamina.HasRawStance(pawn), stanceKnown = true };
        private static void Settle(Pawn pawn, StaminaRecord record, int tick)
        {
            if (!record.stanceKnown)
            {
                record.activeStance = CombatStamina.HasRawStance(pawn);
                record.stanceKnown = true;
            }
            if (tick <= record.lastTick) return;
            record.remaining = StaminaMath.RecoverSegmented(record.remaining, record.lastTick, tick, record.combatUntil,
                CombatStamina.Recovery, CombatStamina.CombatRecoveryFactor, CombatStamina.StanceCombatRecoveryFactor,
                record.activeStance, CombatStamina.Maximum);
            record.lastTick = tick;
        }
        public float Read(Pawn pawn)
        {
            if (!CombatStamina.Eligible(pawn)) return 0f;
            int id = pawn.thingIDNumber;
            if (!records.TryGetValue(id, out var record)) return CombatStamina.Maximum;
            int tick = Now;
            if (!float.IsFinite(record.remaining))
            {
                // Recover corrupt/nonfinite old values rather than making all attacks permanently unavailable.
                record.remaining = CombatStamina.Maximum;
                record.lastTick = tick;
            }
            Settle(pawn, record, tick);
            record.remaining = Mathf.Clamp(record.remaining, 0f, CombatStamina.Maximum);
            if (record.remaining >= CombatStamina.Maximum && record.combatUntil <= tick) records.Remove(id);
            return record.remaining;
        }
        internal void SetStance(Pawn pawn)
        {
            if (!records.TryGetValue(pawn.thingIDNumber, out var record)) return;
            // Old stance is stored on the record, so settle at the transition
            // even though the actual stance state has already changed.
            Settle(pawn, record, Now);
            record.activeStance = CombatStamina.HasRawStance(pawn);
            record.stanceKnown = true;
        }
        internal void MarkCombat(Pawn pawn, int window)
        {
            int now = Now, id = pawn.thingIDNumber;
            int until = now + window;
            if (records.TryGetValue(id, out var record))
            {
                if (record.combatUntil >= until) return;
                Settle(pawn, record, now);
            }
            else records[id] = record = NewRecord(pawn, CombatStamina.Maximum, now);
            record.combatUntil = until;
        }
        public float Adjust(Pawn pawn, float delta, bool combatEvent = false)
        {
            if (!CombatStamina.Eligible(pawn)) return 0f;
            int now = Now, id = pawn.thingIDNumber;
            if (!records.TryGetValue(id, out var record))
                records[id] = record = NewRecord(pawn, CombatStamina.Maximum, now);
            else Settle(pawn, record, now);
            float result = StaminaMath.Adjust(record.remaining, delta, CombatStamina.Maximum);
            record.remaining = result;
            record.lastTick = now;
            if (combatEvent) record.combatUntil = Math.Max(record.combatUntil, now + CombatStamina.RecoveryCombatMemoryTicks);
            if (result >= CombatStamina.Maximum && record.combatUntil <= now) records.Remove(id);
            return result;
        }
        public void Forget(Pawn pawn) { if (pawn != null) records.Remove(pawn.thingIDNumber); }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref records, "mscCombatStamina", LookMode.Value, LookMode.Deep);
            records ??= new Dictionary<int, StaminaRecord>();
        }
    }
}
