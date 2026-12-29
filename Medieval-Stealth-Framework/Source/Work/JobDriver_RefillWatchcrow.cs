using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    public sealed class JobDriver_RefillWatchcrow : JobDriver
    {
        private CompMSFWatchcrow Tower => job.targetA.Thing?.TryGetComp<CompMSFWatchcrow>();
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed) &&
                pawn.Reserve(job.targetB, job, 1, job.count, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => Tower?.Enabled != true || pawn.Drafted ||
                job.targetA.Thing == null || job.targetA.Thing.Faction != pawn.Faction);
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B, false, false, false);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var feed = ToilMaker.MakeToil("MFSF_RefillWatchcrow");
            feed.defaultCompleteMode = ToilCompleteMode.Instant;
            feed.initAction = () =>
            {
                if (Tower?.AcceptCarriedFood(pawn) != true) EndJobWith(JobCondition.Incompletable);
            };
            yield return feed;
        }
    }
}
