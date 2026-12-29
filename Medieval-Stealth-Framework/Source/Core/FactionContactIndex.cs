using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // Reverse index of sampled confirmations. Membership alone is NEVER
    // authorization: the caller revalidates each witness's live geometry.
    internal sealed class FactionContactIndex
    {
        private readonly Dictionary<(int faction, int target), HashSet<int>> witnesses = new();
        private readonly Dictionary<int, Observer> observers = new();
        private readonly List<int> removed = new();

        internal int ObserverCount => observers.Count;
        internal int ContactCount => witnesses.Count;

        internal void Replace(int observerId, int factionId, HashSet<int> targets)
        {
            if (targets == null) throw new ArgumentNullException(nameof(targets));
            if (observers.TryGetValue(observerId, out var old) && old.Faction != factionId)
            {
                Remove(observerId);
                old = null;
            }
            if (old == null)
            {
                if (targets.Count == 0) return;
                observers.Add(observerId, old = new Observer(factionId));
            }

            removed.Clear();
            foreach (int id in old.Targets)
                if (!targets.Contains(id)) removed.Add(id);
            foreach (int id in removed)
            {
                Detach(factionId, id, observerId);
                old.Targets.Remove(id);
            }
            foreach (int id in targets)
            {
                if (!old.Targets.Add(id)) continue;
                var key = (factionId, id);
                if (!witnesses.TryGetValue(key, out var set))
                    witnesses.Add(key, set = new HashSet<int>());
                set.Add(observerId);
            }
            if (old.Targets.Count == 0) observers.Remove(observerId);
        }

        internal void Remove(int observerId)
        {
            if (!observers.Remove(observerId, out var old)) return;
            foreach (int id in old.Targets) Detach(old.Faction, id, observerId);
        }

        // Borrowed read-only view; caller must not mutate the collection.
        internal bool TryGetWitnesses(int factionId, int targetId, out HashSet<int> result) =>
            witnesses.TryGetValue((factionId, targetId), out result);

        internal void Clear()
        {
            witnesses.Clear(); observers.Clear(); removed.Clear();
        }

        private void Detach(int factionId, int targetId, int observerId)
        {
            var key = (factionId, targetId);
            if (!witnesses.TryGetValue(key, out var set)) return;
            set.Remove(observerId);
            if (set.Count == 0) witnesses.Remove(key);
        }

        private sealed class Observer
        {
            internal readonly int Faction;
            internal readonly HashSet<int> Targets = new();
            internal Observer(int faction) { Faction = faction; }
        }
    }
}
