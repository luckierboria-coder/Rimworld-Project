using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // One observer's sparse contact memory. Positions are immutable sampled
    // cell indices, not references to targets. No game API or faction-wide leaks.
    internal sealed class ContactBook
    {
        private readonly Dictionary<int, Contact> contacts = new Dictionary<int, Contact>();
        private readonly List<int> expired = new List<int>();
        internal int Count => contacts.Count;

        internal void Sample(int targetId, int observerCell, int targetCell, int now,
            float rate, float decayPerSecond, int maxGapTicks, int maxContacts,
            int maxExposureTicks = 0)
        {
            if (!float.IsFinite(rate) || !float.IsFinite(decayPerSecond) ||
                rate < 0 || decayPerSecond < 0 || maxGapTicks < 1 || maxContacts < 1)
                throw new ArgumentOutOfRangeException();
            if (!contacts.TryGetValue(targetId, out var c))
            {
                if (rate <= 0 || contacts.Count >= maxContacts) return;
                c = new Contact { SampleTick = now };
            }
            long gap = (long)now - c.SampleTick;
            if (gap < 0 || gap > maxGapTicks)
            {
                c.Progress = 0;
                c.Positive = false;
                c.PositiveTicks = 0;
            }
            else if (rate > 0 && c.Positive)
            {
                c.Progress = Math.Min(1f, c.Progress + rate * (gap / 60f));
                c.PositiveTicks = (int)Math.Min(int.MaxValue, (long)c.PositiveTicks + gap);
            }
            else
            {
                c.Progress = Math.Max(0f, c.Progress - decayPerSecond * (gap / 60f));
                c.PositiveTicks = 0;
            }

            // A continuously visible target cannot stay unconfirmed longer than
            // the configured maximum exposure window, even in darkness, cover or
            // at long range. Callers subtract one sampling interval so the total
            // latency from entering view stays within the configured seconds.
            if (rate > 0 && maxExposureTicks > 0 && c.PositiveTicks >= maxExposureTicks)
                c.Progress = 1f;

            // First positive sample after a gap is not proof that the target
            // was exposed throughout that interval. Only subsequent samples accrue.
            c.Positive = rate > 0;
            c.ObserverCell = observerCell;
            c.TargetCell = targetCell;
            c.SampleTick = now;
            if (c.Positive && c.Progress >= 1f)
            {
                c.HasHistory = true;
                c.LastKnownCell = targetCell;
                c.LastSeenTick = now;
            }
            contacts[targetId] = c;
        }

        internal bool ForceConfirm(int targetId, int observerCell, int targetCell, int now, int maxContacts)
        {
            if (maxContacts < 1) throw new ArgumentOutOfRangeException(nameof(maxContacts));
            if (!contacts.TryGetValue(targetId, out var c))
            {
                if (contacts.Count >= maxContacts) return false;
                c = new Contact();
            }
            c.Progress = 1f;
            c.Positive = true;
            c.HasHistory = true;
            c.ObserverCell = observerCell;
            c.TargetCell = targetCell;
            c.SampleTick = now;
            c.LastKnownCell = targetCell;
            c.LastSeenTick = now;
            contacts[targetId] = c;
            return true;
        }

        internal bool IsConfirmed(int targetId, int observerCell, int targetCell, int now, int maxAge)
        {
            if (!contacts.TryGetValue(targetId, out var c) || !c.Positive || c.Progress < 1f ||
                c.ObserverCell != observerCell || c.TargetCell != targetCell) return false;
            long age = (long)now - c.SampleTick;
            return age >= 0 && age <= maxAge;
        }

        // A recent positive confirmation is a short lease, not a target
        // location. Live geometry must be checked by the caller. This permits
        // continuous sight across movement without using historical coordinates.
        internal bool HasRecentConfirmation(int targetId, int now, int maxAge)
        {
            if (!contacts.TryGetValue(targetId, out var c) || !c.Positive || c.Progress < 1f)
                return false;
            long age = (long)now - c.SampleTick;
            return age >= 0 && age <= maxAge;
        }

        internal void CollectRecentConfirmations(int now, int maxAge, HashSet<int> output)
        {
            output.Clear();
            foreach (var pair in contacts)
            {
                var c = pair.Value;
                long age = (long)now - c.SampleTick;
                if (c.Positive && c.Progress >= 1f && age >= 0 && age <= maxAge)
                    output.Add(pair.Key);
            }
        }

        internal bool TryLastKnown(int targetId, int now, int memoryTicks, out int cell)
        {
            cell = -1;
            if (!contacts.TryGetValue(targetId, out var c) || !c.HasHistory) return false;
            long age = (long)now - c.LastSeenTick;
            if (age < 0 || age > memoryTicks) return false;
            cell = c.LastKnownCell;
            return true;
        }

        internal void Forget(int targetId) => contacts.Remove(targetId);

        internal void Prune(int now, int memoryTicks, int sampleMaxAge)
        {
            expired.Clear();
            foreach (var pair in contacts)
            {
                var c = pair.Value;
                long sampleAge = (long)now - c.SampleTick;
                long memoryAge = (long)now - c.LastSeenTick;
                bool keepMemory = c.HasHistory && memoryAge >= 0 && memoryAge <= memoryTicks;
                if (!keepMemory && (sampleAge < 0 || sampleAge > sampleMaxAge ||
                    (!c.Positive && c.Progress <= 0))) expired.Add(pair.Key);
            }
            for (int i = 0; i < expired.Count; i++) contacts.Remove(expired[i]);
        }

        private struct Contact
        {
            internal float Progress;
            internal bool Positive, HasHistory;
            internal int ObserverCell, TargetCell, SampleTick, LastKnownCell, LastSeenTick;
            internal int PositiveTicks;
        }
    }
}
