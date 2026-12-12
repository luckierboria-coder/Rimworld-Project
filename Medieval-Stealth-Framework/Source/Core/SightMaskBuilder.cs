using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    /// <summary>
    /// Pure-data, main-thread visibility mask builder. One reusable instance per map.
    /// A normal source uses symmetric row-based shadowcasting; a penetrating source
    /// uses a clipped disk with no opacity reads. Output is sorted and unique.
    /// No Verse/Unity calls, allocations per cell, worker threads or ray per cell.
    /// </summary>
    internal sealed class SightMaskBuilder
    {
        // Implementation limit, not a gameplay default; bounds integer slope math
        // and worst-case work. Runtime settings must validate before scheduling.
        internal const int MaxRadius = 512;
        private readonly int width, height;
        private readonly int[] visited;
        private readonly List<Row> pending = new List<Row>();
        private int generation;

        internal SightMaskBuilder(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            this.width = width;
            this.height = height;
            visited = new int[checked(width * height)];
        }

        internal void Build(int x, int z, int radius, bool[] opaque,
            bool penetrateWalls, List<int> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if ((uint)x >= (uint)width || (uint)z >= (uint)height)
                throw new ArgumentOutOfRangeException("Origin");
            if (radius < 0 || radius > MaxRadius)
                throw new ArgumentOutOfRangeException(nameof(radius));
            if (!penetrateWalls && (opaque == null || opaque.Length != visited.Length))
                throw new ArgumentException("Opacity grid must match map dimensions.", nameof(opaque));

            destination.Clear();
            if (penetrateWalls)
            {
                BuildDisk(x, z, radius, destination);
                return;
            }

            if (generation == int.MaxValue)
            {
                Array.Clear(visited, 0, visited.Length);
                generation = 0;
            }
            generation++;
            Add(x, z, destination);
            if (radius == 0) return;
            int r2 = radius * radius;

            // Four 90-degree quadrants, including diagonals. Generation stamps
            // remove overlaps without clearing a whole map-sized buffer per scan.
            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                pending.Clear();
                pending.Add(new Row(1, new Slope(-1, 1), new Slope(1, 1)));
                while (pending.Count > 0)
                {
                    int last = pending.Count - 1;
                    Row row = pending[last];
                    pending.RemoveAt(last);
                    if (row.Depth > radius || row.Start.Compare(row.End) > 0) continue;

                    int d = row.Depth;
                    int first = RoundUpTie(row.Start, d);
                    int end = RoundDownTie(row.End, d);
                    Slope start = row.Start;
                    bool havePrevious = false, previousWall = false;
                    for (int c = first; c <= end; c++)
                    {
                        Transform(x, z, quadrant, d, c, out int tx, out int tz);
                        bool inside = (uint)tx < (uint)width && (uint)tz < (uint)height;
                        bool wall = !inside || opaque[tz * width + tx];

                        // Visible walls terminate a ray; floor centers must lie
                        // inside the remaining angular interval. Clip to a disk.
                        if (inside && d * d + c * c <= r2 &&
                            (wall || (start.ContainsAbove(c, d) && row.End.ContainsBelow(c, d))))
                            Add(tx, tz, destination);

                        Slope boundary = new Slope(2 * c - 1, 2 * d);
                        if (havePrevious && previousWall && !wall)
                            start = boundary;
                        else if (havePrevious && !previousWall && wall && d < radius)
                            pending.Add(new Row(d + 1, start, boundary));

                        havePrevious = true;
                        previousWall = wall;
                    }
                    if (havePrevious && !previousWall && d < radius)
                        pending.Add(new Row(d + 1, start, row.End));
                }
            }
            destination.Sort();
        }

        private void BuildDisk(int x, int z, int radius, List<int> output)
        {
            int r2 = radius * radius;
            int minZ = Math.Max(0, z - radius), maxZ = Math.Min(height - 1, z + radius);
            for (int tz = minZ; tz <= maxZ; tz++)
            {
                int dz = tz - z;
                int dx = (int)Math.Sqrt(r2 - dz * dz);
                int first = Math.Max(0, x - dx), last = Math.Min(width - 1, x + dx);
                int offset = tz * width;
                for (int tx = first; tx <= last; tx++) output.Add(offset + tx);
            }
        }

        private void Add(int x, int z, List<int> output)
        {
            int index = z * width + x;
            if (visited[index] == generation) return;
            visited[index] = generation;
            output.Add(index);
        }

        private static void Transform(int x, int z, int quadrant, int d, int c,
            out int tx, out int tz)
        {
            switch (quadrant)
            {
                case 0: tx = x + c; tz = z + d; break;
                case 1: tx = x + d; tz = z + c; break;
                case 2: tx = x + c; tz = z - d; break;
                default: tx = x - d; tz = z + c; break;
            }
        }

        private static int FloorDiv(long numerator, long denominator)
        {
            long q = numerator / denominator;
            if (numerator % denominator < 0) q--;
            return (int)q;
        }

        // Round to nearest integer, resolving half ties in opposite directions.
        private static int RoundUpTie(Slope s, int depth) =>
            FloorDiv(2L * depth * s.Numerator + s.Denominator, 2L * s.Denominator);

        private static int RoundDownTie(Slope s, int depth) =>
            -FloorDiv(-2L * depth * s.Numerator + s.Denominator, 2L * s.Denominator);

        private readonly struct Slope
        {
            internal readonly int Numerator, Denominator;
            internal Slope(int numerator, int denominator)
            {
                Numerator = numerator; Denominator = denominator;
            }
            internal int Compare(Slope other) =>
                ((long)Numerator * other.Denominator).CompareTo((long)other.Numerator * Denominator);
            internal bool ContainsAbove(int column, int depth) =>
                (long)column * Denominator >= (long)depth * Numerator;
            internal bool ContainsBelow(int column, int depth) =>
                (long)column * Denominator <= (long)depth * Numerator;
        }

        private readonly struct Row
        {
            internal readonly int Depth;
            internal readonly Slope Start, End;
            internal Row(int depth, Slope start, Slope end)
            {
                Depth = depth; Start = start; End = end;
            }
        }
    }
}
