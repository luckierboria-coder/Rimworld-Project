using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>Selected cart UI only. Enumerate animals only after explicit menu click.</summary>
internal static class DraftGizmoHooks
{
    // Reuse the vanilla caravan add/remove pair for attaching and releasing
    // draft animals from the cart's travel team.
    private static readonly Texture2D HitchCommandIcon =
        ContentFinder<Texture2D>.Get("UI/Commands/AddToCaravan", true);
    private static readonly Texture2D UnhitchCommandIcon =
        ContentFinder<Texture2D>.Get("UI/Commands/RemoveFromCaravan", true);

    internal static IEnumerable<Gizmo> GetGizmosPostfix(IEnumerable<Gizmo> __result, VehiclePawn __instance)
    {
        VehiclePawn cart = __instance;
        bool target = DraftRolePolicy.IsTargetCart(cart) && cart.Spawned && cart.Faction == Faction.OfPlayer;
        foreach (Gizmo gizmo in __result)
        {
            if (target)
            {
                // The pinned VF GetGizmos builds these specific manual unload
                // controls. Never patch emergency dismount entry points.
                if (gizmo is Command_ActionPawnDrawer drawer &&
                    drawer.pawn?.ParentHolder is VehicleRoleHandler holder &&
                    DraftRolePolicy.IsDraftRole(holder))
                    continue;
                if (gizmo is Command_Action action &&
                    action.action == (Action)cart.DisembarkAll)
                {
                    action.defaultLabel = "MVRDA_DisembarkPassengers".Translate();
                    action.action = () => DraftIdleHooks.DisembarkIdlePassengers(cart);
                }
            }
            yield return gizmo;
        }

        if (!target) yield break;
        if (DebugSettings.ShowDevGizmos)
        {
            yield return DraftRuntimeDiagnostics.CartCommand(cart);
            yield return DraftRuntimeDiagnostics.WorkCommand(cart);
        }
        var requests = cart.Map.GetComponent<DraftHitchRequests>();
        if (requests == null) yield break;
        requests.PruneDetachedForCart(cart);

        foreach (string key in new[] { DraftRolePolicy.LeftRoleKey, DraftRolePolicy.RightRoleKey })
        {
            VehicleRoleHandler role = cart.GetHandler(key);
            if (!DraftRolePolicy.IsDraftRole(role)) continue;
            string slot = (key == DraftRolePolicy.LeftRoleKey ? "MVRDA_Left" : "MVRDA_Right").Translate().ToString();
            DraftHitchRequest pending = null;
            foreach (DraftHitchRequest entry in requests.ForCart(cart))
                if (entry.RoleKey == key) { pending = entry; break; }
            if (pending != null)
            {
                DraftHitchRequest captured = pending;
                yield return new Command_Action
                {
                    defaultLabel = (pending.Unhitch ? "MVRDA_PendingUnhitch" : "MVRDA_PendingHitch")
                        .Translate(slot, pending.Animal?.LabelShortCap.ToString() ?? "?"),
                    defaultDesc = "MVRDA_CancelDesc".Translate(),
                    icon = TexCommand.ClearPrioritizedWork,
                    action = () => requests.Cancel(cart, captured.Animal, captured.Id)
                };
                continue;
            }

            Pawn occupant = role.thingOwner.Count == 1 ? role.thingOwner[0] : null;
            var command = new Command_Action
            {
                defaultLabel = occupant == null ? "MVRDA_Select".Translate(slot) :
                    "MVRDA_Unhitch".Translate(slot, occupant.LabelShortCap),
                defaultDesc = occupant == null ? "MVRDA_SelectDesc".Translate() :
                    "MVRDA_UnhitchDesc".Translate(),
                icon = occupant == null ? HitchCommandIcon : UnhitchCommandIcon,
                action = occupant == null ? (Action)(() => OpenAnimalMenu(cart, key)) :
                    () => RequestUnhitch(cart, key, occupant)
            };
            if (cart.vehiclePather.Moving) command.Disable("MVRDA_StopFirst".Translate());
            yield return command;
        }
    }

    private static void OpenAnimalMenu(VehiclePawn cart, string key)
    {
        if (!cart.Spawned || cart.Faction != Faction.OfPlayer || cart.vehiclePather.Moving) return;
        var requests = cart.Map.GetComponent<DraftHitchRequests>();
        VehicleRoleHandler role = cart.GetHandler(key);
        if (requests == null || !DraftRolePolicy.IsDraftRole(role)) return;
        var options = new List<FloatMenuOption>();
        foreach (Pawn candidate in cart.Map.mapPawns.AllPawnsSpawned)
        {
            if (!DraftRolePolicy.IsMapCandidate(role, candidate) || requests.HasLiveRequest(candidate))
                continue;
            Pawn animal = candidate;
            options.Add(new FloatMenuOption(animal.LabelShortCap, () =>
            {
                if (!cart.Spawned || cart.Faction != Faction.OfPlayer || cart.vehiclePather.Moving ||
                    cart.Map.GetComponent<DraftHitchRequests>() != requests ||
                    !requests.TryRequest(cart.GetHandler(key), animal, out _))
                    Reject();
            }));
        }
        if (options.Count == 0)
            options.Add(new FloatMenuOption("MVRDA_NoCandidates".Translate(), null));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    internal static void RequestUnhitch(VehiclePawn cart, string key, Pawn animal)
    {
        if (!cart.Spawned || cart.Faction != Faction.OfPlayer || cart.vehiclePather.Moving ||
            cart.Map.GetComponent<DraftHitchRequests>()?.TryRequestUnhitch(cart.GetHandler(key), animal, out _) != true)
            Reject();
    }

    private static void Reject() =>
        Messages.Message("MVRDA_RequestRejected".Translate(), MessageTypeDefOf.RejectInput, false);
}
