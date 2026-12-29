using System;

namespace MedievalStealth
{
    // Deterministic work-unit estimate, not a wall-clock guarantee.
    // Count conservative new and old bounding-square areas (scan + diff).
    // Permit one oversized first rebuild to avoid permanently starving it.
    internal sealed class MaskWorkBudget
    {
        private int limit;
        internal int Spent { get; private set; }

        internal void Reset(int workUnits)
        {
            if (workUnits < 1) throw new ArgumentOutOfRangeException(nameof(workUnits));
            limit = workUnits;
            Spent = 0;
        }

        internal static int Estimate(int radius, int previousRadius = -1)
        {
            if (radius < 0 || radius > 128 || previousRadius < -1 || previousRadius > 128)
                throw new ArgumentOutOfRangeException();
            int diameter = radius * 2 + 1;
            int old = previousRadius * 2 + 1;
            return diameter * diameter + (previousRadius < 0 ? 0 : old * old);
        }

        internal bool TrySpend(int units)
        {
            if (units <= 0 || limit <= 0) throw new ArgumentOutOfRangeException();
            if (Spent != 0 && (long)Spent + units > limit) return false;
            Spent += units;
            return true;
        }
    }
}
