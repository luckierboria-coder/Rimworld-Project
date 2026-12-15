using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class CombatStandsRangedSettings : ModSettings
    {
        // Provisional defaults. All numeric values are exposed in Mod Settings.
        public float fatigueGainPerHour = 5f;
        public float fatigueRecoveryPerHour = 10f;
        public float activationBlockThreshold = 75f;
        public float maximumFatigue = 100f;

        private List<RangedStanceFatigueSetting> stanceMultipliers = new List<RangedStanceFatigueSetting>();

        public float MaximumFatigue => Mathf.Clamp(maximumFatigue, 1f, 100f);

        public float ActivationBlockThreshold =>
            Mathf.Clamp(activationBlockThreshold, 0f, MaximumFatigue);

        public float FatigueGainPerHour => Mathf.Max(0f, fatigueGainPerHour);

        public float FatigueRecoveryPerHour => Mathf.Max(0f, fatigueRecoveryPerHour);

        public float GetMultiplier(RangedStanceDef stance)
        {
            if (stance == null)
            {
                return 1f;
            }

            EnsureMultiplierList();

            for (int i = 0; i < stanceMultipliers.Count; i++)
            {
                RangedStanceFatigueSetting setting = stanceMultipliers[i];
                if (setting != null && setting.stanceDefName == stance.defName)
                {
                    return Mathf.Clamp(setting.multiplier, 0f, 5f);
                }
            }

            float defaultMultiplier = Mathf.Clamp(stance.defaultFatigueMultiplier, 0f, 5f);
            stanceMultipliers.Add(new RangedStanceFatigueSetting(stance.defName, defaultMultiplier));
            return defaultMultiplier;
        }

        public void SetMultiplier(RangedStanceDef stance, float value)
        {
            if (stance == null)
            {
                return;
            }

            EnsureMultiplierList();
            value = Mathf.Clamp(value, 0f, 5f);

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

            Scribe_Values.Look(ref fatigueGainPerHour, "fatigueGainPerHour", 5f);
            Scribe_Values.Look(ref fatigueRecoveryPerHour, "fatigueRecoveryPerHour", 10f);
            Scribe_Values.Look(ref activationBlockThreshold, "activationBlockThreshold", 75f);
            Scribe_Values.Look(ref maximumFatigue, "maximumFatigue", 100f);
            Scribe_Collections.Look(ref stanceMultipliers, "stanceMultipliers", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureMultiplierList();
                fatigueGainPerHour = Mathf.Max(0f, fatigueGainPerHour);
                fatigueRecoveryPerHour = Mathf.Max(0f, fatigueRecoveryPerHour);
                maximumFatigue = Mathf.Clamp(maximumFatigue, 1f, 100f);
                activationBlockThreshold = Mathf.Clamp(activationBlockThreshold, 0f, maximumFatigue);
            }
        }

        public void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("疲劳增长 / Fatigue gain per in-game hour: " + FatigueGainPerHour.ToString("0.##"));
            fatigueGainPerHour = listing.Slider(FatigueGainPerHour, 0f, 30f);
            listing.Gap();

            listing.Label("无姿态时恢复 / Fatigue recovery per inactive in-game hour: " + FatigueRecoveryPerHour.ToString("0.##"));
            fatigueRecoveryPerHour = listing.Slider(FatigueRecoveryPerHour, 0f, 30f);
            listing.Gap();

            listing.Label("新姿态阻断阈值 / Threshold blocking new stances: " + ActivationBlockThreshold.ToString("0.##"));
            activationBlockThreshold = listing.Slider(ActivationBlockThreshold, 0f, MaximumFatigue);
            listing.Gap();

            listing.Label("疲劳上限（达到时自动解除当前姿态，暂定） / Maximum fatigue (stance cancellation is provisional): " + MaximumFatigue.ToString("0.##"));
            maximumFatigue = listing.Slider(MaximumFatigue, 1f, 100f);
            activationBlockThreshold = Mathf.Clamp(activationBlockThreshold, 0f, MaximumFatigue);
            listing.GapLine();

            listing.Label("各姿态疲劳增长倍率 / Per-stance fatigue multipliers");
            List<RangedStanceDef> defs = DefDatabase<RangedStanceDef>.AllDefsListForReading;
            if (defs == null || defs.Count == 0)
            {
                listing.Label("尚未定义远程姿态 / No ranged stances are currently defined.");
            }
            else
            {
                for (int i = 0; i < defs.Count; i++)
                {
                    RangedStanceDef stance = defs[i];
                    float multiplier = GetMultiplier(stance);
                    listing.Label(stance.LabelCap + ": " + multiplier.ToString("0.##") + "x");
                    SetMultiplier(stance, listing.Slider(multiplier, 0f, 5f));
                }
            }

            listing.End();
        }

        private void EnsureMultiplierList()
        {
            if (stanceMultipliers == null)
            {
                stanceMultipliers = new List<RangedStanceFatigueSetting>();
            }
        }
    }
}
