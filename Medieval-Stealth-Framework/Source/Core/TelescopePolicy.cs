using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    /// <summary>
    /// Pure-data telescope geometry. No Verse/Unity dependency.
    /// A telescope reveals cells within the configured radius of the aimed cell
    /// that have line of sight from the observer's own cell. The target cell is
    /// never used as a virtual ray origin. Ordinary walls, closed doors and
    /// rock block rays unless the observer is an elevated lookout guard whose
    /// post penetrates ordinary walls (hard opacity still blocks).
    /// </summary>
    internal static class TelescopePolicy
    {
        internal const int MinRadius = 1;
        internal const int MaxRadius = 32;

        internal static int ClampRadius(int radius) =>
            radius < MinRadius ? MinRadius : radius > MaxRadius ? MaxRadius : radius;

        internal static bool InRange(int dx, int dz, int radius) =>
            radius > 0 && (long)dx * dx + (long)dz * dz <= (long)radius * radius;

        // A configured max range of 0 (or less) means unlimited observation.
        internal static bool WithinMaxRange(int originX, int originZ, int targetX, int targetZ,
            int maxRange)
        {
            if (maxRange <= 0) return true;
            long dx = targetX - originX, dz = targetZ - originZ;
            return dx * dx + dz * dz <= (long)maxRange * maxRange;
        }

        // Telescope sources live in the registry next to Pawn/building sources
        // (positive thingIDNumber). Negative IDs keep the two namespaces apart.
        internal static int SourceIdForPawn(int pawnThingId) => unchecked(int.MinValue + pawnThingId);

        // Private telescope visibility uses a negative grid key owned by the
        // observer's faction; when ally sharing is enabled the source registers
        // into the normal faction grid instead.
        internal static int TelescopeFactionId(int factionLoadId) => ~factionLoadId;

        // 0 disables the cooldown; otherwise returns the tick when use is allowed again.
        internal static int CooldownUntil(int now, int cooldownTicks)
        {
            int clamped = cooldownTicks < 0 ? 0 : cooldownTicks > 60000 ? 60000 : cooldownTicks;
            return clamped == 0 ? 0 : (int)Math.Min(int.MaxValue, (long)now + clamped);
        }

        // Row-major sorted unique cell indices inside the Euclidean radius around
        // (centerX, centerZ), clipped to map bounds.
        internal static void CollectRegionCells(int width, int height, int centerX, int centerZ,
            int radius, List<int> output)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            output.Clear();
            if (radius < 1 || (uint)centerX >= (uint)width || (uint)centerZ >= (uint)height) return;
            long r2 = (long)radius * radius;
            int minZ = Math.Max(0, centerZ - radius), maxZ = Math.Min(height - 1, centerZ + radius);
            int minX = Math.Max(0, centerX - radius), maxX = Math.Min(width - 1, centerX + radius);
            for (int z = minZ; z <= maxZ; z++)
            {
                long dz = z - centerZ;
                int offset = z * width;
                for (int x = minX; x <= maxX; x++)
                {
                    long dx = x - centerX;
                    if (dx * dx + dz * dz <= r2) output.Add(offset + x);
                }
            }
        }

        internal static bool ContainsCell(List<int> sortedCells, int cell)
        {
            if (sortedCells == null) return false;
            int lo = 0, hi = sortedCells.Count - 1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                int value = sortedCells[mid];
                if (value == cell) return true;
                if (value < cell) lo = mid + 1;
                else hi = mid - 1;
            }
            return false;
        }

        // Standard Bresenham walk between two in-bounds cells. The origin and the
        // target cells themselves are never treated as blockers: a wall cell is
        // visible from its exposed face, but its interior blocks every ray that
        // would continue past it.
        internal static bool HasLineOfSight(int originX, int originZ, int targetX, int targetZ,
            bool[] blocked, int width, int height)
        {
            if (blocked == null) throw new ArgumentNullException(nameof(blocked));
            if (blocked.Length != width * height) throw new ArgumentException("Blocked grid size mismatch.", nameof(blocked));
            if ((uint)originX >= (uint)width || (uint)originZ >= (uint)height ||
                (uint)targetX >= (uint)width || (uint)targetZ >= (uint)height) return false;
            if (originX == targetX && originZ == targetZ) return true;
            int x = originX, z = originZ;
            int dx = Math.Abs(targetX - originX), dz = Math.Abs(targetZ - originZ);
            int sx = targetX >= originX ? 1 : -1, sz = targetZ >= originZ ? 1 : -1;
            int err = dx - dz;
            while (x != targetX || z != targetZ)
            {
                int e2 = err << 1;
                if (e2 > -dz) { err -= dz; x += sx; }
                if (e2 < dx) { err += dx; z += sz; }
                if (x == targetX && z == targetZ) return true;
                if (blocked[z * width + x]) return false;
            }
            return true;
        }

        /// <summary>
        /// Computes the observed cell set for one telescope observer. The output
        /// list is sorted and unique. When penetrating is true the blocked grid is
        /// the hard-opacity grid and hard-opaque cells (including the observer's
        /// own cell) are excluded, matching the elevated lookout post mask.
        /// </summary>
        internal static void ComputeVisibleCells(int width, int height,
            int originX, int originZ, int targetX, int targetZ, int radius,
            bool[] blocked, bool penetrating, List<int> output, List<int> regionScratch)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (regionScratch == null) throw new ArgumentNullException(nameof(regionScratch));
            output.Clear();
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            if (blocked == null || blocked.Length != width * height)
                throw new ArgumentException("Blocked grid size mismatch.", nameof(blocked));
            if ((uint)originX >= (uint)width || (uint)originZ >= (uint)height ||
                (uint)targetX >= (uint)width || (uint)targetZ >= (uint)height) return;
            radius = ClampRadius(radius);
            int originIndex = originZ * width + originX;
            if (penetrating && blocked[originIndex]) return;
            CollectRegionCells(width, height, targetX, targetZ, radius, regionScratch);
            for (int i = 0; i < regionScratch.Count; i++)
            {
                int cell = regionScratch[i];
                if (penetrating && blocked[cell]) continue;
                if (cell == originIndex)
                {
                    output.Add(cell);
                    continue;
                }
                int cellX = cell % width, cellZ = cell / width;
                if (HasLineOfSight(originX, originZ, cellX, cellZ, blocked, width, height))
                    output.Add(cell);
            }
        }
    }
}
