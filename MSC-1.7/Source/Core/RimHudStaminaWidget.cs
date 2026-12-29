using UnityEngine;
using Verse;

namespace MSC.Core
{
    // RimHUD CustomWidgetDef API v1, no direct RimHUD assembly dependency.
    public static class RimHudStaminaWidget
    {
        private static readonly Color normal = new Color(0.22f, 0.60f, 0.36f);
        private static readonly Color low = new Color(0.83f, 0.53f, 0.16f);
        private static readonly Color exhausted = new Color(0.68f, 0.21f, 0.19f);
        public static float GetMaxHeight() => 24f;
        public static bool OnDraw(Pawn pawn, Rect rect)
        {
            if (!CombatStamina.Eligible(pawn)) return false;
            DrawBar(pawn, rect, true);
            return true;
        }

        internal static void DrawBar(Pawn pawn, Rect rect, bool showLabel)
        {
            float current = CombatStamina.Read(pawn), max = CombatStamina.Maximum;
            float fill = Mathf.Clamp01(current / max);
            Widgets.DrawBoxSolid(rect, new Color(0.16f, 0.16f, 0.16f));
            var color = current < CombatStamina.AttackMinimum ? exhausted : current < CombatStamina.SlowThreshold ? low : normal;
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, Mathf.Max(0f, (rect.width - 2f) * fill), Mathf.Max(0f,rect.height - 2f)), color);
            var old = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(rect, (showLabel ? (string)"MSC_UI_Stamina".Translate() + " " : "") + current.ToString("0") + "/" + max.ToString("0"));
            Text.Anchor = old;
            TooltipHandler.TipRegion(rect, "MSC_UI_Stamina".Translate() + "\n" + "MSC_UI_AttackLock".Translate() + ": " +
                CombatStamina.AttackMinimum.ToString("0.0") + "\n" + "MSC_UI_Slow".Translate() + ": " + CombatStamina.SlowThreshold.ToString("0.0"));
        }
    }
}
