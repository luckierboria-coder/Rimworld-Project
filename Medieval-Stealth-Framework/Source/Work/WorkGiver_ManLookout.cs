using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    // Vanilla work selection and building lister; no side effects during
    // candidate checks, no custom scheduling of Pawn jobs.
    public sealed class WorkGiver_ManLookout : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(MSFDefOf.MFSF_LookoutPost);
        public override PathEndMode PathEndMode => PathEndMode.OnCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
            !MedievalStealthMod.Config.Enabled || !MedievalStealthMod.Config.ExperimentalLookout ||
            !MedievalStealthMod.Config.LookoutAutoStaffing || pawn == null ||
            !pawn.Spawned || pawn.Drafted || pawn.Dead || pawn.Downed || pawn.InMentalState ||
            !pawn.IsColonistPlayerControlled;

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (ShouldSkip(pawn, forced) || t == null || t.Faction != pawn.Faction || t.IsForbidden(pawn))
                return false;
            return t.TryGetComp<CompMSFLookout>()?.CanAutoAssign(pawn) == true &&
                pawn.CanReserve(t, 1, -1, null, forced) &&
                pawn.CanReach(t.Position, PathEndMode.OnCell, Danger.Some);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) =>
            HasJobOnThing(pawn, t, forced) ? t.TryGetComp<CompMSFLookout>()?.MakeWatchJob(true) : null;
    }
}
