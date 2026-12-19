using System;
using RimWorld;
using Verse;

namespace MedievalStealth
{
    public sealed class CompProperties_MSFWatchcrow : CompProperties
    {
        public CompProperties_MSFWatchcrow() { compClass = typeof(CompMSFWatchcrow); }
    }

    // Food is converted into a small saved nutrition reservoir, not an
    // animal Pawn or a secondary inventory/feeding simulation. Food selection
    // uses the vanilla storage settings/filter interfaces so the standard
    // Storage inspector tab (categories, search, allow/forbid, copy/paste)
    // drives each tower's accepted foods.
    public sealed class CompMSFWatchcrow : ThingComp, IStoreSettingsParent
    {
        private float stored;
        private int lastTick = -1;
        private bool registered;
        private Func<bool> operationalCallback;
        private StorageSettings settings;
        private static StorageSettings foodParentSettings;

        private MedievalStealthSettings Config => MedievalStealthMod.Config;
        internal bool Enabled => Config.Enabled && Config.ExperimentalWatchcrow &&
            parent.Spawned && parent.Faction != null;
        internal float Stored => CrowNutritionPolicy.Normalize(stored, Config.WatchcrowCapacity);
        internal bool NeedsSupply => Enabled &&
            CrowNutritionPolicy.NeedsSupply(stored, Config.WatchcrowCapacity, Config.WatchcrowRefillThreshold);
        private bool Operational() => Enabled && Stored > 0f;

        // IStoreSettingsParent: lets the vanilla Storage tab discover this comp
        // on the watchcrow tower through ThingWithComps.AllComps.
        public bool StorageTabVisible => parent != null && parent.Spawned &&
            parent.Faction == Faction.OfPlayer && Enabled;

        public StorageSettings GetStoreSettings()
        {
            EnsureSettings();
            return settings;
        }

        public StorageSettings GetParentStoreSettings() => FoodParentSettings();

        public void Notify_SettingsChanged()
        {
            // No slot group to notify; in-flight refill jobs re-check the filter
            // in AcceptCarriedFood and the vanilla scanner re-evaluates supply.
        }

        // Shared upper bound: only nutrition-giving, non-drug, non-corpse food
        // can ever be accepted, which also roots the vanilla filter tree at Foods.
        private static StorageSettings FoodParentSettings()
        {
            if (foodParentSettings != null) return foodParentSettings;
            var parentSettings = new StorageSettings();
            parentSettings.filter.SetDisallowAll(null, null);
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefs)
                if (IsWatchcrowFood(def)) parentSettings.filter.SetAllow(def, true);
            foodParentSettings = parentSettings;
            return foodParentSettings;
        }

        private void EnsureSettings()
        {
            if (settings != null) return;
            settings = new StorageSettings(this);
            ResetFilterToDefaults(settings.filter);
        }

        // New towers start with the global default categories (plants and meat
        // on, meals off); the vanilla filter remains fully editable per tower.
        private static void ResetFilterToDefaults(ThingFilter filter)
        {
            filter.SetDisallowAll(null, null);
            var config = MedievalStealthMod.Config;
            bool allowPlants = config == null || config.WatchcrowAllowPlants;
            bool allowMeat = config == null || config.WatchcrowAllowMeat;
            bool allowMeals = config != null && config.WatchcrowAllowMeals;
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefs)
            {
                if (!IsWatchcrowFood(def)) continue;
                FoodTypeFlags type = def.ingestible.foodType;
                bool allowed =
                    (allowPlants && (type & (FoodTypeFlags.VegetableOrFruit | FoodTypeFlags.Seed)) != 0) ||
                    (allowMeat && (type & FoodTypeFlags.Meat) != 0) ||
                    (allowMeals && (type & FoodTypeFlags.Meal) != 0);
                if (allowed) filter.SetAllow(def, true);
            }
        }

        internal static bool IsWatchcrowFood(ThingDef def)
        {
            if (def?.ingestible == null || !def.IsNutritionGivingIngestible) return false;
            if (def.ingestible.drugCategory != DrugCategory.None) return false;
            if (def.thingClass != null && typeof(Corpse).IsAssignableFrom(def.thingClass)) return false;
            return true;
        }

        internal bool AllowsFoodDef(ThingDef def)
        {
            if (!IsWatchcrowFood(def)) return false;
            EnsureSettings();
            return settings.AllowedToAccept(def);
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
            EnsureSettings();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsureSettings();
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
            if (Scribe.mode == LoadSaveMode.Saving) EnsureSettings();
            Scribe_Values.Look(ref stored, "MFSF_crowNutrition", 0f);
            Scribe_Deep.Look(ref settings, "MFSF_crowStorageSettings", this);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureSettings();
                stored = Stored;
                lastTick = -1;
                registered = false;
            }
        }

        public override string CompInspectStringExtra()
        {
            string status = (!Enabled ? "MFSF_CrowDisabled" : Operational() ?
                "MFSF_CrowActive" : "MFSF_CrowEmpty").Translate();
            return status + "\n" + "MFSF_CrowNutritionStatus".Translate(Stored.ToString("0.00"),
                CrowNutritionPolicy.Capacity(Config.WatchcrowCapacity).ToString("0.00"));
        }
    }
}
