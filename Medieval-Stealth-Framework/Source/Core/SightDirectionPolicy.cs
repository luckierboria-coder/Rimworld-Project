using System;

namespace MedievalStealth
{
    /// <summary>
    /// Quantizes a heading into eight 45-degree view directions (octants) and maps them
    /// onto the sight registry's 16-sector grid as even sector indices.
    /// </summary>
    internal static class SightDirectionPolicy
    {
        internal const int Directions = 8;
        internal const float DegreesPerDirection = 360f / Directions;

        /// <summary>Returns the registry sector (0, 2, 4, ... 14) for a heading in degrees (0 = north, clockwise).</summary>
        internal static int SectorFromAngle(float angle)
        {
            if (float.IsNaN(angle) || float.IsInfinity(angle))
                return 0;
            double normalized = angle % 360.0;
            if (normalized < 0.0)
                normalized += 360.0;
            int octant = (int)(normalized / DegreesPerDirection + 0.5) % Directions;
            return octant * 2;
        }

        /// <summary>Returns the registry sector for an offset from the observer to a target cell.</summary>
        internal static int SectorFromOffset(int dx, int dz)
        {
            if (dx == 0 && dz == 0)
                return 0;
            double angle = Math.Atan2(dx, dz) * (180.0 / Math.PI);
            return SectorFromAngle((float)angle);
        }
    }
}
