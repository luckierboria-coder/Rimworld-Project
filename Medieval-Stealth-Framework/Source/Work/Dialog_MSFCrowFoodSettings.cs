using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Per-tower watchcrow food settings: allow/disallow food categories and
    /// pick individual foods from a searchable list. Each food row cycles
    /// between category default, forced allow and forced forbid.
    /// </summary>
    public sealed class Dialog_MSFCrowFoodSettings : Window
    {
        private readonly CompMSFWatchcrow tower;
        private readonly MSFScrollPane scrollPane = new MSFScrollPane();
        private readonly List<ThingDef> foods = new List<ThingDef>();
        private readonly List<ThingDef> filtered = new List<ThingDef>();
        private string search = string.Empty;
        private string lastSearch;

        public Dialog_MSFCrowFoodSettings(CompMSFWatchcrow comp)
        {
            tower = comp;
            doCloseButton = true;
            doCloseX = true;
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            BuildFoodList();
        }

        public override Vector2 InitialSize => new Vector2(760f, 680f);

        private void BuildFoodList()
        {
            foods.Clear();
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefs)
            {
                if (def?.ingestible == null || !def.IsNutritionGivingIngestible) continue;
                if (def.ingestible.drugCategory != DrugCategory.None) continue;
                if (def.thingClass != null && typeof(Corpse).IsAssignableFrom(def.thingClass)) continue;
                if (!(def.ingestible.CachedNutrition > 0f)) continue;
                if (string.IsNullOrEmpty(def.defName)) continue;
                foods.Add(def);
            }
            foods.Sort(CompareFoods);
            lastSearch = null;
            RebuildFiltered();
        }

        private static int CompareFoods(ThingDef a, ThingDef b)
        {
            int byLabel = string.Compare(a.label, b.label, StringComparison.OrdinalIgnoreCase);
            return byLabel != 0 ? byLabel : string.Compare(a.defName, b.defName, StringComparison.Ordinal);
        }

        private void RebuildFiltered()
        {
            filtered.Clear();
            string query = search ?? string.Empty;
            for (int i = 0; i < foods.Count; i++)
            {
                ThingDef def = foods[i];
                if (CrowFoodPolicy.MatchesSearch(def.label, def.defName, query)) filtered.Add(def);
            }
            lastSearch = query;
        }

        private static string CategoryLabel(ThingDef def)
        {
            FoodTypeFlags type = def.ingestible.foodType;
            if ((type & FoodTypeFlags.Meal) != 0) return "MFSF_CrowCategoryMeals".Translate();
            if ((type & FoodTypeFlags.Meat) != 0) return "MFSF_CrowCategoryMeat".Translate();
            if ((type & (FoodTypeFlags.VegetableOrFruit | FoodTypeFlags.Seed)) != 0)
                return "MFSF_CrowCategoryPlants".Translate();
            return "MFSF_CrowCategoryOther".Translate();
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (tower == null || tower.parent == null || !tower.parent.Spawned)
            {
                Close();
                return;
            }
            if ((search ?? string.Empty) != lastSearch) RebuildFiltered();

            float y = 0f;
            Widgets.Label(new Rect(0f, y, inRect.width, 30f),
                "MFSF_CrowFoodSettingsTitle".Translate(tower.parent.LabelCap));
            y += 34f;

            CrowFoodCategories categories = tower.FoodCategories;
            bool plants = CrowFoodPolicy.HasCategory(categories, CrowFoodCategories.Plants);
            bool meat = CrowFoodPolicy.HasCategory(categories, CrowFoodCategories.Meat);
            bool meals = CrowFoodPolicy.HasCategory(categories, CrowFoodCategories.Meals);
            float checkboxWidth = Mathf.Max(150f, (inRect.width - 16f) / 3f);
            Widgets.CheckboxLabeled(new Rect(0f, y, checkboxWidth, 28f),
                "MFSF_CrowCategoryPlants".Translate(), ref plants, false, null, null, false, false);
            Widgets.CheckboxLabeled(new Rect(checkboxWidth + 8f, y, checkboxWidth, 28f),
                "MFSF_CrowCategoryMeat".Translate(), ref meat, false, null, null, false, false);
            Widgets.CheckboxLabeled(new Rect((checkboxWidth + 8f) * 2f, y, checkboxWidth, 28f),
                "MFSF_CrowCategoryMeals".Translate(), ref meals, false, null, null, false, false);
            if (plants != CrowFoodPolicy.HasCategory(categories, CrowFoodCategories.Plants))
                tower.SetFoodCategory(CrowFoodCategories.Plants, plants);
            if (meat != CrowFoodPolicy.HasCategory(categories, CrowFoodCategories.Meat))
                tower.SetFoodCategory(CrowFoodCategories.Meat, meat);
            if (meals != CrowFoodPolicy.HasCategory(categories, CrowFoodCategories.Meals))
                tower.SetFoodCategory(CrowFoodCategories.Meals, meals);
            y += 34f;

            if (Widgets.ButtonText(new Rect(0f, y, 170f, 28f), "MFSF_CrowFoodResetDefaults".Translate()))
                tower.ResetFoodFilterToDefaults();
            if (Widgets.ButtonText(new Rect(178f, y, 170f, 28f), "MFSF_CrowFoodClearOverrides".Translate()))
                tower.ClearFoodOverrides();
            y += 34f;

            Widgets.Label(new Rect(0f, y, inRect.width, 44f), "MFSF_CrowFoodSettingsHint".Translate());
            y += 48f;

            Widgets.Label(new Rect(0f, y + 3f, 110f, 28f), "MFSF_CrowFoodSearch".Translate());
            search = Widgets.TextField(new Rect(112f, y, 240f, 28f), search ?? string.Empty);
            if (Widgets.ButtonText(new Rect(360f, y, 170f, 28f), "MFSF_CrowFoodAllowShown".Translate()))
                tower.ApplyFoodOverrides(filtered, CrowFoodOverride.Allowed);
            if (Widgets.ButtonText(new Rect(538f, y, 170f, 28f), "MFSF_CrowFoodForbidShown".Translate()))
                tower.ApplyFoodOverrides(filtered, CrowFoodOverride.Forbidden);
            y += 34f;

            Widgets.Label(new Rect(0f, y, inRect.width, 24f),
                "MFSF_CrowFoodCount".Translate(foods.Count, tower.CustomAllowedCount, tower.CustomForbiddenCount));
            y += 28f;

            Rect outRect = new Rect(0f, y, inRect.width, Mathf.Max(60f, inRect.height - y - 48f));
            float rowHeight = 34f;
            float viewWidth = outRect.width - MSFScrollPane.WidthReserve;
            float contentHeight = filtered.Count * rowHeight;
            scrollPane.SetContent(contentHeight, outRect.height);
            scrollPane.HandleInput(outRect);
            float scrollY = scrollPane.ScrollY;
            float visibleBottom = scrollY + outRect.height;
            for (int i = 0; i < filtered.Count; i++)
            {
                float rowTop = i * rowHeight;
                if (rowTop + rowHeight <= scrollY + 0.01f) continue;
                if (rowTop >= visibleBottom - 0.01f) break;
                if (rowTop < scrollY - 0.01f || rowTop + rowHeight > visibleBottom + 0.01f) continue;
                float rowY = outRect.y + rowTop - scrollY;
                ThingDef def = filtered[i];
                var rowRect = new Rect(outRect.x, rowY, viewWidth, rowHeight - 2f);
                if (Mouse.IsOver(rowRect)) Widgets.DrawHighlight(rowRect);
                Widgets.Label(new Rect(rowRect.x + 4f, rowY + 4f, viewWidth - 164f, 26f),
                    "MFSF_CrowFoodRow".Translate(def.LabelCap, CategoryLabel(def),
                        def.ingestible.CachedNutrition.ToString("0.##")));
                CrowFoodOverride state = tower.FoodOverrideOf(def.defName);
                string stateLabel = state == CrowFoodOverride.Allowed ? "MFSF_CrowFoodAllowed".Translate() :
                    state == CrowFoodOverride.Forbidden ? "MFSF_CrowFoodForbidden".Translate() :
                    "MFSF_CrowFoodDefault".Translate();
                var buttonRect = new Rect(rowRect.x + viewWidth - 154f, rowY + 2f, 146f, 26f);
                if (Widgets.ButtonText(buttonRect, stateLabel))
                    tower.CycleFoodOverride(def.defName);
                if (Mouse.IsOver(buttonRect))
                    TooltipHandler.TipRegion(buttonRect, "MFSF_CrowFoodStateTip".Translate());
            }
            scrollPane.DrawScrollbar(outRect);
        }
    }
}
