using System.Collections.Generic;
using System.Reflection;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MSC.Melee
{
    internal static class MeleeMasteryTabPatches
    {
        private const float SummaryHeight = 180f;
        private static readonly HashSet<ITab_Pawn_Character> extendedTabs = new HashSet<ITab_Pawn_Character>();
        private static readonly FieldInfo sizeField = AccessTools.Field(typeof(InspectTabBase), "size");
        private static readonly MethodInfo pawnGetter = AccessTools.Method(typeof(ITab_Pawn_Character), "get_PawnToShowInfoAbout");

        public static void Install(Harmony harmony)
        {
            MethodInfo updateSize = AccessTools.Method(typeof(ITab_Pawn_Character), "UpdateSize");
            if (updateSize != null && sizeField != null && pawnGetter != null)
            {
                harmony.Patch(updateSize,
                    prefix: new HarmonyMethod(typeof(MeleeMasteryTabPatches), nameof(UpdateSizePrefix)),
                    postfix: new HarmonyMethod(typeof(MeleeMasteryTabPatches), nameof(UpdateSizePostfix)));
            }
            else
                Log.Warning("[MSC: Melee] Character tab size/Pawn accessors were not found; Skills-page mastery panel height extension is disabled.");

            MethodInfo fillTab = AccessTools.Method(typeof(ITab_Pawn_Character), "FillTab");
            if (fillTab != null)
                harmony.Patch(fillTab, transpiler: new HarmonyMethod(typeof(MeleeMasteryTabPatches), nameof(FillTabTranspiler)));
            else
                Log.Warning("[MSC: Melee] ITab_Pawn_Character.FillTab was not found; Skills-page mastery panel is disabled.");

            MethodInfo inspectString = AccessTools.Method(typeof(ThingWithComps), nameof(ThingWithComps.GetInspectString));
            if (inspectString != null)
                harmony.Patch(inspectString, postfix: new HarmonyMethod(typeof(MeleeMasteryTabPatches), nameof(WeaponInspectStringPostfix)));
            else
                Log.Warning("[MSC: Melee] ThingWithComps.GetInspectString was not found; equipped-weapon mastery tooltip is disabled.");
        }

        public static void UpdateSizePrefix(ITab_Pawn_Character __instance)
        {
            if (__instance != null && extendedTabs.Remove(__instance) && sizeField != null)
            {
                Vector2 size = (Vector2)sizeField.GetValue(__instance);
                size.y = Mathf.Max(0f, size.y - SummaryHeight);
                sizeField.SetValue(__instance, size);
            }
        }

        public static void UpdateSizePostfix(ITab_Pawn_Character __instance)
        {
            Pawn pawn = __instance == null || pawnGetter == null ? null : pawnGetter.Invoke(__instance, null) as Pawn;
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike || sizeField == null)
                return;

            Vector2 size = (Vector2)sizeField.GetValue(__instance);
            size.y += SummaryHeight;
            sizeField.SetValue(__instance, size);
            extendedTabs.Add(__instance);
        }

        public static IEnumerable<CodeInstruction> FillTabTranspiler(IEnumerable<CodeInstruction> codes, ILGenerator generator)
        {
            MethodInfo drawCardMethod = AccessTools.Method(typeof(CharacterCardUtility), nameof(CharacterCardUtility.DrawCharacterCard));
            MethodInfo drawSummaryMethod = AccessTools.Method(typeof(MeleeMasteryTabPatches), nameof(DrawMasterySummary));
            if (drawCardMethod == null || drawSummaryMethod == null)
            {
                Log.Error("[MSC: Melee] Character-card method lookup failed; leaving FillTab unchanged.");
                foreach (CodeInstruction original in codes)
                    yield return original;
                yield break;
            }

            LocalBuilder savedRect = generator.DeclareLocal(typeof(Rect));
            LocalBuilder savedPawn = generator.DeclareLocal(typeof(Pawn));
            bool rectMatched = false;
            bool pawnMatched = false;
            bool summaryInjected = false;

            foreach (CodeInstruction code in codes)
            {
                yield return code;

                if (code.opcode == OpCodes.Newobj && code.operand is ConstructorInfo ctor && ctor.DeclaringType == typeof(Rect))
                {
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Stloc, savedRect);
                    rectMatched = true;
                }
                else if (rectMatched && code.operand is MethodInfo method && method.Name == "get_PawnToShowInfoAbout")
                {
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Stloc, savedPawn);
                    pawnMatched = true;
                }
                else if (pawnMatched && code.Calls(drawCardMethod))
                {
                    yield return new CodeInstruction(OpCodes.Ldloc, savedRect);
                    yield return new CodeInstruction(OpCodes.Ldloc, savedPawn);
                    yield return new CodeInstruction(OpCodes.Call, drawSummaryMethod);
                    summaryInjected = true;
                }
            }

            if (!summaryInjected)
                Log.Error("[MSC: Melee] Failed to inject weapon mastery panel into ITab_Pawn_Character.FillTab.");
        }

        public static void DrawMasterySummary(Rect rect, Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                return;

            Rect panel = new Rect(rect.x + 10f, rect.yMax - SummaryHeight + 5f, rect.width - 20f, SummaryHeight - 10f);
            Widgets.DrawMenuSection(panel);

            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;

            Rect header = new Rect(panel.x + 10f, panel.y + 4f, panel.width - 20f, 24f);
            Widgets.Label(header, "MSC: Melee — Weapon Mastery");
            Widgets.DrawLineHorizontal(panel.x + 8f, panel.y + 29f, panel.width - 16f);

            float columnWidth = (panel.width - 28f) / 2f;
            for (int i = 0; i < 11; i++)
            {
                MeleeWeaponCategory category = (MeleeWeaponCategory)i;
                int column = i < 6 ? 0 : 1;
                int row = column == 0 ? i : i - 6;
                float x = panel.x + 10f + column * (columnWidth + 8f);
                float y = panel.y + 33f + row * 21f;

                Rect nameRect = new Rect(x, y, columnWidth * 0.62f, 20f);
                Rect valueRect = new Rect(x + columnWidth * 0.63f, y, columnWidth * 0.37f, 20f);
                Widgets.Label(nameRect, CategoryLabel(category));
                Widgets.Label(valueRect, MeleeWeaponMastery.GetMasteryProgressText(pawn, category));
            }

            Text.Font = previousFont;
            Text.Anchor = previousAnchor;
        }

        public static void WeaponInspectStringPostfix(Thing __instance, ref string __result)
        {
            if (!(__instance is ThingWithComps weapon) || weapon.def == null ||
                !(weapon.ParentHolder is Pawn_EquipmentTracker tracker) || tracker.pawn == null)
                return;

            MeleeWeaponCategory category = MeleeWeaponClassifier.GetCategory(weapon.def);
            if (category == MeleeWeaponCategory.Unarmed)
                return;

            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(tracker.pawn);
            int level = state?.GetMasteryLevel(category) ?? 1;
            __result += "\nMSC: Melee Weapon Mastery — " + CategoryLabel(category) + " Lv." + level;
        }

        private static string CategoryLabel(MeleeWeaponCategory category)
        {
            switch (category)
            {
                case MeleeWeaponCategory.OneHandedSword: return "One-handed sword";
                case MeleeWeaponCategory.TwoHandedSword: return "Two-handed sword";
                case MeleeWeaponCategory.OneHandedAxe: return "One-handed axe";
                case MeleeWeaponCategory.TwoHandedAxe: return "Two-handed axe";
                case MeleeWeaponCategory.OneHandedBlunt: return "One-handed blunt";
                case MeleeWeaponCategory.TwoHandedBlunt: return "Two-handed blunt";
                case MeleeWeaponCategory.Spear: return "Spear";
                case MeleeWeaponCategory.Polearm: return "Polearm";
                case MeleeWeaponCategory.Dagger: return "Dagger";
                case MeleeWeaponCategory.Other: return "Other";
                case MeleeWeaponCategory.Unarmed: return "Unarmed";
                default: return category.ToString();
            }
        }
    }
}
