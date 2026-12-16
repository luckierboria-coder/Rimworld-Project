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
        }
    }

    public static class CoreMod
    {
        internal static CoreSettings Settings => global::MSC.MSCMod.Settings?.core;
    }

    public static class CombatStamina
    {
        public static float Maximum => Mathf.Clamp(CoreMod.Settings?.maximum ?? 100f, 1f, 1000f);
        public static float ActivationMinimum => Mathf.Clamp(CoreMod.Settings?.activationMinimum ?? 25f, 0f, Maximum);
        public static float Recovery => Mathf.Clamp(CoreMod.Settings?.recoveryPerSecond ?? 0.5f, 0f, 100f);
        public static float AttackMinimum => StaminaMath.AttackThreshold(CoreMod.Settings?.attackMinimum ?? 10f, Maximum);
        public static float SlowThreshold => StaminaMath.SlowThreshold(CoreMod.Settings?.slowThreshold ?? 30f, AttackMinimum, Maximum);
        public static float LowMovementFactor => Mathf.Clamp(CoreMod.Settings?.lowMovementFactor ?? 0.5f, 0.05f, 1f);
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
                Game game = Current.Game;
                if (game != cachedGame || cachedPool == null)
                { cachedGame = game; cachedPool = game?.GetComponent<StaminaGameComponent>(); }
                return cachedPool;
            }
        }
        public static float Read(Pawn pawn) => Pool?.Read(pawn) ?? 0f;
        public static bool CanActivate(Pawn pawn)
        {
            if (Pool == null) return false;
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
            if (pool.Adjust(pawn, -amount) <= 0f) Depleted?.Invoke(pawn);
        }
        public static void Restore(Pawn pawn, float amount)
        {
            if (amount > 0f && float.IsFinite(amount) && Eligible(pawn)) Pool?.Adjust(pawn, amount);
        }
        public static void Forget(Pawn pawn) => Pool?.Forget(pawn);
        internal static bool Eligible(Pawn pawn) => pawn != null && !pawn.Dead && !pawn.Destroyed && pawn.RaceProps?.Humanlike == true;
    }

    public sealed class StaminaRecord : IExposable
    {
        public float remaining;
        public int lastTick;
        public void ExposeData()
        {
            Scribe_Values.Look(ref remaining, "remaining");
            Scribe_Values.Look(ref lastTick, "lastTick");
        }
    }

    public sealed class StaminaGameComponent : GameComponent
    {
        private Dictionary<int, StaminaRecord> records = new Dictionary<int, StaminaRecord>();
        public StaminaGameComponent(Game game) {}
        private static int Now => Find.TickManager?.TicksGame ?? 0;
        public float Read(Pawn pawn)
        {
            if (!CombatStamina.Eligible(pawn)) return 0f;
            int id = pawn.thingIDNumber;
            if (!records.TryGetValue(id, out var record)) return CombatStamina.Maximum;
            int tick = Now;
            int elapsed = Math.Max(0, tick - record.lastTick);
            record.remaining = StaminaMath.Recover(record.remaining, elapsed, CombatStamina.Recovery, CombatStamina.Maximum);
            record.lastTick = tick;
            if (record.remaining >= CombatStamina.Maximum) records.Remove(id);
            return record.remaining;
        }
        public float Adjust(Pawn pawn, float delta)
        {
            if (!CombatStamina.Eligible(pawn)) return 0f;
            float result = StaminaMath.Adjust(Read(pawn), delta, CombatStamina.Maximum);
            if (result >= CombatStamina.Maximum) records.Remove(pawn.thingIDNumber);
            else if (records.TryGetValue(pawn.thingIDNumber, out var record))
            { record.remaining = result; record.lastTick = Now; }
            else records[pawn.thingIDNumber] = new StaminaRecord { remaining = result, lastTick = Now };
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
