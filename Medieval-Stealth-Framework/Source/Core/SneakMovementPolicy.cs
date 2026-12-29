using System;

namespace MedievalStealth
{
    public static class SneakMovementPolicy
    {
        public static float Apply(float vanillaTicks, bool effectiveSneak, float speedFactor)
        {
            if (!effectiveSneak || !float.IsFinite(vanillaTicks) || vanillaTicks <= 0f)
                return vanillaTicks;
            float factor = float.IsFinite(speedFactor) ? Math.Clamp(speedFactor, 0.05f, 1f) : 0.65f;
            float result = vanillaTicks / factor;
            return float.IsFinite(result) ? result : vanillaTicks;
        }
    }
}
