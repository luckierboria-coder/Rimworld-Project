using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class CombatStandsRangedSettings : ModSettings
    {
        // Defaults mirror the MCS Melee fatigue catalog; all values remain configurable.
        public float rangedAttackFatigueBase = 1f;
        public float receivedRangedHitFatigueBase = 1f;
        public float fatigueRecoveryPerSecond = 0.5f;
        public float activationBlockThreshold = 75f;
        public float maximumFatigue = 100f;
        private List<RangedStanceFatigueSetting> stanceMultipliers = new List<RangedStanceFatigueSetting>();

        public float MaximumFatigue => Mathf.Clamp(maximumFatigue, 1f, 1000f);
        public float ActivationBlockThreshold => Mathf.Clamp(activationBlockThreshold, 0f, MaximumFatigue);
        public float RangedAttackFatigueBase => Mathf.Max(0f, rangedAttackFatigueBase);
        public float ReceivedRangedHitFatigueBase => Mathf.Max(0f, receivedRangedHitFatigueBase);
        public float FatigueRecoveryPerSecond => Mathf.Max(0f, fatigueRecoveryPerSecond);

        public float GetMultiplier(RangedStanceDef stance)
        {
            if (stance == null) return 1f;
            EnsureMultiplierList();
            for (int i = 0; i < stanceMultipliers.Count; i++)
            {
                RangedStanceFatigueSetting setting = stanceMultipliers[i];
                if (setting != null && setting.stanceDefName == stance.defName)
                    return Mathf.Clamp(setting.multiplier, 0f, 10f);
            }
            float defaultMultiplier = Mathf.Clamp(stance.defaultFatigueMultiplier, 0f, 10f);
            stanceMultipliers.Add(new RangedStanceFatigueSetting(stance.defName, defaultMultiplier));
            return defaultMultiplier;
        }

        public void SetMultiplier(RangedStanceDef stance, float value)
        {
            if (stance == null) return;
            EnsureMultiplierList();
            value = Mathf.Clamp(value, 0f, 10f);
            for (int i = 0; i < stanceMultipliers.Count; i++)
            {
                RangedStanceFatigueSetting setting = stanceMultipliers[i];
                if (setting != null && setting.stanceDefName == stance.defName)
                {
                    setting.multiplier = value;
                    return;
                }
            }
            stanceMultipliers.Add(new RangedStanceFatigueSetting(stance.defName, value));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref rangedAttackFatigueBase, "rangedAttackFatigueBase", 1f);
            Scribe_Values.Look(ref receivedRangedHitFatigueBase, "receivedRangedHitFatigueBase", 1f);
            Scribe_Values.Look(ref fatigueRecoveryPerSecond, "fatigueRecoveryPerSecond", 0.5f);
            Scribe_Values.Look(ref activationBlockThreshold, "activationBlockThreshold", 75f);
            Scribe_Values.Look(ref maximumFatigue, "maximumFatigue", 100f);
            Scribe_Collections.Look(ref stanceMultipliers, "stanceMultipliers", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureMultiplierList();
                rangedAttackFatigueBase = Mathf.Max(0f, rangedAttackFatigueBase);
                receivedRangedHitFatigueBase = Mathf.Max(0f, receivedRangedHitFatigueBase);
                fatigueRecoveryPerSecond = Mathf.Max(0f, fatigueRecoveryPerSecond);
                maximumFatigue = Mathf.Clamp(maximumFatigue, 1f, 1000f);
                activationBlockThreshold = Mathf.Clamp(activationBlockThreshold, 0f, maximumFatigue);
            }
        }

        public void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.Label("远程攻击疲劳 / Fatigue per initiated ranged attack: " + RangedAttackFatigueBase.ToString("0.##"));
            rangedAttackFatigueBase = listing.Slider(RangedAttackFatigueBase, 0f, 100f);
            listing.Gap();
            listing.Label("远程受击疲劳 / Fatigue per received ranged hit: " + ReceivedRangedHitFatigueBase.ToString("0.##"));
            receivedRangedHitFatigueBase = listing.Slider(ReceivedRangedHitFatigueBase, 0f, 100f);
            listing.Gap();
            listing.Label("每秒疲劳恢复 / Fatigue recovery per second: " + FatigueRecoveryPerSecond.ToString("0.##"));
            fatigueRecoveryPerSecond = listing.Slider(FatigueRecoveryPerSecond, 0f, 100f);
            listing.Gap();
            listing.Label("新姿态启动阈值 / Threshold blocking new stance activation: " + ActivationBlockThreshold.ToString("0.##"));
            activationBlockThreshold = listing.Slider(ActivationBlockThreshold, 0f, MaximumFatigue);
            listing.Gap();
            listing.Label("最大疲劳（达到后立即解除姿态） / Maximum fatigue (stance is cancelled immediately): " + MaximumFatigue.ToString("0.##"));
            maximumFatigue = listing.Slider(MaximumFatigue, 1f, 1000f);
            activationBlockThreshold = Mathf.Clamp(activationBlockThreshold, 0f, MaximumFatigue);
            listing.GapLine();
            listing.Label("各姿态疲劳事件倍率 / Per-stance fatigue-event multipliers");
            List<RangedStanceDef> defs = DefDatabase<RangedStanceDef>.AllDefsListForReading;
            if (defs == null || defs.Count == 0)
                listing.Label("尚未定义远程姿态 / No ranged stances are currently defined.");
            else
            {
                for (int i = 0; i < defs.Count; i++)
                {
                    RangedStanceDef stance = defs[i];
                    float multiplier = GetMultiplier(stance);
                    listing.Label(stance.LabelCap + ": " + multiplier.ToString("0.##") + "x");
                    SetMultiplier(stance, listing.Slider(multiplier, 0f, 10f));
                }
            }
            listing.End();
        }

        private void EnsureMultiplierList()
        {
            if (stanceMultipliers == null)
                stanceMultipliers = new List<RangedStanceFatigueSetting>();
        }
    }
}
