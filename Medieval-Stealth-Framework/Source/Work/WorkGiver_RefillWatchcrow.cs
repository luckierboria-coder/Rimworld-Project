using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    // Uses the vanilla Hauling work type, per-building scanner, item lister,
    // closest reachable item search, and reservation system.
    public sealed class WorkGiver_RefillWatchcrow : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(MSFDefOf.MFSF_WatchcrowTower);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
            !MedievalStealthMod.Config.Enabled || !MedievalStealthMod.Config.ExperimentalWatchcrow ||
            pawn == null || pawn.Drafted || pawn.Map == null || !pawn.IsColonistPlayerControlled;

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
            TryFindFood(pawn, t, forced, out _, out _);

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!TryFindFood(pawn, t, forced, out Thing food, out int amount)) return null;
            var job = JobMaker.MakeJob(MSFDefOf.MFSF_RefillWatchcrow, t, food);
            job.count = amount;
            return job;
        }

        private bool TryFindFood(Pawn pawn, Thing t, bool forced, out Thing food, out int amount)
        {
            food = null; amount = 0;
            if (ShouldSkip(pawn, forced) || t == null || t.Faction != pawn.Faction ||
                t.IsForbidden(pawn) || !pawn.CanReserveAndReach(t, PathEndMode.Touch, Danger.Some, 1, -1, null, forced))
                return false;
            var comp = t.TryGetComp<CompMSFWatchcrow>();
            if (comp?.NeedsSupply != true) return false;
            // Vanilla lister + reachable search, no custom map-wide thing scan.
            food = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map,
                ThingRequest.ForGroup(ThingRequestGroup.FoodSource), PathEndMode.ClosestTouch,
                TraverseParms.For(pawn, Danger.Some), 9999f,
                item => item.Spawned && !(item is Plant) && !item.IsForbidden(pawn) && comp.Needed(item) > 0 &&
                    pawn.CanReserve(item, 1, 1, null, forced));
            if (food == null) return false;
            amount = comp.Needed(food);
            return amount > 0;
        }
    }
}
