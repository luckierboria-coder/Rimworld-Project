using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MSC.Core
{
    public sealed class CoreSettings : ModSettings
    {
        public float maximum = 100f, activationMinimum = 25f, recoveryPerSecond = 0.5f;
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref maximum, "maximum", 100f);
            Scribe_Values.Look(ref activationMinimum, "activationMinimum", 25f);
            Scribe_Values.Look(ref recoveryPerSecond, "recoveryPerSecond", 0.5f);
        }
    }

    public sealed class CoreMod : Mod
    {
        internal static CoreSettings Settings;
        public CoreMod(ModContentPack content) : base(content) { Settings = GetSettings<CoreSettings>(); }
        public override string SettingsCategory() => "MSC: Core";
        public override void DoSettingsWindowContents(Rect inRect)
        {
            var l = new Listing_Standard();
            l.Begin(inRect);
            l.Label("Combat stamina maximum / 战斗耐力上限: " + CombatStamina.Maximum.ToString("0.0"));
            Settings.maximum = l.Slider(CombatStamina.Maximum, 1f, 1000f);
            l.Label("Minimum stamina to activate / 启动最低耐力: " + CombatStamina.ActivationMinimum.ToString("0.0"));
            Settings.activationMinimum = l.Slider(CombatStamina.ActivationMinimum, 0f, CombatStamina.Maximum);
            l.Label("Recovery per 60 simulation ticks / 每60游戏Tick恢复: " + CombatStamina.Recovery.ToString("0.00"));
            Settings.recoveryPerSecond = l.Slider(CombatStamina.Recovery, 0f, 100f);
            l.End();
        }
    }

    public static class CombatStamina
    {
        public static float Maximum => Mathf.Clamp(CoreMod.Settings?.maximum ?? 100f, 1f, 1000f);
        public static float ActivationMinimum => Mathf.Clamp(CoreMod.Settings?.activationMinimum ?? 25f, 0f, Maximum);
        public static float Recovery => Mathf.Clamp(CoreMod.Settings?.recoveryPerSecond ?? 0.5f, 0f, 100f);
        public static event Action<Pawn> Depleted;
        private static StaminaGameComponent Pool => Current.Game?.GetComponent<StaminaGameComponent>();
        public static float Read(Pawn pawn) => Pool?.Read(pawn) ?? 0f;
        public static bool CanActivate(Pawn pawn) => Pool != null && Read(pawn) > 0f && Read(pawn) >= ActivationMinimum;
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
            record.remaining = Mathf.Clamp(record.remaining + elapsed * (CombatStamina.Recovery / 60f), 0f, CombatStamina.Maximum);
            record.lastTick = tick;
            if (record.remaining >= CombatStamina.Maximum) records.Remove(id);
            return record.remaining;
        }
        public float Adjust(Pawn pawn, float delta)
        {
            if (!CombatStamina.Eligible(pawn)) return 0f;
            float result = Mathf.Clamp(Read(pawn) + delta, 0f, CombatStamina.Maximum);
            if (result >= CombatStamina.Maximum) records.Remove(pawn.thingIDNumber);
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
