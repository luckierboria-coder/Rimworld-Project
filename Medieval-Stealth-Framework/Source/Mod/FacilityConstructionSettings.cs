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
            building.costList = new System.Collections.Generic.List<ThingDefCountClass>
            {
                new ThingDefCountClass(material, System.Math.Clamp(count, 1, 10000))
            };
        }
    }
}
