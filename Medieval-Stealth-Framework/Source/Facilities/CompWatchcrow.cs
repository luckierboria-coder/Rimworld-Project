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
        private MedievalStealthSettings Config => MedievalStealthMod.Config;
        internal bool Enabled => Config.Enabled && Config.ExperimentalWatchcrow &&
            parent.Spawned && parent.Faction != null;
        internal float Stored => CrowNutritionPolicy.Normalize(stored, Config.WatchcrowCapacity);
        internal bool NeedsSupply => Enabled &&
            CrowNutritionPolicy.NeedsSupply(stored, Config.WatchcrowCapacity, Config.WatchcrowRefillThreshold);
        private bool Operational() => Enabled && Stored > 0f;

        internal float NutritionOf(Thing food)
        {
            if (food?.def?.ingestible == null || !food.def.IsNutritionGivingIngestible ||
                food is Corpse || food.def.ingestible.drugCategory != DrugCategory.None)
                return 0f;
            var type = food.def.ingestible.foodType;
            bool allowed =
                (Config.WatchcrowAllowPlants && (type & (FoodTypeFlags.VegetableOrFruit | FoodTypeFlags.Seed)) != 0) ||
                (Config.WatchcrowAllowMeat && (type & FoodTypeFlags.Meat) != 0) ||
                (Config.WatchcrowAllowMeals && (type & FoodTypeFlags.Meal) != 0);
            if (!allowed) return 0f;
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
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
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
