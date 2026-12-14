using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;
using Vehicles;

namespace MedievalVehicleDraftAnimals;

/// <summary>Only intent, never owns or moves a pawn. Actual occupancy is VF's role holder.</summary>
public sealed class DraftHitchRequest : IExposable
{
    public int Id { get; private set; }
    public VehiclePawn Cart { get; private set; }
    public Pawn Animal { get; private set; }
    public string RoleKey { get; private set; }
    public bool Unhitch { get; private set; }

    public DraftHitchRequest() { } // Scribe_Deep
    internal DraftHitchRequest(int id, VehiclePawn cart, Pawn animal, string roleKey, bool unhitch)
    {
        Id = id;
        Cart = cart;
        Animal = animal;
        RoleKey = roleKey;
        Unhitch = unhitch;
    }

    public void ExposeData()
    {
        int id = Id;
        VehiclePawn cart = Cart;
        Pawn animal = Animal;
        string key = RoleKey;
        bool unhitch = Unhitch;
        Scribe_Values.Look(ref unhitch, "unhitch", false);
        Scribe_Values.Look(ref id, "id");
        Scribe_References.Look(ref cart, "cart");
        Scribe_References.Look(ref animal, "animal");
        Scribe_Values.Look(ref key, "roleKey");
        Id = id;
        Cart = cart;
        Animal = animal;
        RoleKey = key;
        Unhitch = unhitch;
    }
}

/// <summary>
/// Map-local intent index. No MapComponentTick, no world scan.
/// One pending request per animal and per role. Main-thread use only.
/// Leaving the map invalidates a pending request; it never follows the caravan.
/// </summary>
public sealed class DraftHitchRequests : MapComponent
{
    private List<DraftHitchRequest> saved = new();
    private int nextId = 1;
    private readonly Dictionary<Pawn, DraftHitchRequest> byAnimal = new();
    private readonly Dictionary<VehiclePawn, List<DraftHitchRequest>> byCart = new();

    public DraftHitchRequests(Map map) : base(map) { }

    // WorkGiver may enumerate only pending carts, not all vehicles or animals.
    internal IEnumerable<VehiclePawn> PendingCarts => byCart.Keys;

    internal bool HasLiveRequest(Pawn animal) => animal != null &&
        byAnimal.TryGetValue(animal, out DraftHitchRequest request) && IsLive(request);

    // Prune only terminally invalid intent, not temporary injury, sleep or
    // caravan formation. Called for a selected cart or at save time only;
    // never mutate the pending-cart dictionary during WorkGiver enumeration.
    internal void PruneDetachedForCart(VehiclePawn cart)
    {
        if (cart == null || !byCart.TryGetValue(cart, out var list)) return;
        for (int i = list.Count - 1; i >= 0; i--)
            if (IsDetached(list[i])) Remove(list[i]);
    }

    private bool IsDetached(DraftHitchRequest request)
    {
        Pawn animal = request.Animal;
        VehiclePawn cart = request.Cart;
        if (cart == null || cart.Destroyed || animal == null ||
            animal.Destroyed || animal.Dead)
            return true;
        if (!cart.Spawned || cart.Map != map) return true;
        VehicleRoleHandler role = cart.GetHandler(request.RoleKey);
        if (!DraftRolePolicy.IsDraftRole(role)) return true;
        if (request.Unhitch) return !DraftRoleTransfer.IsHeldBy(role, animal);
        return !animal.Spawned || animal.Map != map ||
            !role.AreSlotsAvailable || animal.Faction != cart.Faction;
    }

    internal void CancelAnimal(Pawn animal)
    {
        if (animal != null && byAnimal.TryGetValue(animal, out DraftHitchRequest request))
            Remove(request);
    }

    internal bool TryRequest(VehicleRoleHandler role, Pawn animal, out DraftHitchRequest request)
    {
        request = null;
        if (!DraftRolePolicy.IsMapCandidate(role, animal) || role.vehicle.Map != map)
            return false;
        return TryRequestCore(role, animal, false, out request);
    }

    internal bool TryRequestUnhitch(VehicleRoleHandler role, Pawn animal,
        out DraftHitchRequest request)
    {
        request = null;
        if (!IsUnhitchCandidate(role, animal) || role.vehicle.Map != map)
            return false;
        return TryRequestCore(role, animal, true, out request);
    }

    internal static bool IsUnhitchCandidate(VehicleRoleHandler role, Pawn animal)
    {
        // Allow unloading an injured, hungry, or downed animal; do not require
        // traction eligibility for release. VF handles dead pawns/corpses.
        return DraftRolePolicy.IsDraftRole(role) &&
            role.vehicle.Spawned && animal != null && !animal.Destroyed &&
            !animal.Dead && DraftRoleTransfer.IsHeldBy(role, animal);
    }

    private bool TryRequestCore(VehicleRoleHandler role, Pawn animal, bool unhitch,
        out DraftHitchRequest request)
    {
        request = null;
        VehiclePawn cart = role.vehicle;
        if (cart.GetLord()?.LordJob is LordJob_FormAndSendVehicles) return false;
        string key = role.role.key;
        if (byAnimal.TryGetValue(animal, out DraftHitchRequest existing))
        {
            if (IsLive(existing))
            {
                if (existing.Cart != cart || existing.RoleKey != key || existing.Unhitch != unhitch)
                    return false; // Explicit cancellation required before reassignment.
                request = existing; // Idempotent selection.
                return true;
            }
            Remove(existing);
        }
        if (byCart.TryGetValue(cart, out List<DraftHitchRequest> list))
        {
            // Bounded by two role slots. No colony-wide search.
            for (int i = list.Count - 1; i >= 0; i--)
            {
                DraftHitchRequest prior = list[i];
                if (!IsLive(prior))
                    Remove(prior);
                else if (prior.RoleKey == key)
                    return false;
            }
        }
        if (nextId == int.MaxValue) return false; // Never reuse live job tokens.
        request = new DraftHitchRequest(nextId++, cart, animal, key, unhitch);
        saved.Add(request);
        Index(request);
        return true;
    }

    internal bool TryGet(VehiclePawn cart, Pawn animal, int id, out DraftHitchRequest request) =>
        TryGetCore(cart, animal, id, false, out request);

    internal bool TryGetUnhitch(VehiclePawn cart, Pawn animal, int id, out DraftHitchRequest request) =>
        TryGetCore(cart, animal, id, true, out request);

    private bool TryGetCore(VehiclePawn cart, Pawn animal, int id, bool unhitch,
        out DraftHitchRequest request)
    {
        request = null;
        if (animal == null || !byAnimal.TryGetValue(animal, out DraftHitchRequest found))
            return false;
        if (found.Cart != cart || found.Id != id || found.Unhitch != unhitch || !IsLive(found))
            return false;
        request = found;
        return true;
    }

    internal IReadOnlyList<DraftHitchRequest> ForCart(VehiclePawn cart)
    {
        if (cart != null && byCart.TryGetValue(cart, out List<DraftHitchRequest> list))
            return list;
        return System.Array.Empty<DraftHitchRequest>();
    }

    internal bool IsLive(DraftHitchRequest request)
    {
        if (request?.Cart == null || request.Animal == null ||
            request.Cart.Map != map ||
            request.Cart.GetLord()?.LordJob is LordJob_FormAndSendVehicles)
            return false;
        VehicleRoleHandler role = request.Cart.GetHandler(request.RoleKey);
        return request.Unhitch
            ? IsUnhitchCandidate(role, request.Animal)
            : request.Animal.Map == map && DraftRolePolicy.IsMapCandidate(role, request.Animal);
    }

    // Cancel by exact generation token, never by animal ID alone.
    internal bool Cancel(VehiclePawn cart, Pawn animal, int id)
    {
        if (animal == null || !byAnimal.TryGetValue(animal, out DraftHitchRequest found) ||
            found.Cart != cart || found.Id != id)
            return false;
        Remove(found);
        return true;
    }

    // Called by later departure/destruction hooks, not by a global polling loop.
    internal void CancelCart(VehiclePawn cart)
    {
        if (cart == null || !byCart.TryGetValue(cart, out List<DraftHitchRequest> list))
            return;
        while (list.Count > 0)
            Remove(list[list.Count - 1]);
    }

    private void Index(DraftHitchRequest request)
    {
        byAnimal.Add(request.Animal, request);
        if (!byCart.TryGetValue(request.Cart, out List<DraftHitchRequest> list))
        {
            list = new List<DraftHitchRequest>(2);
            byCart.Add(request.Cart, list);
        }
        list.Add(request);
    }

    private void Remove(DraftHitchRequest request)
    {
        saved.Remove(request);
        byAnimal.Remove(request.Animal);
        if (byCart.TryGetValue(request.Cart, out List<DraftHitchRequest> list))
        {
            list.Remove(request);
            if (list.Count == 0) byCart.Remove(request.Cart);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            // Pending intents only, once during an actual save.
            for (int i = saved.Count - 1; i >= 0; i--)
                if (IsDetached(saved[i])) Remove(saved[i]);
        }
        Scribe_Collections.Look(ref saved, "pendingHitches", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "nextHitchId", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;

        saved ??= new List<DraftHitchRequest>();
        byAnimal.Clear();
        byCart.Clear();
        var accepted = new List<DraftHitchRequest>(saved.Count);
        var ids = new HashSet<int>();
        foreach (DraftHitchRequest request in saved)
        {
            // Structural reconstruction only; map spawn/handler recache may not
            // have finished. IsLive performs the runtime validation later.
            if (request?.Cart == null || request.Animal == null || request.Id <= 0 ||
                request.Id == int.MaxValue ||
                !DraftRolePolicy.IsTargetCart(request.Cart) ||
                (request.RoleKey != DraftRolePolicy.LeftRoleKey &&
                 request.RoleKey != DraftRolePolicy.RightRoleKey) ||
                byAnimal.ContainsKey(request.Animal) || ids.Contains(request.Id))
                continue;
            bool occupied = false;
            if (byCart.TryGetValue(request.Cart, out List<DraftHitchRequest> list))
                foreach (DraftHitchRequest prior in list)
                    if (prior.RoleKey == request.RoleKey) { occupied = true; break; }
            if (occupied) continue;
            ids.Add(request.Id);
            accepted.Add(request);
            Index(request);
            if (nextId <= request.Id) nextId = request.Id + 1;
        }
        saved = accepted;
        if (nextId < 1) nextId = 1;
    }
}
