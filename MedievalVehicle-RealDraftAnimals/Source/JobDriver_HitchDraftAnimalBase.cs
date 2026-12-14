using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Physical hitch job sequence. Deliberately abstract until the native VF
/// transfer adapter has passed the ownership/boarding audit. No JobDef yet.
/// </summary>
public abstract class JobDriver_HitchDraftAnimalBase : JobDriver
{
    private const int ArrivalTimeoutTicks = 300;
    private const int HitchTicks = 180;
    private bool committed;

    private Pawn Animal => job.GetTarget(TargetIndex.A).Pawn;
    private VehiclePawn Cart => job.GetTarget(TargetIndex.B).Pawn as VehiclePawn;
    private IntVec3 Approach => job.GetTarget(TargetIndex.C).Cell;

    private bool TryCurrent(out DraftHitchRequest request)
    {
        request = null;
        VehiclePawn cart = Cart;
        Pawn animal = Animal;
        if (pawn?.Map == null || pawn.roping == null ||
            cart == null || animal == null || !cart.Spawned || !animal.Spawned ||
            cart.Map != pawn.Map || animal.Map != pawn.Map ||
            cart.Faction != pawn.Faction || cart.vehiclePather.Moving ||
            cart.IsForbidden(pawn) || animal.IsForbidden(pawn) ||
            animal.roping == null ||
            !WorkGiver_HitchDraftAnimal.CanLeadOnly(pawn, animal))
            return false;
        if (animal.roping.RopedByPawn != null && animal.roping.RopedByPawn != pawn)
            return false;
        var requests = pawn.Map.GetComponent<DraftHitchRequests>();
        return requests != null && requests.TryGet(cart, animal, job.count, out request);
    }

    private bool IsApproachValid()
    {
        if (Cart == null || pawn.Map == null || !Approach.IsValid ||
            !Approach.InBounds(pawn.Map) ||
            !Approach.WalkableBy(pawn.Map, pawn) ||
            !Approach.WalkableBy(pawn.Map, Animal))
            return false;
        foreach (IntVec3 cell in Cart.SurroundingCells)
            if (cell == Approach) return true;
        return false;
    }

    // Actual reservations, independent of the WorkGiver's preview.
    // One worker per cart at a time; the other slot remains pending.
    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (!TryCurrent(out _) || !IsApproachValid()) return false;
        return pawn.Reserve(Cart, job, errorOnFailed: errorOnFailed) &&
            pawn.Reserve(Animal, job, errorOnFailed: errorOnFailed) &&
            pawn.Reserve(Approach, job, errorOnFailed: errorOnFailed);
    }

    private bool IsLedByWorker() =>
        Animal?.roping?.RopedByPawn == pawn;

    private bool HasArrived() =>
        TryCurrent(out _) && IsLedByWorker() && IsApproachValid() &&
        pawn.Position == Approach &&
        Animal.Position.InHorDistOf(Approach, 2);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Never release unrelated ropes. Job failure leaves intent pending;
        // cancelling the intent separately invalidates this job's token.
        AddFinishAction(() =>
        {
            if (IsLedByWorker()) pawn.roping.DropRope(Animal);
            locomotionUrgencySameAs = null;
        });

        this.FailOn(() => !committed && !TryCurrent(out _));

        Toil lead = Toils_Goto.GotoCell(Approach, PathEndMode.OnCell);
        lead.AddPreInitAction(() => locomotionUrgencySameAs = Animal);
        lead.AddFinishAction(() => locomotionUrgencySameAs = null);
        lead.FailOn(() => !IsLedByWorker());

        // Resume existing rope if present; otherwise physically approach and
        // attach via the same vanilla toils used by VF's upstream rope driver.
        yield return Toils_Jump.JumpIf(lead, IsLedByWorker);
        yield return Toils_Rope.GotoRopeAttachmentInteractionCell(TargetIndex.A);
        yield return Toils_Rope.RopePawn(TargetIndex.A);
        yield return lead;

        // The ropee can lag behind the handler. Give it time to arrive;
        // never teleport it and never allow timeout to count as arrival.
        Toil waitForAnimal = Toils_General.Wait(ArrivalTimeoutTicks, TargetIndex.A);
        waitForAnimal.FailOn(() => !IsLedByWorker() || !IsApproachValid() ||
            pawn.Position != Approach);
        waitForAnimal.AddPreTickAction(() =>
        {
            if (HasArrived()) ReadyForNextToil();
        });
        yield return waitForAnimal;

        yield return Toils_General.Do(() =>
        {
            if (!HasArrived()) EndJobWith(JobCondition.Incompletable);
        });

        // Remain next to the cart and keep the animal nearby for the entire
        // timed hitch operation. Cancellation, motion, lost rope or invalid
        // health abort before any ownership transfer.
        Toil hitch = Toils_General.Wait(HitchTicks, TargetIndex.B);
        hitch.FailOn(() => !HasArrived());
        yield return hitch;

        yield return Toils_General.Do(() =>
        {
            if (!HasArrived() || !TryCurrent(out DraftHitchRequest request))
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            var requests = pawn.Map.GetComponent<DraftHitchRequests>();
            // No dangling rope reference when the animal enters the VF holder.
            pawn.roping.DropRope(Animal);
            if (!TryCommitHitch(request.Cart, request.Animal, request.RoleKey))
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            committed = true;
            requests.Cancel(request.Cart, request.Animal, request.Id);
        });
    }

    /// <summary>
    /// M2 adapter contract: same pawn, exact role; return true only after
    /// checking actual holder ownership and VF caches. On false preserve
    /// the animal's map presence or valid owner; never destroy/duplicate it.
    /// Called once from the last toil after physical arrival and timed work.
    /// </summary>
    protected abstract bool TryCommitHitch(VehiclePawn cart, Pawn animal, string roleKey);
}
