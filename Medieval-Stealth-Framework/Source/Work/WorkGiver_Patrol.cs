using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    /// <summary>
    /// Non-scan patrol work: only Pawns with explicit route assignments are
    /// considered. No ThingRequest, map-wide Thing scan or waypoint building.
    /// </summary>
    public sealed class WorkGiver_Patrol : WorkGiver
    {
        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (!MedievalStealthMod.Config.Enabled ||
                !MedievalStealthMod.Config.WorkPatrolEnabled ||
                pawn == null || pawn.Dead || pawn.Downed || pawn.Drafted ||
                !pawn.IsColonistPlayerControlled || pawn.Map == null)
                return true;
            return MSFPatrolMapComponent.Get(pawn.Map)?.HasAssignedRoutes(pawn) != true;
        }

        public override Job NonScanJob(Pawn pawn)
        {
            if (ShouldSkip(pawn)) return null;
            var component = MSFPatrolMapComponent.Get(pawn.Map);
            if (component == null ||
                !component.TrySelectPatrolNode(pawn, out int routeId, out IntVec3 cell))
                return null;

            Job job = JobMaker.MakeJob(MSFDefOf.MFSF_Patrol, cell);
            job.count = routeId;
            job.expiryInterval = 2500;
            job.checkOverrideOnExpire = true;
            job.locomotionUrgency = LocomotionUrgency.Walk;
            return job;
        }
    }
}
