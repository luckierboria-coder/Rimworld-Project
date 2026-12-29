using System;

namespace MedievalStealth
{
    // Contains only sampled coordinates and timestamps. No Thing or map reference.
    internal sealed class LostContactSearchMemory
    {
        internal int TargetId { get; private set; } = -1;
        internal int LastCell { get; private set; } = -1;
        internal int LastSeenTick { get; private set; } = -1;
        private int consumedVisual = -1, consumedSound = -1;
        private int nextAllowed, activeDeadline, activeStart = -1;

        internal void Observe(int targetId, int cell, int now)
        {
            if (cell < 0 || now < LastSeenTick) return;
            TargetId = targetId;
            LastCell = cell;
            LastSeenTick = now;
            activeStart = -1; // reacquisition invalidates any outstanding search
        }

        internal bool TryClaim(int now, bool currentContact, int memoryTicks, int cooldown,
            int duration, int soundCell, int soundStamp, out int cell, out int token)
        {
            cell = -1; token = -1;
            if (currentContact || now < nextAllowed || (activeStart >= 0 && now < activeDeadline)) return false;
            long age = (long)now - LastSeenTick;
            if (LastCell >= 0 && LastSeenTick > consumedVisual && age >= 0 &&
                age <= Math.Clamp(memoryTicks, 1, 60000))
            {
                cell = LastCell;
                consumedVisual = LastSeenTick;
            }
            else if (soundCell >= 0 && soundStamp > consumedSound)
            {
                cell = soundCell;
                consumedSound = soundStamp;
            }
            if (cell < 0) return false;
            nextAllowed = End(now, cooldown);
            activeStart = token = now;
            activeDeadline = End(now, duration);
            return true;
        }

        internal bool Active(int token, int now) =>
            activeStart >= 0 && token == activeStart && now >= activeStart && now < activeDeadline;

        internal void Finish(int token)
        {
            if (activeStart == token) activeStart = -1;
        }

        private static int End(int now, int ticks) =>
            (int)Math.Min(int.MaxValue, (long)now + Math.Clamp(ticks, 1, 60000));
    }
}
