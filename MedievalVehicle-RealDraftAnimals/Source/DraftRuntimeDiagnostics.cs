using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;

namespace MedievalVehicleDraftAnimals;

/// <summary>
/// Developer-mode evidence only. No periodic logging, ticking, repair,
/// ownership mutation or save data. Snapshot on explicit user click.
/// </summary>
internal static class DraftRuntimeDiagnostics
{
    internal static Command_Action CartCommand(VehiclePawn cart) => new()
    {
        defaultLabel = "MVRDA_DebugSnapshot".Translate(),
        defaultDesc = "MVRDA_DebugSnapshotDesc".Translate(),
        action = () => Report(new[] { cart })
    };

    internal static IEnumerable<Gizmo> CaravanGizmosPostfix(
        IEnumerable<Gizmo> __result, VehicleCaravan __instance)
    {
        foreach (Gizmo gizmo in __result) yield return gizmo;
        if (!DebugSettings.ShowDevGizmos) yield break;
        if (!__instance.VehiclesListForReading.Exists(DraftRolePolicy.IsTargetCart))
            yield break;
        yield return new Command_Action
        {
            defaultLabel = "MVRDA_DebugSnapshot".Translate(),
            defaultDesc = "MVRDA_DebugSnapshotDesc".Translate(),
            action = () => Report(__instance.VehiclesListForReading)
        };
    }

    private static void Report(IEnumerable<VehiclePawn> carts)
    {
        var log = new StringBuilder("[MVRDA] ownership/needs snapshot tick=");
        log.Append(Find.TickManager.TicksGame);
        var seen = new HashSet<Pawn>();
        int violations = 0;
        foreach (VehiclePawn cart in carts)
        {
            if (!DraftRolePolicy.IsTargetCart(cart)) continue;
            VehicleCaravan caravan = cart.GetVehicleCaravan();
            log.AppendLine().Append("cart=").Append(cart.GetUniqueLoadID())
                .Append(" def=").Append(cart.def.defName)
                .Append(" spawned=").Append(cart.Spawned)
                .Append(" caravan=").Append(caravan?.GetUniqueLoadID() ?? "-")
                .Append(" moving=").Append(cart.Spawned
                    ? cart.vehiclePather.Moving : caravan?.vehiclePather.MovingNow ?? false)
                .Append(" nightResting=").Append(caravan?.NightResting ?? false);
            foreach (string key in new[] { DraftRolePolicy.LeftRoleKey, DraftRolePolicy.RightRoleKey })
            {
                VehicleRoleHandler role = cart.GetHandler(key);
                if (!DraftRolePolicy.IsDraftRole(role))
                {
                    violations++;
                    log.AppendLine().Append(key).Append(": MISSING ROLE");
                    continue;
                }
                log.AppendLine().Append(key).Append(" count=").Append(role.thingOwner.Count);
                if (role.thingOwner.Count > 1) violations++;
                foreach (Pawn animal in role.thingOwner)
                {
                    bool exactHolder = DraftRoleTransfer.IsHeldBy(role, animal);
                    bool duplicate = !seen.Add(animal);
                    int aboard = cart.AllPawnsAboard.Count(p => p == animal);
                    int roster = caravan?.AllPawnsAndVehiclePassengers.Count(p => p == animal) ?? 0;
                    bool topLevel = caravan != null && caravan.pawns.Contains(animal);
                    bool worldPawn = animal.IsWorldPawn();
                    bool valid = exactHolder && !duplicate && !animal.Spawned &&
                        !worldPawn && aboard == 1 && !topLevel &&
                        (caravan == null || roster == 1);
                    if (!valid) violations++;
                    log.AppendLine().Append("  pawn=").Append(animal.GetUniqueLoadID())
                        .Append(" label=").Append(animal.LabelShort)
                        .Append(" holder=").Append(exactHolder)
                        .Append(" duplicate=").Append(duplicate)
                        .Append(" spawned=").Append(animal.Spawned)
                        .Append(" worldPawn=").Append(worldPawn)
                        .Append(" aboard=").Append(aboard)
                        .Append(" roster=").Append(roster)
                        .Append(" topLevel=").Append(topLevel)
                        .Append(" food=").Append(animal.needs?.food?.CurLevel.ToString("F4") ?? "-")
                        .Append(" rest=").Append(animal.needs?.rest?.CurLevelPercentage.ToString("F4") ?? "-")
                        .Append(" resting=").Append(animal.needs?.rest?.Resting ?? false)
                        .Append(" operational=").Append(DraftRolePolicy.IsOperational(role, animal))
                        .Append(" ownershipOK=").Append(valid);
                }
            }
            if (cart.inventory?.innerContainer != null)
            {
                foreach (Thing food in cart.inventory.innerContainer)
                    if (food.def.ingestible != null)
                        log.AppendLine().Append("  cargoFood=").Append(food.def.defName)
                            .Append(" count=").Append(food.stackCount);
            }
        }
        log.AppendLine().Append("ownershipViolations=").Append(violations);
        if (violations > 0) Log.Warning(log.ToString());
        else Log.Message(log.ToString());
    }
}
