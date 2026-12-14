using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Concrete job driver; no JobDef registration or active hook installation yet.
/// Do not ship until allocation, save/load, and transfer tests pass.
/// </summary>
public sealed class JobDriver_HitchDraftAnimal : JobDriver_HitchDraftAnimalBase
{
    protected override bool TryCommitHitch(VehiclePawn cart, Pawn animal, string roleKey)
    {
        return DraftRoleTransfer.TryHitch(cart, animal, roleKey);
    }
}
