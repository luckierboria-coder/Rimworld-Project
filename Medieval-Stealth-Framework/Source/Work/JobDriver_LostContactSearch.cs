using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    // A finite sequence of cell destinations; never stores or follows a Pawn target.
    public sealed class JobDriver_LostContactSearch : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => MSFSightMapComponent.Get(pawn.Map)?.IsLostContactSearchActive(pawn, job.count) != true);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            yield return Observe();
            if (job.targetB.IsValid)
            {
                yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
                yield return Observe();
            }
            var finish = ToilMaker.MakeToil("MFSF_SearchFinish");
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            finish.initAction = () => MSFSightMapComponent.Get(pawn.Map)?.FinishLostContactSearch(pawn, job.count);
            yield return finish;
        }

        private Toil Observe()
        {
            var toil = ToilMaker.MakeToil("MFSF_SearchObserve");
            toil.defaultCompleteMode = ToilCompleteMode.Delay;
            toil.initAction = () =>
            {
                ticksLeftThisToil = System.Math.Clamp(MedievalStealthMod.Config.LostContactDwellTicks, 1, 600);
                pawn.pather.StopDead();
            };
            return toil;
        }

    }
}
