using System.Collections.Generic;
using Verse;

namespace MedievalStealth
{
    public enum MSFAwarenessState : byte
    {
        Unaware,
        Suspicious,
        Searching,
        Alert
    }

    /// <summary>Transient per-observer memory. Rebuilt after load; no Pawn references are serialized.</summary>
    public sealed class MSFObserverData
    {
        public readonly Pawn Observer;
        public readonly Dictionary<int, float> Meters = new Dictionary<int, float>();
        public readonly Dictionary<int, int> LastSeenTicks = new Dictionary<int, int>();
        public readonly HashSet<int> ProcessedTargets = new HashSet<int>();
        public readonly List<int> TemporaryKeys = new List<int>();

        public MSFAwarenessState State = MSFAwarenessState.Unaware;
        public IntVec3 LastKnownPosition = IntVec3.Invalid;
        public float FocusMeter;
        public int AlertUntilTick = -1;
        public float Facing;
        public bool FacingInitialized;
        public readonly float SweepPhase;

        public MSFObserverData(Pawn observer)
        {
            Observer = observer;
            SweepPhase = (observer.thingIDNumber % 97) / 97f * 6.2831855f;
        }

        public float MeterFor(Pawn target)
        {
            return target != null && Meters.TryGetValue(target.thingIDNumber, out var meter) ? meter : 0f;
        }
    }
}
