using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // A bounded lookup-order hint, NEVER a cached visibility answer.
    // Direct-mapped slots avoid eviction sweeps, allocations and stale references.
    internal sealed class WitnessHintCache
    {
        private struct Entry
        {
            internal bool Valid;
            internal int Faction, Target, SourceFaction, Witness;
        }

        private readonly Entry[] entries;
        internal WitnessHintCache(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            entries = new Entry[capacity];
        }

        private int Slot(int faction, int target)
        {
            uint hash = unchecked((uint)faction * 0x9E3779B1u ^ (uint)target * 0x85EBCA77u);
            hash ^= hash >> 16;
            return (int)(hash % (uint)entries.Length);
        }

        internal bool TryGet(int faction, int target, out int sourceFaction, out int witness)
        {
            var e = entries[Slot(faction, target)];
            sourceFaction = e.SourceFaction;
            witness = e.Witness;
            return e.Valid && e.Faction == faction && e.Target == target;
        }

        internal void Remember(int faction, int target, int sourceFaction, int witness) =>
            entries[Slot(faction, target)] = new Entry
            {
                Valid = true, Faction = faction, Target = target,
                SourceFaction = sourceFaction, Witness = witness
            };

        internal void Forget(int faction, int target)
        {
            int slot = Slot(faction, target);
            if (entries[slot].Valid && entries[slot].Faction == faction && entries[slot].Target == target)
                entries[slot] = default;
        }

        internal void Clear() => Array.Clear(entries, 0, entries.Length);
    }
}
