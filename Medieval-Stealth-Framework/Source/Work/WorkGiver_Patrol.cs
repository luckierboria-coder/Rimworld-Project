using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    // Work tab is the primary patrol controller. Only one next waypoint is
    // offered per Pawn; the scanner does not enumerate the whole map per tick.
    public sealed class WorkGiver_Patrol : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest =>
            MSFDefOf.MFSF_PatrolMarker == null
                ? ThingRequest.ForGroup(ThingRequestGroup.Nothing)
                : ThingRequest.ForDef(MSFDefOf.MFSF_PatrolMarker);

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (!MedievalStealthMod.Config.Enabled ||
                !MedievalStealthMod.Config.WorkPatrolEnabled ||
                pawn == null || pawn.Dead || pawn.Downed || pawn.Drafted ||
                !pawn.IsColonistPlayerControlled || pawn.Map == null)
                yield break;
            var component = MSFPatrolMapComponent.Get(pawn.Map);
            Thing waypoint = component?.NextWaypoint(pawn);
            if (waypoint != null) yield return waypoint;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!MedievalStealthMod.Config.Enabled || !MedievalStealthMod.Config.WorkPatrolEnabled ||
                pawn == null || !pawn.IsColonistPlayerControlled || pawn.Drafted ||
                t == null || !t.Spawned || t.Map != pawn.Map || t.IsForbidden(pawn))
                return false;
            return pawn.CanReach(t, PathEndMode.Touch, Danger.Some);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return new Job(MSFDefOf.MFSF_Patrol, t);
        }
    }
}
