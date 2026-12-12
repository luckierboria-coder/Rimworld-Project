using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    /// <summary>
    /// Repeats cell-to-cell patrol movement using the vanilla path follower.
    /// The route and its cursor live in the MapComponent, not in a Thing target.
    /// </summary>
    public sealed class JobDriver_Patrol : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            int routeId = job.count;
            this.FailOn(() =>
            {
                var component = MSFPatrolMapComponent.Get(pawn.Map);
                return component == null ||
                    !component.IsAssignmentActive(pawn, routeId, job.targetA.Cell);
            });

            Toil travel = Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            yield return travel;

            Toil arrive = ToilMaker.MakeToil("MFSF_PatrolArrive");
            arrive.defaultCompleteMode = ToilCompleteMode.Instant;
            arrive.initAction = () =>
                MSFPatrolMapComponent.Get(pawn.Map)?.MarkVisited(pawn, routeId, job.targetA.Cell);
            yield return arrive;

            Toil dwell = ToilMaker.MakeToil("MFSF_PatrolDwell");
            dwell.defaultCompleteMode = ToilCompleteMode.Delay;
            dwell.initAction = () =>
            {
                var component = MSFPatrolMapComponent.Get(pawn.Map);
                int configured = MedievalStealthMod.Config.PatrolDwellTicks;
                ticksLeftThisToil = component == null ? Mathf.Clamp(configured, 0, 3600) :
                    component.DwellTicksForNode(routeId, job.targetA.Cell, configured);
                pawn.pather.StopDead();
            };
            yield return dwell;

            Toil advance = ToilMaker.MakeToil("MFSF_PatrolAdvance");
            advance.defaultCompleteMode = ToilCompleteMode.Instant;
            advance.initAction = () =>
            {
                var component = MSFPatrolMapComponent.Get(pawn.Map);
                if (component == null ||
                    !component.TryPrepareNextNode(pawn, routeId, out IntVec3 next))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                job.targetA = next;
                JumpToToil(travel);
            };
            yield return advance;
        }
    }
}
