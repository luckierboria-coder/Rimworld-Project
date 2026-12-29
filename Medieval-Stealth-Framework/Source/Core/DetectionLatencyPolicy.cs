using System;

namespace MedievalStealth
{
    /// <summary>
    /// Pure latency bounds for accumulated detection. Anything inside the live
    /// sight mask is confirmed within the maximum exposure window regardless of
    /// sneak, cover or plants; darkness scales that window by the light factor.
    /// </summary>
    public static class DetectionLatencyPolicy
    {
        public static float LightFactor(float glow, float darknessFloor)
        {
            float floor = Clamp(Finite(darknessFloor, 0.25f), 0.05f, 1f);
            float g = Clamp(Finite(glow, 1f), 0f, 1f);
            return floor + (1f - floor) * g;
        }

        public static int MaxExposureTicks(float maxSeconds, float light, int sampleIntervalTicks)
        {
            float seconds = Clamp(Finite(maxSeconds, 3f), 0.5f, 30f);
            float factor = Clamp(Finite(light, 1f), 0.05f, 1f);
            int maxTicks = Math.Max(1, (int)Math.Round(seconds * 60f / factor));
            int interval = Math.Max(1, Math.Min(600, sampleIntervalTicks));
            // Subtract one sampling interval: the first positive sample only
            // starts exposure, so total latency from entering view stays bounded.
            return Math.Max(1, maxTicks - interval);
        }

        private static float Finite(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        private static float Clamp(float value, float min, float max) =>
            Math.Min(max, Math.Max(min, value));
    }
}
