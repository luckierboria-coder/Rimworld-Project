using System.Collections.Generic;
using MSC.Core;
using UnityEngine;
using Verse;

namespace MSC.Melee
{
    public sealed class MeleeSettings : IExposable
    {
        internal static int Revision { get; private set; }
        private Dictionary<string, float> numericValues = new Dictionary<string, float>();
        private bool enableNpcAutoStance = true;
        private int balanceRevision = 1;
        private Vector2 scrollPosition = Vector2.zero;

        public float GetValue(string key)
        {
            MeleeSettingsCatalog.EnsureRegistered();
            // Paired stances share one adjustable magnitude; opposite sign or 2-x.
            switch (key)
            {
                case "Fatigue.Multiplier.Offense": return GetValue("Fatigue.Multiplier.Guard");
                case "Fatigue.Multiplier.Counter": return GetValue("Fatigue.Multiplier.Skirmish");
                case "Stance.Offense.ParryOffset": return -GetValue("Stance.Guard.ParryOffset");
                case "Stance.Offense.DodgeOffset": return -GetValue("Stance.Guard.DodgeOffset");
                case "Stance.Offense.CooldownMultiplier": return 2f - GetValue("Stance.Guard.CooldownMultiplier");
                case "Stance.Offense.DamageFactor": return 2f - GetValue("Stance.Guard.DamageFactor");
                case "Stance.Counter.ParryOffset": return -GetValue("Stance.Skirmish.ParryOffset");
                case "Stance.Counter.DodgeOffset": return -GetValue("Stance.Skirmish.DodgeOffset");
                case "Stance.Counter.MoveSpeedFactor": return 2f - GetValue("Stance.Skirmish.MoveSpeedFactor");
                case "Stance.Counter.RiposteChanceOffset": return -GetValue("Stance.Skirmish.RiposteChanceOffset");
            }
            if (numericValues != null && numericValues.TryGetValue(key, out float value))
            {
                var definitionForSavedValue = MeleeSettingsCatalog.Get(key);
                return ClampStaminaSetting(key, definitionForSavedValue == null ? value :
                    Mathf.Clamp(value, definitionForSavedValue.MinValue, definitionForSavedValue.MaxValue));
            }

            NumericSettingDefinition definition = MeleeSettingsCatalog.Get(key);
            return definition != null ? definition.DefaultValue : 0f;
        }

        private static float ClampStaminaSetting(string key, float value)
        {
            if (key.StartsWith("Fatigue.Multiplier.", System.StringComparison.Ordinal))
                return Mathf.Clamp(value, 1.05f, 10f);
            if (key == "Fatigue.MeleeAttackBase" || key == "Fatigue.ReceivedMeleeHitBase")
                return Mathf.Clamp(value, 0.1f, 100f);
            return value;
        }

        public void SetValue(string key, float value) => SetValue(key, value, true);

        private void SetValue(string key, float value, bool snapToStep)
        {
            NumericSettingDefinition definition = MeleeSettingsCatalog.Get(key);
            if (definition == null)
                return;

            if (numericValues == null)
                numericValues = new Dictionary<string, float>();

            value = Mathf.Clamp(value, definition.MinValue, definition.MaxValue);
            if (snapToStep && definition.Step > 0f)
                value = Mathf.Round(value / definition.Step) * definition.Step;

            float next = ClampStaminaSetting(key, Mathf.Clamp(value, definition.MinValue, definition.MaxValue));
            if (!numericValues.TryGetValue(key, out float prior) || prior != next) { numericValues[key] = next; Revision++; }
        }

        public bool EnableNpcAutoStance
        {
            get => enableNpcAutoStance;
            set => enableNpcAutoStance = value;
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref numericValues, "numericValues", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref enableNpcAutoStance, "enableNpcAutoStance", true);
            Scribe_Values.Look(ref balanceRevision, "balanceRevision", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (numericValues == null)
                    numericValues = new Dictionary<string, float>();

                // Old UI persisted all defaults. Migrate the previous default only;
                // preserve explicitly different custom shield costs.
                if (balanceRevision < 1)
                {
                    if (numericValues.TryGetValue("Fatigue.BlockBase", out float block) && Mathf.Approximately(block, 1f))
                        numericValues["Fatigue.BlockBase"] = 0.35f;
                    // Counter cooldown was derived before this version; old stored values were ignored.
                    numericValues.Remove("Stance.Counter.CooldownMultiplier");
                    balanceRevision = 1;
                }

                foreach (NumericSettingDefinition definition in MeleeSettingsCatalog.All)
                {
                    if (!numericValues.ContainsKey(definition.Key))
                        numericValues[definition.Key] = definition.DefaultValue;
                }
            }
        }

        internal void DoWindowContents(Rect inRect, NumericSettingEditor numeric)
        {
            MeleeSettingsCatalog.EnsureRegistered();

            IReadOnlyList<NumericSettingDefinition> entries = MeleeSettingsCatalog.All;
            float viewHeight = 400f + entries.Count * 44f;
            Rect viewRect = new Rect(0f, 0f, inRect.width - 18f, viewHeight);

            Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);
            float y = 0f;

            Widgets.Label(new Rect(0f, y, viewRect.width, 28f), "MSC_Set_AllAdjustable".Translate());
            y += 32f;

            Widgets.CheckboxLabeled(new Rect(0f, y, viewRect.width, 26f), "MSC_Set_NpcToggle".Translate(), ref enableNpcAutoStance);
            y += 32f;

            string currentGroup = null;
            foreach (NumericSettingDefinition definition in entries)
            {
                if (currentGroup != definition.Group)
                {
                    currentGroup = definition.Group;
                    Widgets.Label(new Rect(0f, y, viewRect.width, 26f), "— " + ("MSC_Group_" + System.Text.RegularExpressions.Regex.Replace(currentGroup, "[^a-zA-Z0-9]+", "_")).Translate() + " —");
                    y += 28f;
                }

                float current = GetValue(definition.Key);
                Rect labelRect = new Rect(0f, y, viewRect.width * 0.43f, 40f);
                Rect numericRect = new Rect(viewRect.width * 0.44f, y, viewRect.width * 0.56f - 4f, 28f);

                Widgets.Label(labelRect, ("MSC_Num_" + definition.Key.Replace('.', '_')).Translate());
                TooltipHandler.TipRegion(labelRect, ("MSC_Num_" + definition.Key.Replace('.', '_')).Translate());
                string key = definition.Key;
                bool integer = key.StartsWith("Unlock.", System.StringComparison.Ordinal) ||
                    key == "AI.EvaluationIntervalTicks" || key == "AI.CombatMemoryTicks" ||
                    key == "AI.MaximumNearbyPawns";
                numeric.Row("melee." + key, numericRect, current, definition.MinValue, definition.MaxValue,
                    value => SetValue(key, value, false), definition.Step, integer);
                y += 44f;
            }

            Widgets.EndScrollView();
        }
    }
}
