using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Manual release work. Does not interrupt emergency VF disembark paths.
/// The animal stays in its existing native holder until the final toil.
/// </summary>
public sealed class JobDriver_UnhitchDraftAnimal : JobDriver
{
    private const int UnhitchTicks = 120;
    private bool committed;

    private Pawn Animal => job.GetTarget(TargetIndex.A).Pawn;
    private VehiclePawn Cart => job.GetTarget(TargetIndex.B).Pawn as VehiclePawn;
    private IntVec3 Approach => job.GetTarget(TargetIndex.C).Cell;

    private bool TryCurrent(out DraftHitchRequest request)
    {
        request = null;
        VehiclePawn cart = Cart;
        Pawn animal = Animal;
        if (pawn?.Map == null || cart == null || animal == null ||
            !cart.Spawned || cart.Map != pawn.Map ||
            cart.Faction != pawn.Faction || cart.vehiclePather.Moving ||
            cart.IsForbidden(pawn) || pawn.roping == null ||
            pawn.roping.IsRopingOthers)
            return false;

        var requests = pawn.Map.GetComponent<DraftHitchRequests>();
        return requests != null &&
            requests.TryGetUnhitch(cart, animal, job.count, out request);
    }

    private bool IsApproachValid()
    {
        if (Cart == null || pawn.Map == null || !Approach.IsValid ||
            !Approach.InBounds(pawn.Map) ||
            !Approach.WalkableBy(pawn.Map, pawn))
            return false;
        foreach (IntVec3 cell in Cart.SurroundingCells)
            if (cell == Approach) return true;
        return false;
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (!TryCurrent(out _) || !IsApproachValid()) return false;
        // Animal is held, not a spawned reservation target.
        return pawn.Reserve(Cart, job, errorOnFailed: errorOnFailed) &&
            pawn.Reserve(Approach, job, errorOnFailed: errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !committed && (!TryCurrent(out _) || !IsApproachValid()));
        yield return Toils_Goto.GotoCell(Approach, PathEndMode.OnCell);

        Toil work = Toils_General.Wait(UnhitchTicks, TargetIndex.B);
        work.FailOn(() => pawn.Position != Approach);
        yield return work;

        yield return Toils_General.Do(() =>
        {
            if (pawn.Position != Approach || !IsApproachValid() ||
                !TryCurrent(out DraftHitchRequest request))
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            var requests = pawn.Map.GetComponent<DraftHitchRequests>();
            if (!DraftRoleTransfer.TryUnhitch(request.Cart, request.Animal, request.RoleKey))
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }

            committed = true;
            requests.Cancel(request.Cart, request.Animal, request.Id);
        });
    }
}
