using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    /// <summary>
    /// Aim for the configured duration, then observe the selected cell
    /// indefinitely. The Pawn stands still and faces the target. Cancelling,
    /// moving/attacking (job replacement), downing, death, dropping the
    /// telescope or losing sight/manipulation ends the job and withdraws the
    /// telescope sight source through the finish action.
    /// </summary>
    public sealed class JobDriver_UseTelescope : JobDriver
    {
        private Mote telescopeMote;

        private IntVec3 TargetCell => job.targetA.Cell;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Map map = pawn.Map;
            int aimTicks = Mathf.Clamp(MedievalStealthMod.Config.TelescopeAimTicks, 1, 6000);
            this.FailOn(() => !TelescopeUtility.CanUseTelescope(pawn, MedievalStealthMod.Config));
            this.FailOn(() => !TargetCell.IsValid || pawn.Map == null || !TargetCell.InBounds(pawn.Map));
            this.FailOn(() => pawn.Faction != Faction.OfPlayer &&
                (pawn.Drafted || pawn.stances?.curStance is Stance_Busy));
            AddFinishAction(condition =>
            {
                TelescopeHandheldRenderer.Destroy(ref telescopeMote);
                if (map != null) MSFSightMapComponent.Get(map)?.WithdrawTelescope(pawn);
                // If the Pawn was working a lookout post, tell the lookout
                // component so it can resume the watch on its next tick.
                if (map != null && pawn != null && pawn.Spawned && pawn.Map == map &&
                    pawn.Position.GetEdifice(map) is Building_MSFLookout tower)
                    tower.TryGetComp<CompMSFLookout>()?.NotifyTelescopeFinished(pawn);
            });

            var aim = ToilMaker.MakeToil("MFSF_TelescopeAim");
            aim.defaultCompleteMode = ToilCompleteMode.Delay;
            aim.defaultDuration = aimTicks;
            aim.handlingFacing = true;
            aim.initAction = () =>
            {
                pawn.pather?.StopDead();
                TelescopeHandheldRenderer.Sync(pawn, ref telescopeMote, MedievalStealthMod.Config);
            };
            aim.tickAction = () =>
            {
                FaceTarget();
                TelescopeHandheldRenderer.Sync(pawn, ref telescopeMote, MedievalStealthMod.Config);
            };
            ToilEffects.WithProgressBar(aim, TargetIndex.None, () =>
                1f - Mathf.Clamp01(ticksLeftThisToil / (float)Mathf.Max(1, aimTicks)),
                false, -0.5f, true);
            yield return aim;

            var observe = ToilMaker.MakeToil("MFSF_TelescopeObserve");
            observe.defaultCompleteMode = ToilCompleteMode.Never;
            observe.handlingFacing = true;
            observe.initAction = () =>
            {
                pawn.pather?.StopDead();
                MSFSightMapComponent.Get(pawn.Map)?.NotifyTelescopeObserving(pawn, TargetCell);
                TelescopeHandheldRenderer.Sync(pawn, ref telescopeMote, MedievalStealthMod.Config);
            };
            observe.tickAction = () =>
            {
                FaceTarget();
                // O(1) re-notification keeps the source alive across transient
                // map resets (settings revision, map scope toggle, save load).
                MSFSightMapComponent.Get(pawn.Map)?.NotifyTelescopeObserving(pawn, TargetCell);
                TelescopeHandheldRenderer.Sync(pawn, ref telescopeMote, MedievalStealthMod.Config);
            };
            yield return observe;
        }

        private void FaceTarget()
        {
            IntVec3 target = TargetCell;
            if (target.IsValid && target != pawn.Position)
                pawn.rotationTracker?.FaceCell(target);
        }
    }
}
