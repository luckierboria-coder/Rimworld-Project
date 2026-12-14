using System;
using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Main-thread map hitch transaction. VF is the only holder and ticker.
/// No additional ThingOwner, no manual world pawn registration.
/// Requires the scoped hooks to be installed before this is exposed to jobs.
/// </summary>
internal static class DraftRoleTransfer
{
    [ThreadStatic] private static VehicleRoleHandler authorizedRole;
    [ThreadStatic] private static Pawn authorizedAnimal;

    internal static bool IsHeldBy(VehicleRoleHandler role, Pawn animal)
    {
        return role != null && animal != null &&
            ReferenceEquals(animal.holdingOwner, role.thingOwner) &&
            role.thingOwner.Contains(animal);
    }

    internal static bool IsAuthorized(VehicleRoleHandler role, Pawn animal) =>
        ReferenceEquals(authorizedRole, role) &&
        ReferenceEquals(authorizedAnimal, animal) &&
        authorizedRole != null && authorizedAnimal != null;

    internal static bool TryHitch(VehiclePawn cart, Pawn animal, string roleKey)
    {
        if (!DraftRolePolicy.IsTargetCart(cart) || authorizedRole != null ||
            cart == null || !cart.Spawned || cart.vehiclePather.Moving ||
            animal == null || animal.holdingOwner != null ||
            animal.roping == null || animal.roping.RopedByPawn != null)
            return false;

        VehicleRoleHandler role = cart.GetHandler(roleKey);
        if (!DraftRolePolicy.IsMapCandidate(role, animal)) return false;

        Map map = animal.Map;
        IntVec3 origin = animal.Position;
        Rot4 rotation = animal.Rotation;
        Exception failure = null;
        bool accepted = false;
        authorizedRole = role;
        authorizedAnimal = animal;
        try
        {
            accepted = cart.TryAddPawn(animal, role);
        }
        catch (Exception ex)
        {
            failure = ex;
        }
        finally
        {
            authorizedRole = null;
            authorizedAnimal = null;
        }

        // VF's bool is not sufficient: upstream may return true even if
        // TryAddOrTransfer failed with a null previous holder.
        if (IsHeldBy(role, animal))
        {
            if (!cart.AllPawnsAboard.Contains(animal))
                cart.RecachePawnCount();
            if (failure != null || !accepted)
                Log.Error("[MVRDA] VF reported a hitch error after accepting the animal: " +
                    (failure?.ToString() ?? "false result"));
            // Actual ownership is authoritative. Never retry or duplicate it.
            return true;
        }

        // The animal started as a spawned, uncontained map pawn. If VF
        // despawned it without acquiring it, restore that SAME instance.
        // Never remove another owner's pawn or spawn a second copy.
        if (!animal.Destroyed && !animal.Dead && !animal.Spawned &&
            animal.holdingOwner == null)
        {
            try
            {
                GenSpawn.Spawn(animal, origin, map, rotation);
            }
            catch (Exception ex)
            {
                Log.Error("[MVRDA] Failed to restore unowned hitch animal " +
                    animal + ": " + ex);
                // No speculative world registration/destruction on failure.
                // This exceptional branch is a release-blocking runtime test.
            }
        }
        if (cart.AllPawnsAboard.Contains(animal))
            cart.RecachePawnCount();
        if (failure != null || accepted)
            Log.Error("[MVRDA] VF did not acquire requested hitch animal: " +
                (failure?.ToString() ?? "true result without ownership"));
        return false;
    }

    // Explicit manual release, after the worker completes the adjacent toil.
    // The native dismount path owns all removal and notification semantics.
    internal static bool TryUnhitch(VehiclePawn cart, Pawn animal, string roleKey)
    {
        if (!DraftRolePolicy.IsTargetCart(cart) || !cart.Spawned ||
            cart.vehiclePather.Moving || animal == null)
            return false;
        VehicleRoleHandler role = cart.GetHandler(roleKey);
        if (!DraftHitchRequests.IsUnhitchCandidate(role, animal))
            return false;

        Map map = cart.Map;
        Exception failure = null;
        try
        {
            cart.DisembarkPawn(animal);
        }
        catch (Exception ex)
        {
            failure = ex;
        }

        // Recover only the exact original pawn if VF removed it but did not
        // finish spawning it. Never steal from another holder or duplicate.
        if (!animal.Spawned && !animal.Destroyed && !animal.Dead &&
            animal.holdingOwner == null && cart.Spawned && cart.Map == map)
        {
            try
            {
                cart.SpawnPawnNearVehicle(animal);
            }
            catch (Exception ex)
            {
                Log.Error("[MVRDA] Unhitch recovery failed for " + animal + ": " + ex);
            }
        }
        bool released = animal.Spawned && animal.Map == map &&
            animal.holdingOwner == null;
        if (released && cart.AllPawnsAboard.Contains(animal))
            cart.RecachePawnCount();
        if (failure != null || !released)
            Log.Error("[MVRDA] VF unhitch did not complete normally for " + animal +
                ": " + (failure?.ToString() ?? "unexpected ownership"));
        return released;
    }
}
