using System.Collections.Generic;
using UnityEngine;
using Verse;
namespace MSC.Range
{
    public sealed class CombatStandsRangedSettings : IExposable
    {
        public float attackCost = 0.5f;
        public float receivedHitCost = 1f;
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
            listing.Begin(rect);
            listing.Label("Ranged attack stamina cost / 远程攻击耐力消耗: " + attackCost.ToString("0.##"));
            attackCost = listing.Slider(attackCost, 0.1f, 100f);
            listing.Label("Received ranged hit stamina cost / 远程受击耐力消耗: " + receivedHitCost.ToString("0.##"));
            receivedHitCost = listing.Slider(receivedHitCost, 0.1f, 100f);
            listing.Label("Shared maximum, activation minimum and recovery: MSC / Stamina.");
            foreach (var def in DefDatabase<RangedStanceDef>.AllDefsListForReading)
            {
                float value = GetMultiplier(def);
                listing.Label(def.LabelCap + ": " + value.ToString("0.##") + "x");
                SetMultiplier(def, listing.Slider(value, 1.05f, 10f));
            }
            listing.End();
        }
    }
}
