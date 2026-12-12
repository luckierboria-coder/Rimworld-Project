using System;

namespace MedievalStealth
{
    internal static class SettingsValuePolicy
    {
        internal static float Clamp(float value, float min, float max, float fallback) =>
            Math.Clamp(float.IsFinite(value) ? value : fallback, min, max);
    }
}
