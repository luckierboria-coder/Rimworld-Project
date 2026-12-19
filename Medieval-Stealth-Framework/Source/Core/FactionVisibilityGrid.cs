using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // Experimental MFSF grid primitive. No Verse/Unity dependency.
    // One grid per participating faction/map; callers own scheduling and source IDs.
    // Not connected to the game prototype until the rendering/API audit is complete.
    internal sealed class FactionVisibilityGrid
    {
        private readonly int[] coverage;
        private readonly bool[] explored;
        private readonly bool[] dirtyFlags;
        private readonly Queue<int> dirty = new Queue<int>();
        private readonly Dictionary<int, MaskBuffer> sources = new Dictionary<int, MaskBuffer>();

        internal FactionVisibilityGrid(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            int count = checked(width * height);
            coverage = new int[count];
            explored = new bool[count];
            dirtyFlags = new bool[count];
        }

        internal int CellCount => coverage.Length;
        internal bool IsVisible(int cell) => coverage[cell] != 0;
        internal bool IsExplored(int cell) => explored[cell];

        internal bool SourceContains(int sourceId, int cell)
        {
            if (!sources.TryGetValue(sourceId, out var mask) || mask.Length == 0) return false;
            return Array.BinarySearch(mask.Cells, 0, mask.Length, cell) >= 0;
        }

        internal int ExplorationByteCount => (CellCount + 7) / 8;

        // Durable state contains only exploration bits, never source masks,
        // current coverage, Unity objects, or dirty queue entries.
        internal byte[] ExportExploration()
        {
            var bits = new byte[ExplorationByteCount];
            for (int i = 0; i < explored.Length; i++)
                if (explored[i]) bits[i >> 3] |= (byte)(1 << (i & 7));
            return bits;
        }

        // Merge rather than overwrite: restoring memory must not clear cells
        // already seen by active sources. Renderer bootstrap uses a full mesh
        // rebuild; this method also queues changed cells for incremental readers.
        internal void ImportExploration(ReadOnlySpan<byte> bits)
        {
            if (bits.Length != ExplorationByteCount)
                throw new ArgumentException("Exploration snapshot size mismatch.", nameof(bits));
            ImportExplorationRange(bits, 0, CellCount);
        }

        internal void ImportExplorationRange(ReadOnlySpan<byte> bits, int start, int count)
        {
            if (bits.Length != ExplorationByteCount || start < 0 || count < 0 ||
                start > CellCount || count > CellCount - start)
                throw new ArgumentException("Invalid exploration snapshot or range.");
            for (int i = start, end = start + count; i < end; i++)
                if ((bits[i >> 3] & (1 << (i & 7))) != 0)
                    MarkExplored(i);
        }

        internal void MarkExplored(int cell)
        {
            if (explored[cell]) return;
            explored[cell] = true;
            MarkDirty(cell);
        }

        // Input must be sorted and unique. Buffers are reused across rebuilds to
        // avoid per-update array allocations; validation precedes mutation and
        // unchanged cells incur no coverage/dirty writes.
        internal void ReplaceSource(int sourceId, ReadOnlySpan<int> cells)
        {
            for (int i = 0; i < cells.Length; i++)
                if ((uint)cells[i] >= (uint)CellCount || (i > 0 && cells[i - 1] >= cells[i]))
                    throw new ArgumentException("Cells must be valid, sorted and unique.", nameof(cells));

            sources.TryGetValue(sourceId, out var previous);
            if (previous == null)
            {
                if (cells.Length == 0) return;
                var created = new MaskBuffer(new int[cells.Length]);
                cells.CopyTo(created.Cells);
                created.Length = cells.Length;
                for (int i = 0; i < created.Length; i++) AddCell(created.Cells[i]);
                sources.Add(sourceId, created);
                return;
            }
            if (previous.Length == cells.Length &&
                cells.SequenceEqual(previous.Cells.AsSpan(0, previous.Length))) return;

            int[] oldCells = previous.Cells;
            int oldLength = previous.Length;
            int a = 0, b = 0;
            while (a < oldLength || b < cells.Length)
            {
                if (b == cells.Length || (a < oldLength && oldCells[a] < cells[b]))
                    RemoveCell(oldCells[a++]);
                else if (a == oldLength || cells[b] < oldCells[a])
                    AddCell(cells[b++]);
                else { a++; b++; }
            }

            if (cells.Length == 0)
            {
                sources.Remove(sourceId);
                return;
            }
            if (oldCells.Length < cells.Length)
            {
                oldCells = new int[cells.Length];
                previous.Cells = oldCells;
            }
            cells.CopyTo(oldCells);
            previous.Length = cells.Length;
        }

        internal void RemoveSource(int sourceId)
        {
            if (!sources.TryGetValue(sourceId, out var previous)) return;
            for (int i = 0; i < previous.Length; i++) RemoveCell(previous.Cells[i]);
            sources.Remove(sourceId);
        }

        private sealed class MaskBuffer
        {
            internal int[] Cells;
            internal int Length;
            internal MaskBuffer(int[] cells) { Cells = cells; }
        }

        private void AddCell(int cell)
        {
            if (coverage[cell]++ == 0)
            {
                explored[cell] = true;
                MarkDirty(cell);
            }
        }

        private void RemoveCell(int cell)
        {
            if (--coverage[cell] == 0) MarkDirty(cell);
        }

        private void MarkDirty(int cell)
        {
            if (dirtyFlags[cell]) return;
            dirtyFlags[cell] = true;
            dirty.Enqueue(cell);
        }

        // Budgeted consumption for a later renderer; reused destination owned by caller.
        // FIFO prevents frequently changing cells from starving older dirty cells.
        internal int DrainDirty(List<int> destination, int budget)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget));
            int n = Math.Min(budget, dirty.Count);
            for (int i = 0; i < n; i++)
            {
                int cell = dirty.Dequeue();
                destination.Add(cell);
                dirtyFlags[cell] = false;
            }
            return n;
        }
    }
}
