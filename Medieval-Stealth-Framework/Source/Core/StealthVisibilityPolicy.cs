using System;

namespace MedievalStealth
{
    /// <summary>Pure shared visibility factors for player and NPC targets.
    /// Geometry, sensor capability and detection timing remain caller responsibilities.
    /// </summary>
    public static class StealthVisibilityPolicy
    {
        public static float Evaluate(bool sneaking, bool moving,
            float normalMoving, float normalStationary, float sneakMoving, float sneakStationary,
            float glow, float darknessFloor, float plantCoverage, float plantFloor,
            float coverChance, float coverFloor, float bodySize, float bodyMin, float bodyMax,
            float minimumVisibility)
        {
            float movement = sneaking
                ? (moving ? Unit(sneakMoving, 0.4f) : Unit(sneakStationary, 0.25f))
                : (moving ? Unit(normalMoving, 1f) : Unit(normalStationary, 0.6f));
            float light = Lerp(Unit(darknessFloor, 0.25f), 1f, Unit(glow, 1f));
            float plants = Lerp(1f, Unit(plantFloor, 0.35f), Unit(plantCoverage, 0f));
            float cover = CoverFactor(coverChance, coverFloor);
            float minSize = Clamp(Finite(bodyMin, 0.3f), 0.01f, 4f);
            float maxSize = Clamp(Finite(bodyMax, 2f), minSize, 4f);
            float size = Clamp((float)Math.Sqrt(Math.Max(0f, Finite(bodySize, 1f))), minSize, maxSize);
            // A positive floor prevents absolute invisibility, but never bypasses LOS.
            float floor = VisibilityFloor(minimumVisibility);
            return Math.Max(floor, movement * light * plants * cover * size);
        }

        // Split helpers keep per-target memoization identical to Evaluate.
        public static float CoverFactor(float coverChance, float coverFloor) =>
            Lerp(1f, Unit(coverFloor, 0.5f), Unit(coverChance, 0f));

        public static float VisibilityFloor(float minimumVisibility) =>
            Clamp(Finite(minimumVisibility, 0.05f), 0.001f, 1f);

        private static float Finite(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        private static float Clamp(float value, float min, float max) =>
            Math.Min(max, Math.Max(min, value));
        private static float Unit(float value, float fallback) => Clamp(Finite(value, fallback), 0f, 1f);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
