using System.Collections.Generic;
using UnityEngine;
using Verse;
namespace MSC.Range
{
    public sealed class CombatStandsRangedSettings : IExposable
    {
        internal static int Revision { get; private set; }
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
                if (entry != null && entry.stanceDefName == stance.defName) { if (entry.multiplier != value) { entry.multiplier = value; Revision++; } return; }
            stanceMultipliers.Add(new RangedStanceCostSetting(stance.defName, value)); Revision++;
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
            var view = new Rect(0f, 0f, rect.width - 20f, 300f + DefDatabase<RangedStanceDef>.AllDefsListForReading.Count * 370f);
            Widgets.BeginScrollView(rect, ref scroll, view);
            listing.Begin(view);
            listing.Label("MSC_Set_RangeAttack".Translate() + attackCost.ToString("0.##"));
            attackCost = listing.Slider(attackCost, 0.1f, 100f);
            listing.Label("MSC_Set_RangeHit".Translate() + receivedHitCost.ToString("0.##"));
            receivedHitCost = listing.Slider(receivedHitCost, 0.1f, 100f);
            listing.Label("MSC_Set_SharedNote".Translate());
            listing.Label("MSC_Set_MasterDown".Translate() + masterDownRecovery.ToString("0.0"));
            masterDownRecovery = listing.Slider(masterDownRecovery, 0f, 100f);
            listing.Label("MSC_Set_MasterKill".Translate() + masterKillRecovery.ToString("0.0"));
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
                    if (!Mathf.Approximately(old, next)) { effects[def.defName + "." + key] = next; Revision++; }
                }
                Draw("unlock", "MSC_Set_ShootingLevel".Translate(), 0f, 20f);
                Draw("accuracy", "MSC_Set_Aim".Translate(), -1f, 1f);
                Draw("warmup", "MSC_Set_Warmup".Translate(), 0.1f, 3f);
                Draw("sway", "MSC_Set_Sway".Translate(), 0.1f, 3f);
                Draw("move", "MSC_Set_Move".Translate(), 0.1f, 3f);
            }
            listing.End();
            Widgets.EndScrollView();
        }
    }
}
