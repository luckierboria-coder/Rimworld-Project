using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MSC.Core
{
    // UI only: append to the native capacity overview using its returned layout cursor.
    internal static class HealthStaminaRow
    {
        private const float RowHeight = 24f;
        private static FieldInfo tabSize;

        internal static void Install(Harmony harmony)
        {
            var overview = AccessTools.Method(typeof(HealthCardUtility), "DrawOverviewTab",
                new[] { typeof(Rect), typeof(Pawn), typeof(float) });
            if (overview == null || overview.ReturnType != typeof(float))
            {
                Log.Warning("[MSC] Native health overview signature unavailable; RimHUD remains available.");
                return;
            }
            try
            {
                harmony.Patch(overview, postfix: new HarmonyMethod(typeof(HealthStaminaRow), nameof(DrawPostfix))
                    { priority = Priority.First });
            }
            catch (Exception e)
            {
                Log.Warning("[MSC] Health stamina row unavailable: " + e.Message);
                return;
            }

            // Reserve room in the vanilla inspect tab, without changing other health data.
            tabSize = AccessTools.Field(typeof(ITab_Pawn_Health), "size");
            var ctor = AccessTools.Constructor(typeof(ITab_Pawn_Health), Type.EmptyTypes);
            if (tabSize == null || tabSize.FieldType != typeof(Vector2) || ctor == null)
            {
                Log.Warning("[MSC] Health tab sizing API unavailable; check stamina row visibility.");
                return;
            }
            try
            {
                harmony.Patch(ctor, postfix: new HarmonyMethod(typeof(HealthStaminaRow), nameof(ResizePostfix)));
            }
            catch (Exception e) { Log.Warning("[MSC] Health tab resizing unavailable: " + e.Message); }
        }

        public static void ResizePostfix(ITab_Pawn_Health __instance)
        {
            if (tabSize?.GetValue(__instance) is Vector2 size)
            {
                size.y += RowHeight + 4f;
                tabSize.SetValue(__instance, size);
            }
        }

        public static void DrawPostfix(Rect __0, Pawn __1, ref float __result)
        {
            if (!CombatStamina.Eligible(__1) || !float.IsFinite(__result) || __0.width <= 0f) return;

            // DrawOverviewTab's result is the next local Y coordinate.
            Rect row = new Rect(0f, __result, __0.width, RowHeight);
            var oldAnchor = Text.Anchor;
            var oldFont = Text.Font;
            var oldColor = GUI.color;
            try
            {
                GUI.color = Color.white;
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                float labelWidth = row.width * 0.48f;
                Widgets.Label(new Rect(row.x, row.y, labelWidth, row.height), "MSC_UI_Stamina".Translate());
                Text.Anchor = TextAnchor.MiddleRight;
                float fraction = Mathf.Clamp01(CombatStamina.Read(__1) / CombatStamina.Maximum);
                Widgets.Label(new Rect(row.x + labelWidth, row.y, row.width - labelWidth - 4f, row.height),
                    fraction.ToStringPercent());
                __result += RowHeight + 4f;
            }
            finally
            {
                Text.Anchor = oldAnchor;
                Text.Font = oldFont;
                GUI.color = oldColor;
            }
        }
    }
}
