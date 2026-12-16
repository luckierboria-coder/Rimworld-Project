using System;
using System.Globalization;
using UnityEngine;
using Verse;

namespace MSC.Core
{
    // Settings UI only. Keep a typed draft until Enter, focus loss, tab change,
    // or WriteSettings, so intermediate text cannot change coupled thresholds.
    internal sealed class NumericSettingEditor
    {
        private string activeKey;
        private string draft;
        private Action<float> apply;
        private float min, max;
        private bool whole;

        private static float Normalize(float value, float lower, float upper, bool integer, float step = 0f)
        {
            if (integer) value = Mathf.Round(value);
            else if (step > 0f) value = Mathf.Round(value / step) * step;
            return Mathf.Clamp(value, lower, upper);
        }

        private static string Format(float value) => value.ToString("0.########", CultureInfo.InvariantCulture);

        internal float? CommitPending()
        {
            if (activeKey == null) return null;
            var setter = apply;
            string text = draft;
            float lower = min, upper = max;
            bool integer = whole;
            activeKey = null;
            draft = null;
            apply = null;
            if (!(float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                || float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
                || !float.IsFinite(value)) return null;
            value = Normalize(value, lower, upper, integer);
            setter?.Invoke(value);
            return value;
        }

        internal void Row(string key, Rect row, float value, float lower, float upper,
            Action<float> setter, float sliderStep = 0f, bool integer = false)
        {
            float fieldWidth = Mathf.Min(100f, row.width * 0.30f);
            var slider = new Rect(row.x, row.y, Mathf.Max(1f, row.width - fieldWidth - 8f), row.height);
            var field = new Rect(row.xMax - fieldWidth, row.y, fieldWidth, row.height);
            Draw(key, slider, field, value, lower, upper, setter, sliderStep, integer);
        }

        internal void Draw(string key, Rect slider, Rect field, float value, float lower, float upper,
            Action<float> setter, float sliderStep = 0f, bool integer = false)
        {
            upper = Mathf.Max(lower, upper);
            value = Mathf.Clamp(value, lower, upper);
            string control = "MSC.Numeric." + key;
            if (activeKey == key)
            {
                // Refresh dynamic bounds and callback; do not clamp the draft mid-typing.
                min = lower; max = upper; whole = integer; apply = setter;
                var ev = Event.current;
                bool focused = GUI.GetNameOfFocusedControl() == control;
                bool enter = focused && ev.type == EventType.KeyDown &&
                    (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter);
                bool outside = ev.type == EventType.MouseDown && !field.Contains(ev.mousePosition);
                if (!focused || enter || outside)
                {
                    value = CommitPending() ?? value;
                    if (enter) { ev.Use(); GUI.FocusControl(null); }
                }
            }

            float slide = upper > lower ? Widgets.HorizontalSlider(slider, value, lower, upper, true) : lower;
            if (slide != value)
            {
                if (activeKey != null) CommitPending();
                value = Normalize(slide, lower, upper, integer, sliderStep);
                setter(value);
                GUI.FocusControl(null);
            }

            GUI.SetNextControlName(control);
            string shown = activeKey == key ? draft : Format(value);
            string typed = Widgets.TextField(field, shown, 24);
            if (typed != shown)
            {
                if (activeKey != key) CommitPending();
                activeKey = key; draft = typed; min = lower; max = upper; whole = integer; apply = setter;
            }
            TooltipHandler.TipRegion(field, "MSC_Set_NumericInputTip".Translate());
        }
    }
}
