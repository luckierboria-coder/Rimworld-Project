using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Verse;

namespace MedievalCombatStances
{
    public sealed class MCSSettings : ModSettings
    {
        private Dictionary<string, float> numericValues = new Dictionary<string, float>();
        private bool enableNpcAutoStance = true;
        private Vector2 scrollPosition = Vector2.zero;

        public float GetValue(string key)
        {
            MCSSettingsCatalog.EnsureRegistered();
            if (numericValues != null && numericValues.TryGetValue(key, out float value))
                return value;

            MCSNumericSetting definition = MCSSettingsCatalog.Get(key);
            return definition != null ? definition.DefaultValue : 0f;
        }

        public void SetValue(string key, float value)
        {
            MCSNumericSetting definition = MCSSettingsCatalog.Get(key);
            if (definition == null)
                return;

            if (numericValues == null)
                numericValues = new Dictionary<string, float>();

            value = Mathf.Clamp(value, definition.MinValue, definition.MaxValue);
            if (definition.Step > 0f)
                value = Mathf.Round(value / definition.Step) * definition.Step;

            numericValues[key] = value;
        }

        public bool EnableNpcAutoStance
        {
            get => enableNpcAutoStance;
            set => enableNpcAutoStance = value;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref numericValues, "numericValues", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref enableNpcAutoStance, "enableNpcAutoStance", true);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (numericValues == null)
                    numericValues = new Dictionary<string, float>();

                foreach (MCSNumericSetting definition in MCSSettingsCatalog.All)
                {
                    if (!numericValues.ContainsKey(definition.Key))
                        numericValues[definition.Key] = definition.DefaultValue;
                }
            }
        }

        public void DoWindowContents(Rect inRect)
        {
            MCSSettingsCatalog.EnsureRegistered();

            IReadOnlyList<MCSNumericSetting> entries = MCSSettingsCatalog.All;
            float viewHeight = 52f + entries.Count * 30f;
            Rect viewRect = new Rect(0f, 0f, inRect.width - 18f, viewHeight);

            Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);
            float y = 0f;

            Widgets.Label(new Rect(0f, y, viewRect.width, 28f), "All numeric values below are adjustable.");
            y += 32f;

            Widgets.CheckboxLabeled(new Rect(0f, y, viewRect.width, 26f), "Enable NPC automatic stance selection", ref enableNpcAutoStance);
            y += 32f;

            string currentGroup = null;
            foreach (MCSNumericSetting definition in entries)
            {
                if (currentGroup != definition.Group)
                {
                    currentGroup = definition.Group;
                    Widgets.Label(new Rect(0f, y, viewRect.width, 26f), "— " + currentGroup + " —");
                    y += 28f;
                }

                float current = GetValue(definition.Key);
                Rect labelRect = new Rect(0f, y, viewRect.width * 0.43f, 24f);
                Rect sliderRect = new Rect(viewRect.width * 0.44f, y, viewRect.width * 0.43f, 24f);
                Rect valueRect = new Rect(viewRect.width * 0.88f, y, viewRect.width * 0.12f, 24f);

                Widgets.Label(labelRect, definition.Label);
                float updated = Widgets.HorizontalSlider(sliderRect, current, definition.MinValue, definition.MaxValue, true);
                if (!Mathf.Approximately(updated, current))
                    SetValue(definition.Key, updated);

                Widgets.Label(valueRect, updated.ToString("0.##", CultureInfo.InvariantCulture));
                y += 28f;
            }

            Widgets.EndScrollView();
        }
    }
}
