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
            this.FailOn(() => pawn.Drafted || Lookout?.AssignedTo(pawn) != true);
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            var watch = ToilMaker.MakeToil("MFSF_ManLookout");
            watch.defaultCompleteMode = ToilCompleteMode.Delay;
            watch.initAction = () =>
            {
                pawn.pather.StopDead();
                ticksLeftThisToil = Math.Clamp(MedievalStealthMod.Config.LookoutShiftTicks, 60, 60000);
            };
            yield return watch;
            var finish = ToilMaker.MakeToil("MFSF_ReleaseLookout");
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            finish.initAction = () => Lookout?.Release(pawn);
            yield return finish;
        }
    }
}
