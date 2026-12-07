using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Allen.DBHFertilizerWear
{
    public sealed class WearSettings : ModSettings
    {
        public bool Enabled = true;
        public float WearChance = 0.5f;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Enabled, "harvestWearEnabled", true);
            Scribe_Values.Look(ref WearChance, "wearChance", 0.5f);
            WearChance = Math.Clamp(WearChance, 0f, 1f);
        }
    }

    public sealed class FertilizerWearMod : Mod
    {
        internal static WearSettings Settings;
        public FertilizerWearMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<WearSettings>();
        }

        public override string SettingsCategory() => "DBH Fertilizer Wear";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled("Allen_DBHFW_Enabled".Translate(), ref Settings.Enabled);
            listing.Label("Allen_DBHFW_Chance".Translate() + ": " + Settings.WearChance.ToString("P0"));
            Settings.WearChance = listing.Slider(Settings.WearChance, 0f, 1f);
            listing.Label("Allen_DBHFW_Help".Translate());
            listing.Label(WearPatches.Ready ? "Allen_DBHFW_Ready".Translate() : "Allen_DBHFW_Inactive".Translate());
            listing.End();
        }
    }

    [StaticConstructorOnStartup]
    internal static class WearPatches
    {
        private const string HarmonyId = "allen.dbhfertilizerwear";
        private static MethodInfo hygieneForMap;
        private static MethodInfo getFertilizer;
        private static MethodInfo gridValue;
        private static MethodInfo gridSet;
        private static object terrainFlag;
        internal static bool Ready { get; private set; }
        private static bool Active => Ready && FertilizerWearMod.Settings != null && FertilizerWearMod.Settings.Enabled;

        static WearPatches()
        {
            try
            {
                // DBH 1.7 BadHygiene.dll inspected: require exact signatures.
                Type hygieneType = RequireType("DubsBadHygiene.MapComponent_Hygiene");
                Type gridType = RequireType("DubsBadHygiene.GridLayer");
                Type utilityType = RequireType("DubsBadHygiene.DubUtils");
                hygieneForMap = RequireMethod(utilityType, "Hygiene", hygieneType, true, typeof(Map));
                getFertilizer = RequireMethod(hygieneType, "get_Fertilizer", gridType, false);
                gridValue = RequireMethod(gridType, "ValueAtFloat", typeof(float), false, typeof(IntVec3));
                var flagField = AccessTools.Field(RequireType("RimWorld.MapMeshFlagDefOf"), "Terrain");
                if (flagField == null || !flagField.IsStatic)
                    throw new MissingFieldException("RimWorld.MapMeshFlagDefOf", "Terrain");
                terrainFlag = flagField.GetValue(null);
                if (terrainFlag == null)
                    throw new InvalidOperationException("Terrain mesh flag not initialized");
                gridSet = RequireMethod(gridType, "SetAt", typeof(void), false,
                    typeof(IntVec3), typeof(float), typeof(bool), typeof(bool), flagField.FieldType);
                var useFertilizer = RequireMethod(hygieneType, "UseFertilizer", typeof(void), false,
                    typeof(IntVec3), typeof(int));
                // MO 1.7 patches this same collection event. Capture the map and
                // harvestability before the vanilla call can despawn/reset the plant.
                var collect = AccessTools.Method(typeof(Plant), nameof(Plant.PlantCollected));
                if (collect == null || collect.IsStatic || collect.ReturnType != typeof(void))
                    throw new MissingMethodException(typeof(Plant).FullName, nameof(Plant.PlantCollected));

                var harmony = new Harmony(HarmonyId);
                harmony.Patch(collect,
                    prefix: new HarmonyMethod(RequireHook(nameof(BeforeCollection))) { priority = Priority.First },
                    postfix: new HarmonyMethod(RequireHook(nameof(AfterCollection))) { priority = Priority.Last });
                harmony.Patch(useFertilizer, prefix: new HarmonyMethod(RequireHook(nameof(BeforeTimeDecay))));
                // Until both patches are installed, all hooks are no-ops.
                Ready = true;
                Log.Message("[DBH Fertilizer Wear] Harvest wear hooks installed; original DBH fertilizer grid retained.");
            }
            catch (Exception e)
            {
                FailSafe(e);
            }
        }

        private static Type RequireType(string name) =>
            AccessTools.TypeByName(name) ?? throw new TypeLoadException(name);

        private static MethodInfo RequireMethod(Type type, string name, Type result, bool isStatic, params Type[] args)
        {
            var m = AccessTools.Method(type, name, args);
            if (m == null || m.ReturnType != result || m.IsStatic != isStatic)
                throw new MissingMethodException(type.FullName, name);
            return m;
        }

        private static MethodInfo RequireHook(string name) =>
            AccessTools.Method(typeof(WearPatches), name) ?? throw new MissingMethodException(name);

        private static void FailSafe(Exception e)
        {
            Ready = false;
            Log.Warning("[DBH Fertilizer Wear] Inactive; DBH time decay is restored. " + e);
        }

        // Called by DBH DoCellSteadyEffects. This method is the audited time-based
        // decay path only. No reflection, map scan, or allocations on this hot path.
        private static bool BeforeTimeDecay() => !Active;

        private readonly struct HarvestState
        {
            public readonly Map Map;
            public readonly IntVec3 Cell;
            public HarvestState(Map map, IntVec3 cell)
            {
                Map = map;
                Cell = cell;
            }
        }

        private static void BeforeCollection(Plant __instance, out HarvestState __state)
        {
            __state = default;
            if (!Active || __instance == null || !__instance.Spawned || !__instance.HarvestableNow)
                return;
            __state = new HarvestState(__instance.Map, __instance.Position);
        }

        private static void AfterCollection(HarvestState __state, bool __runOriginal)
        {
            if (!Active || !__runOriginal || __state.Map == null || !__state.Cell.InBounds(__state.Map))
                return;

            try
            {
                var hygiene = hygieneForMap.Invoke(null, new object[] { __state.Map });
                if (hygiene == null) return;
                var grid = getFertilizer.Invoke(hygiene, null);
                if (grid == null) return;
                var cell = __state.Cell;
                if ((float)gridValue.Invoke(grid, new object[] { cell }) <= 0f) return;
                var chance = FertilizerWearMod.Settings.WearChance;
                if (chance <= 0f || (chance < 1f && !Rand.Chance(chance))) return;

                // DBH's own expiry path calls SetAt(cell, 0, true, true, Terrain).
                // This removes fertilizer only; the terrain, irrigation, and plowing
                // remain under their original owners. DBH handles grid persistence.
                gridSet.Invoke(grid, new object[] { cell, 0f, true, true, terrainFlag });
            }
            catch (Exception e)
            {
                FailSafe(e);
            }
        }
    }
}
