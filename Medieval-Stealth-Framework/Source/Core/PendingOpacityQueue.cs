using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // Coalesced FIFO of actual cells plus conservative chunk occupancy.
    // Pending cells are not yet reflected in the geometry registry. A source
    // whose bounds intersect a pending chunk must not treat its mask as fresh.
    internal sealed class PendingOpacityQueue
    {
        private const int ChunkSize = 16;
        private readonly int width, height, columns;
        private readonly Queue<int> queue = new Queue<int>();
        private readonly HashSet<int> cells = new HashSet<int>();
        private readonly Dictionary<int, int> chunks = new Dictionary<int, int>();

        internal PendingOpacityQueue(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            this.width = width;
            this.height = height;
            columns = (width - 1) / ChunkSize + 1;
        }

        internal int Count => queue.Count;
        private int Chunk(int x, int z) => (z / ChunkSize) * columns + x / ChunkSize;

        internal bool Enqueue(int cell)
        {
            if (cell < 0 || cell >= checked(width * height)) throw new ArgumentOutOfRangeException(nameof(cell));
            if (!cells.Add(cell)) return false;
            queue.Enqueue(cell);
            int key = Chunk(cell % width, cell / width);
            chunks.TryGetValue(key, out int count);
            chunks[key] = count + 1;
            return true;
        }

        internal int Dequeue()
        {
            int cell = queue.Dequeue();
            cells.Remove(cell);
            int key = Chunk(cell % width, cell / width);
            int count = chunks[key] - 1;
            if (count == 0) chunks.Remove(key);
            else chunks[key] = count;
            return cell;
        }

        // Chunk-level false positives are intentional; no false negatives for
        // any pending cell inside the source's conservative square.
        internal bool Overlaps(int x, int z, int radius)
        {
            if (queue.Count == 0) return false;
            if ((uint)x >= (uint)width || (uint)z >= (uint)height || radius < 0 || radius > 128)
                throw new ArgumentOutOfRangeException();
            int minX = Math.Max(0, x - radius) / ChunkSize;
            int maxX = Math.Min(width - 1, x + radius) / ChunkSize;
            int minZ = Math.Max(0, z - radius) / ChunkSize;
            int maxZ = Math.Min(height - 1, z + radius) / ChunkSize;
            for (int bz = minZ; bz <= maxZ; bz++)
                for (int bx = minX; bx <= maxX; bx++)
                    if (chunks.ContainsKey(bz * columns + bx)) return true;
            return false;
        }

        internal void Clear()
        {
            queue.Clear();
            cells.Clear();
            chunks.Clear();
        }
    }
}
