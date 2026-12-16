using System.Collections.Generic;
using UnityEngine;
using Verse;
namespace MSC.Range
{
    public sealed class CombatStandsRangedSettings : IExposable
    {
        public float attackCost = 0.5f;
        public float receivedHitCost = 1f;
        private Dictionary<string, float> effects = new();
        private Vector2 scroll;
        public float masterDownRecovery = 10f, masterKillRecovery = 10f;
        public float GetEffect(RangedStanceDef def, string key)
        {
            if (effects.TryGetValue(def.defName + "." + key, out float value)) return value;
            return key switch {
                "accuracy" => def.accuracyOffset, "warmup" => def.warmupFactor,
                "sway" => def.swayFactor, "move" => def.moveFactor,
                "unlock" => def.requiredShootingLevel, _ => 1f
            };
        }
        private List<RangedStanceCostSetting> stanceMultipliers = new List<RangedStanceCostSetting>();
        public float GetMultiplier(RangedStanceDef stance)
        {
            if (stance == null) return 1f;
            foreach (var entry in stanceMultipliers)
                if (entry != null && entry.stanceDefName == stance.defName) return Mathf.Clamp(entry.multiplier, 1.05f, 10f);
            return Mathf.Clamp(stance.defaultStaminaCostMultiplier, 1.05f, 10f);
        }
        public void SetMultiplier(RangedStanceDef stance, float value)
        {
            if (stance == null) return;
            value = Mathf.Clamp(value, 1.05f, 10f);
            foreach (var entry in stanceMultipliers)
                if (entry != null && entry.stanceDefName == stance.defName) { entry.multiplier = value; return; }
            stanceMultipliers.Add(new RangedStanceCostSetting(stance.defName, value));
        }
        public void ExposeData()
        {
            Scribe_Collections.Look(ref effects, "stanceEffects", LookMode.Value, LookMode.Value);
            effects ??= new Dictionary<string, float>();
            Scribe_Values.Look(ref masterDownRecovery, "masterDownRecovery", 10f);
            Scribe_Values.Look(ref masterKillRecovery, "masterKillRecovery", 10f);
            Scribe_Values.Look(ref attackCost, "attackCost", 0.5f);
            Scribe_Values.Look(ref receivedHitCost, "receivedHitCost", 1f);
            Scribe_Collections.Look(ref stanceMultipliers, "stanceMultipliers", LookMode.Deep);
            stanceMultipliers ??= new List<RangedStanceCostSetting>();
            attackCost = Mathf.Clamp(attackCost, 0.1f, 100f);
            receivedHitCost = Mathf.Clamp(receivedHitCost, 0.1f, 100f);
        }
        public void DoSettingsWindowContents(Rect rect)
        {
            var listing = new Listing_Standard();
            var view = new Rect(0f, 0f, rect.width - 20f, 2200f);
            Widgets.BeginScrollView(rect, ref scroll, view);
            listing.Begin(view);
            listing.Label("Ranged attack stamina cost / 远程攻击耐力消耗: " + attackCost.ToString("0.##"));
            attackCost = listing.Slider(attackCost, 0.1f, 100f);
            listing.Label("Received ranged hit stamina cost / 远程受击耐力消耗: " + receivedHitCost.ToString("0.##"));
            receivedHitCost = listing.Slider(receivedHitCost, 0.1f, 100f);
            listing.Label("Shared maximum, activation minimum and recovery: MSC / Stamina.");
            listing.Label("Master down recovery (%) / 大师击倒恢复: " + masterDownRecovery.ToString("0.0"));
            masterDownRecovery = listing.Slider(masterDownRecovery, 0f, 100f);
            listing.Label("Master kill recovery (%) / 大师击杀恢复: " + masterKillRecovery.ToString("0.0"));
            masterKillRecovery = listing.Slider(masterKillRecovery, 0f, 100f);
            foreach (var def in DefDatabase<RangedStanceDef>.AllDefsListForReading)
            {
                float value = GetMultiplier(def);
                listing.Label(def.LabelCap + ": " + value.ToString("0.##") + "x");
                SetMultiplier(def, listing.Slider(value, 1.05f, 10f));
                void Draw(string key, string label, float min, float max)
                {
                    float old = GetEffect(def, key);
                    listing.Label(label + ": " + old.ToString("0.00"));
                    float next = listing.Slider(old, min, max);
                    if (key == "unlock") next = Mathf.Round(next);
                    if (!Mathf.Approximately(old, next)) effects[def.defName + "." + key] = next;
                }
                Draw("unlock", "Shooting level / 射击等级", 0f, 20f);
                Draw("accuracy", "Aim accuracy offset / 瞄准精度", -1f, 1f);
                Draw("warmup", "Warmup factor / 准备时间", 0.1f, 3f);
                Draw("sway", "Sway factor / 晃动", 0.1f, 3f);
                Draw("move", "Movement factor / 移速", 0.1f, 3f);
            }
            listing.End();
            Widgets.EndScrollView();
        }
    }
}
