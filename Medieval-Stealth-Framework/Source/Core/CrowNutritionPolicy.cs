using System;

namespace MedievalStealth
{
    internal static class CrowNutritionPolicy
    {
        internal static float Capacity(float configured) =>
            float.IsFinite(configured) ? Math.Clamp(configured, 0.01f, 100f) : 2f;

        internal static float Normalize(float stored, float capacity) =>
            float.IsFinite(stored) ? Math.Clamp(stored, 0f, Capacity(capacity)) : 0f;

        internal static float Consume(float stored, float capacity, float daily, int elapsed)
        {
            stored = Normalize(stored, capacity);
            daily = float.IsFinite(daily) ? Math.Clamp(daily, 0f, 100f) : 0.5f;
            return Math.Max(0f, stored - daily * Math.Max(0, elapsed) / 60000f);
        }

        internal static bool NeedsSupply(float stored, float capacity, float threshold)
        {
            capacity = Capacity(capacity);
            threshold = float.IsFinite(threshold) ? Math.Clamp(threshold, 0f, capacity) : capacity / 2f;
            return Normalize(stored, capacity) <= threshold && Normalize(stored, capacity) < capacity;
        }

        // Items are indivisible. Permit a final partly wasted item so a large
        // meal can refill a small reservoir, but never consume a second item
        // once the reservoir has reached capacity.
        internal static int ItemsNeeded(float stored, float capacity, float perItem, int available)
        {
            capacity = Capacity(capacity);
            if (!float.IsFinite(perItem) || perItem <= 0f || available <= 0) return 0;
            double deficit = capacity - Normalize(stored, capacity);
            if (deficit <= 0) return 0;
            return (int)Math.Min(available, Math.Ceiling(deficit / perItem));
        }

        internal static float Add(float stored, float capacity, float perItem, int count) =>
            !float.IsFinite(perItem) || perItem <= 0f || count <= 0
                ? Normalize(stored, capacity)
                : (float)Math.Min(Capacity(capacity), Normalize(stored, capacity) + (double)perItem * count);
    }
}
