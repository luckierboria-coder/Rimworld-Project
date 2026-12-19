using System;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    public sealed class JobDriver_ManLookout : JobDriver
    {
        private CompMSFLookout Lookout => job.targetA.Thing?.TryGetComp<CompMSFLookout>();
        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            bool automatic = job.count == 1;
            this.FailOn(() => pawn.Drafted || Lookout?.Enabled != true ||
                (automatic && Lookout?.AutoStaffingAllowed != true));
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            var claim = ToilMaker.MakeToil("MFSF_ClaimLookout");
            claim.defaultCompleteMode = ToilCompleteMode.Instant;
            claim.initAction = () =>
            {
                if (Lookout?.TryClaimWork(pawn, automatic) != true) EndJobWith(JobCondition.Incompletable);
            };
            yield return claim;
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell)
                .FailOn(() => Lookout?.AssignedTo(pawn) != true);
            var watch = ToilMaker.MakeToil("MFSF_ManLookout");
            watch.defaultCompleteMode = ToilCompleteMode.Delay;
            watch.initAction = () =>
            {
                pawn.pather.StopDead();
                ticksLeftThisToil = Math.Clamp(MedievalStealthMod.Config.LookoutShiftTicks, 60, 60000);
            };
            yield return watch.FailOn(() => Lookout?.AssignedTo(pawn) != true);
            var finish = ToilMaker.MakeToil("MFSF_ReleaseLookout");
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            finish.initAction = () =>
            {
                // Never release the post when the driver is being torn down
                // because a telescope job took over the Pawn.
                if (Lookout != null && pawn.CurJob?.def != MSFDefOf.MFSF_UseTelescope)
                    Lookout.Release(pawn);
            };
            yield return finish;
        }
    }
}
