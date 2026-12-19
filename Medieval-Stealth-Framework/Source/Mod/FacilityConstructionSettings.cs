using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MedievalStealth
{
    // Def cost lists are changed only once, after the definitions have loaded.
    // Existing blueprints and construction jobs never have costs rewritten live.
    internal static class FacilityConstructionSettings
    {
        internal static void ApplyAtStartup(MedievalStealthSettings config)
        {
            if (config == null || !config.OverrideFacilityCosts) return;
            Apply("MFSF_LookoutPost", config.LookoutMaterialDef, config.LookoutMaterialCount);
            Apply("MFSF_WatchcrowTower", config.WatchcrowMaterialDef, config.WatchcrowMaterialCount);
        }

        private static void Apply(string buildingName, string materialName, int count)
        {
            var building = DefDatabase<ThingDef>.GetNamedSilentFail(buildingName);
            var material = DefDatabase<ThingDef>.GetNamedSilentFail(materialName);
            if (building == null || material == null || material.category != ThingCategory.Item ||
                material.stackLimit < 1 || !material.EverHaulable)
            {
                Log.Warning("[MFSF] Invalid facility construction material or building: " +
                    buildingName + " / " + materialName + "; keeping the loaded Def cost.");
                return;
            }
            int safeCount = System.Math.Clamp(count, 1, 10000);
            if (buildingName == "MFSF_LookoutPost" &&
                material.stuffProps?.categories != null && material.stuffProps.categories.Count > 0)
            {
                // A Stuff-based lookout uses the actual chosen material for its
                // dynamic mesh tint and stone/wood construction treatment.
                building.costStuffCount = safeCount;
                building.stuffCategories = new List<StuffCategoryDef>(material.stuffProps.categories);
                building.costList = null;
                return;
            }

            if (buildingName == "MFSF_LookoutPost")
            {
                // Non-Stuff custom costs remain supported, but cannot provide
                // native Stuff tinting to the rendered structure.
                building.costStuffCount = 0;
                building.stuffCategories?.Clear();
            }
            building.costList = new List<ThingDefCountClass>
            {
                new ThingDefCountClass(material, safeCount)
            };
        }
    }
}
