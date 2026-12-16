using System;
using System.Reflection;
using System.Collections.Generic;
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
        private static Func<float, Color> nativeEfficiencyColor;
        private static bool paletteBindingAttempted;

        // GetEfficiencyLabel(Pawn, PawnCapacityDef) reads an actual body capacity.
        // Stamina is not a body capacity: use the same estimate function and color
        // table directly, without mutating the Pawn or inventing a second palette.
        private static void BindNativeColor()
        {
            if (paletteBindingAttempted) return;
            paletteBindingAttempted = true;
            try
            {
                var estimate = AccessTools.DeclaredMethod(typeof(HealthCardUtility),
                    "EfficiencyValueToEstimate", new[] { typeof(float) });
                var palette = AccessTools.Field(typeof(HealthCardUtility), "efficiencyToColor");
                if (estimate != null && estimate.IsStatic && estimate.ReturnType.IsEnum &&
                    palette != null && palette.IsStatic)
                {
                    var binder = typeof(HealthStaminaRow).GetMethod(nameof(BindPalette),
                        BindingFlags.NonPublic | BindingFlags.Static);
                    if (binder != null)
                        nativeEfficiencyColor = binder.MakeGenericMethod(estimate.ReturnType)
                            .Invoke(null, new object[] { estimate, palette }) as Func<float, Color>;
                }
                // Some builds expose an overload that accepts a numeric efficiency.
                if (nativeEfficiencyColor == null)
                {
                    var method = AccessTools.DeclaredMethod(typeof(HealthCardUtility), "GetEfficiencyLabel",
                        new[] { typeof(PawnCapacityDef), typeof(float) });
                    if (method != null && method.IsStatic && method.ReturnType == typeof(Pair<string, Color>))
                    {
                        var label = (Func<PawnCapacityDef, float, Pair<string, Color>>)method.CreateDelegate(
                            typeof(Func<PawnCapacityDef, float, Pair<string, Color>>));
                        nativeEfficiencyColor = fraction => label(PawnCapacityDefOf.Moving, fraction).Second;
                    }
                }
                if (nativeEfficiencyColor == null)
                {
                    var method = AccessTools.DeclaredMethod(typeof(HealthCardUtility), "GetEfficiencyLabel",
                        new[] { typeof(float), typeof(PawnCapacityDef) });
                    if (method != null && method.IsStatic && method.ReturnType == typeof(Pair<string, Color>))
                    {
                        var label = (Func<float, PawnCapacityDef, Pair<string, Color>>)method.CreateDelegate(
                            typeof(Func<float, PawnCapacityDef, Pair<string, Color>>));
                        nativeEfficiencyColor = fraction => label(fraction, PawnCapacityDefOf.Moving).Second;
                    }
                }
                if (nativeEfficiencyColor == null)
                    Log.Warning("[MSC] Native health capacity color API unavailable; using neutral text.");
                else
                    Log.Message("[MSC] Native health capacity palette bound.");
            }
            catch (Exception e)
            {
                nativeEfficiencyColor = null;
                Log.Warning("[MSC] Native health capacity color binding failed: " + e);
            }
        }

        private static Func<float, Color> BindPalette<T>(MethodInfo estimate, FieldInfo palette) where T : struct, Enum
        {
            if (!(palette.GetValue(null) is IDictionary<T, Color> colors) || colors.Count == 0)
                return null;
            var classify = (Func<float, T>)estimate.CreateDelegate(typeof(Func<float, T>));
            return fraction => colors.TryGetValue(classify(fraction), out var color) ? color : Color.white;
        }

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

            // Palette binding is deferred until first draw, after game Def initialization.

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
                // If an installed health UI mod alters the native API, disable the
                // optional palette once rather than throw during every redraw.
                try { BindNativeColor(); GUI.color = nativeEfficiencyColor?.Invoke(fraction) ?? Color.white; }
                catch (Exception e)
                {
                    nativeEfficiencyColor = null;
                    GUI.color = Color.white;
                    Log.Warning("[MSC] Native health color disabled: " + e.Message);
                }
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
