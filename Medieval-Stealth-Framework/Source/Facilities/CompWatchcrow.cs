using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    public sealed class CompProperties_MSFWatchcrow : CompProperties
    {
        public CompProperties_MSFWatchcrow() { compClass = typeof(CompMSFWatchcrow); }
    }

    // Food is converted into a small saved nutrition reservoir, not an
    // animal Pawn or a secondary inventory/feeding simulation.
    public sealed class CompMSFWatchcrow : ThingComp
    {
        private float stored;
        private int lastTick = -1;
        private bool registered;
        private Func<bool> operationalCallback;

        // Per-tower food filter. Category flags default from the global
        // settings when a tower is created; explicit per-def overrides let the
        // player allow or forbid individual foods in the tower's food list.
        private bool allowPlants = true, allowMeat = true, allowMeals = false;
        private bool foodFilterInitialized;
        private List<string> allowedFoods = new List<string>();
        private List<string> forbiddenFoods = new List<string>();
        private HashSet<string> allowedFoodSet;
        private HashSet<string> forbiddenFoodSet;

        private MedievalStealthSettings Config => MedievalStealthMod.Config;
        internal bool Enabled => Config.Enabled && Config.ExperimentalWatchcrow &&
            parent.Spawned && parent.Faction != null;
        internal float Stored => CrowNutritionPolicy.Normalize(stored, Config.WatchcrowCapacity);
        internal bool NeedsSupply => Enabled &&
            CrowNutritionPolicy.NeedsSupply(stored, Config.WatchcrowCapacity, Config.WatchcrowRefillThreshold);
        private bool Operational() => Enabled && Stored > 0f;

        internal CrowFoodCategories FoodCategories
        {
            get
            {
                InitializeFoodFilter();
                return CrowFoodPolicy.FromFlags(allowPlants, allowMeat, allowMeals);
            }
        }

        internal int CustomAllowedCount
        {
            get { EnsureFoodSets(); return allowedFoodSet.Count; }
        }

        internal int CustomForbiddenCount
        {
            get { EnsureFoodSets(); return forbiddenFoodSet.Count; }
        }

        private void InitializeFoodFilter()
        {
            if (foodFilterInitialized) return;
            var config = MedievalStealthMod.Config;
            allowPlants = config == null || config.WatchcrowAllowPlants;
            allowMeat = config == null || config.WatchcrowAllowMeat;
            allowMeals = config != null && config.WatchcrowAllowMeals;
            foodFilterInitialized = true;
        }

        private void EnsureFoodSets()
        {
            if (allowedFoodSet == null)
            {
                allowedFoodSet = new HashSet<string>(StringComparer.Ordinal);
                if (allowedFoods != null)
                    for (int i = 0; i < allowedFoods.Count; i++)
                    {
                        string name = allowedFoods[i];
                        if (!string.IsNullOrEmpty(name)) allowedFoodSet.Add(name);
                    }
            }
            if (forbiddenFoodSet == null)
            {
                forbiddenFoodSet = new HashSet<string>(StringComparer.Ordinal);
                if (forbiddenFoods != null)
                    for (int i = 0; i < forbiddenFoods.Count; i++)
                    {
                        string name = forbiddenFoods[i];
                        if (!string.IsNullOrEmpty(name)) forbiddenFoodSet.Add(name);
                    }
            }
        }

        private void SyncFoodLists()
        {
            allowedFoods.Clear();
            allowedFoods.AddRange(allowedFoodSet);
            allowedFoods.Sort(StringComparer.Ordinal);
            forbiddenFoods.Clear();
            forbiddenFoods.AddRange(forbiddenFoodSet);
            forbiddenFoods.Sort(StringComparer.Ordinal);
        }

        internal void SetFoodCategory(CrowFoodCategories flag, bool enabled)
        {
            InitializeFoodFilter();
            if (CrowFoodPolicy.HasCategory(flag, CrowFoodCategories.Plants)) allowPlants = enabled;
            if (CrowFoodPolicy.HasCategory(flag, CrowFoodCategories.Meat)) allowMeat = enabled;
            if (CrowFoodPolicy.HasCategory(flag, CrowFoodCategories.Meals)) allowMeals = enabled;
        }

        internal CrowFoodOverride FoodOverrideOf(string defName)
        {
            InitializeFoodFilter();
            EnsureFoodSets();
            return CrowFoodPolicy.StateOf(defName, allowedFoodSet, forbiddenFoodSet);
        }

        internal void SetFoodOverride(string defName, CrowFoodOverride state)
        {
            if (string.IsNullOrEmpty(defName)) return;
            InitializeFoodFilter();
            EnsureFoodSets();
            allowedFoodSet.Remove(defName);
            forbiddenFoodSet.Remove(defName);
            if (state == CrowFoodOverride.Allowed) allowedFoodSet.Add(defName);
            else if (state == CrowFoodOverride.Forbidden) forbiddenFoodSet.Add(defName);
            SyncFoodLists();
        }

        internal void CycleFoodOverride(string defName) =>
            SetFoodOverride(defName, CrowFoodPolicy.Next(FoodOverrideOf(defName)));

        internal void ApplyFoodOverrides(List<ThingDef> defs, CrowFoodOverride state)
        {
            if (defs == null) return;
            InitializeFoodFilter();
            EnsureFoodSets();
            for (int i = 0; i < defs.Count; i++)
            {
                string defName = defs[i]?.defName;
                if (string.IsNullOrEmpty(defName)) continue;
                allowedFoodSet.Remove(defName);
                forbiddenFoodSet.Remove(defName);
                if (state == CrowFoodOverride.Allowed) allowedFoodSet.Add(defName);
                else if (state == CrowFoodOverride.Forbidden) forbiddenFoodSet.Add(defName);
            }
            SyncFoodLists();
        }

        internal void ClearFoodOverrides()
        {
            InitializeFoodFilter();
            EnsureFoodSets();
            allowedFoodSet.Clear();
            forbiddenFoodSet.Clear();
            SyncFoodLists();
        }

        internal void ResetFoodFilterToDefaults()
        {
            var config = MedievalStealthMod.Config;
            allowPlants = config == null || config.WatchcrowAllowPlants;
            allowMeat = config == null || config.WatchcrowAllowMeat;
            allowMeals = config != null && config.WatchcrowAllowMeals;
            foodFilterInitialized = true;
            EnsureFoodSets();
            allowedFoodSet.Clear();
            forbiddenFoodSet.Clear();
            SyncFoodLists();
        }

        internal static CrowFoodCategories FoodCategoriesOf(FoodTypeFlags type)
        {
            CrowFoodCategories categories = CrowFoodCategories.None;
            if ((type & (FoodTypeFlags.VegetableOrFruit | FoodTypeFlags.Seed)) != 0)
                categories |= CrowFoodCategories.Plants;
            if ((type & FoodTypeFlags.Meat) != 0) categories |= CrowFoodCategories.Meat;
            if ((type & FoodTypeFlags.Meal) != 0) categories |= CrowFoodCategories.Meals;
            return categories;
        }

        internal bool AllowsFoodDef(ThingDef def)
        {
            if (def?.ingestible == null || !def.IsNutritionGivingIngestible ||
                def.ingestible.drugCategory != DrugCategory.None) return false;
            if (def.thingClass != null && typeof(Corpse).IsAssignableFrom(def.thingClass)) return false;
            InitializeFoodFilter();
            EnsureFoodSets();
            return CrowFoodPolicy.Allows(FoodCategories, allowedFoodSet, forbiddenFoodSet,
                def.defName, FoodCategoriesOf(def.ingestible.foodType));
        }

        internal float NutritionOf(Thing food)
        {
            if (food?.def == null || food is Corpse || !AllowsFoodDef(food.def)) return 0f;
            float nutrition = food.GetStatValue(StatDefOf.Nutrition);
            return float.IsFinite(nutrition) && nutrition > 0f ? nutrition : 0f;
        }

        internal int Needed(Thing food) => CrowNutritionPolicy.ItemsNeeded(stored, Config.WatchcrowCapacity,
            NutritionOf(food), food?.stackCount ?? 0);

        private void Withdraw(Map map)
        {
            if (!registered) return;
            MSFSightMapComponent.Get(map)?.WithdrawFacility(parent);
            registered = false;
        }

        // Called only after vanilla hauling has acquired the stack. Recheck
        // food, capacity and faction before destroying any carried items.
        internal bool AcceptCarriedFood(Pawn pawn)
        {
            if (!Enabled || pawn == null || pawn.Map != parent.Map || pawn.Faction != parent.Faction ||
                !pawn.Position.AdjacentTo8WayOrInside(parent.Position)) return false;
            Thing carried = pawn.carryTracker?.CarriedThing;
            float nutrition = NutritionOf(carried);
            int amount = Needed(carried);
            if (amount <= 0 || nutrition <= 0f) return false;
            Thing consumed = carried.SplitOff(amount);
            consumed.Destroy(DestroyMode.Vanish);
            stored = CrowNutritionPolicy.Add(stored, Config.WatchcrowCapacity, nutrition, amount);
            return true;
        }

        public override void PostPostMake()
        {
            base.PostPostMake();
            InitializeFoodFilter();
            EnsureFoodSets();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            InitializeFoodFilter();
            EnsureFoodSets();
        }

        public override void CompTick()
        {
            base.CompTick();
            int now = Find.TickManager.TicksGame;
            int elapsed = lastTick < 0 ? 0 : (int)Math.Clamp((long)now - lastTick, 0, 60000);
            lastTick = now;
            if (!Enabled) { Withdraw(parent.Map); return; }
            // O(1) depletion; no new Pawn, no storage scan.
            stored = CrowNutritionPolicy.Consume(stored, Config.WatchcrowCapacity,
                Config.WatchcrowDailyNutrition, elapsed);
            if (!Operational()) { Withdraw(parent.Map); return; }
            if (!parent.IsHashIntervalTick(30)) return;
            operationalCallback ??= Operational;
            registered = MSFSightMapComponent.Get(parent.Map)?.RegisterSensingFacility(parent,
                Config.WatchcrowRadius, Config.WatchcrowPenetrateWalls, Config.WatchcrowEfficiency,
                operationalCallback, Config.WatchcrowAlarmEnabled, Config.WatchcrowAlarmCooldownTicks) == true;
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            MSFSightMapComponent.Get(map)?.WithdrawFacility(parent);
            registered = false;
            lastTick = -1;
            base.PostDeSpawn(map, mode);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref stored, "MFSF_crowNutrition", 0f);
            var config = MedievalStealthMod.Config;
            bool defaultPlants = config == null || config.WatchcrowAllowPlants;
            bool defaultMeat = config == null || config.WatchcrowAllowMeat;
            bool defaultMeals = config != null && config.WatchcrowAllowMeals;
            Scribe_Values.Look(ref allowPlants, "MFSF_crowAllowPlants", defaultPlants);
            Scribe_Values.Look(ref allowMeat, "MFSF_crowAllowMeat", defaultMeat);
            Scribe_Values.Look(ref allowMeals, "MFSF_crowAllowMeals", defaultMeals);
            Scribe_Collections.Look(ref allowedFoods, "MFSF_crowAllowedFoods", LookMode.Value);
            Scribe_Collections.Look(ref forbiddenFoods, "MFSF_crowForbiddenFoods", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                allowedFoods ??= new List<string>();
                forbiddenFoods ??= new List<string>();
                CrowFoodPolicy.NormalizeLists(allowedFoods, forbiddenFoods);
                allowedFoodSet = null;
                forbiddenFoodSet = null;
                foodFilterInitialized = true;
                stored = Stored;
                lastTick = -1;
                registered = false;
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
            if (!Enabled || parent.Faction != Faction.OfPlayer) yield break;
            yield return new Command_Action
            {
                defaultLabel = "MFSF_CrowFoodSettings".Translate(),
                defaultDesc = "MFSF_CrowFoodSettingsDesc".Translate(),
                icon = TexCommand.GatherSpotActive,
                action = () => Find.WindowStack.Add(new Dialog_MSFCrowFoodSettings(this))
            };
        }

        public override string CompInspectStringExtra()
        {
            string status = (!Enabled ? "MFSF_CrowDisabled" : Operational() ?
                "MFSF_CrowActive" : "MFSF_CrowEmpty").Translate();
            return status + "\n" + "MFSF_CrowNutritionStatus".Translate(Stored.ToString("0.00"),
                CrowNutritionPolicy.Capacity(Config.WatchcrowCapacity).ToString("0.00")) + "\n" +
                "MFSF_CrowFoodFilterStatus".Translate(FoodCategorySummary(), CustomAllowedCount, CustomForbiddenCount);
        }

        private string FoodCategorySummary()
        {
            InitializeFoodFilter();
            string summary = string.Empty;
            if (allowPlants) summary = AppendCategory(summary, "MFSF_CrowCategoryPlants".Translate());
            if (allowMeat) summary = AppendCategory(summary, "MFSF_CrowCategoryMeat".Translate());
            if (allowMeals) summary = AppendCategory(summary, "MFSF_CrowCategoryMeals".Translate());
            return summary.Length == 0 ? "MFSF_CrowCategoryNone".Translate() : summary;
        }

        private static string AppendCategory(string current, string next) =>
            current.Length == 0 ? next : current + " / " + next;
    }
}
