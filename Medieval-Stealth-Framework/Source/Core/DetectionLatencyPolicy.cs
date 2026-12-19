using UnityEngine;

namespace MedievalStealth
{
    /// <summary>
    /// Shared ambient-light factors for detection range. Darkness shortens how
    /// far an observer can notice a target; full daylight leaves the range
    /// unchanged. Pure data so it can be unit tested without Verse types.
    /// </summary>
    public static class DetectionLatencyPolicy
    {
        // Light level 1 keeps full range; darkness floor is the minimum ratio.
        public static float LightFactor(float glow, float darknessFloor)
        {
            float floor = Mathf.Clamp(darknessFloor, 0.05f, 1f);
            return floor + (1f - floor) * Mathf.Clamp01(glow);
        }
    }
}
