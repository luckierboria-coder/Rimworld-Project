using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    public sealed class JobDriver_Patrol : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            var wait = new Toil
            {
                defaultCompleteMode = ToilCompleteMode.Delay,
                defaultDuration = Mathf.Clamp(MedievalStealthMod.Config.PatrolDwellTicks, 0, 3600)
            };
            yield return wait;

            var record = new Toil
            {
                defaultCompleteMode = ToilCompleteMode.Instant,
                initAction = () => MSFPatrolMapComponent.Get(pawn.Map)?.MarkVisited(pawn, TargetThingA)
            };
            yield return record;
        }
    }
}
