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
        private readonly List<int> dirty = new List<int>();
        private readonly Dictionary<int, int[]> sources = new Dictionary<int, int[]>();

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

        // Input must be sorted and unique. Copy to avoid caller mutation.
        // Validation precedes mutation; unchanged cells incur no coverage/dirty writes.
        internal void ReplaceSource(int sourceId, ReadOnlySpan<int> cells)
        {
            for (int i = 0; i < cells.Length; i++)
                if ((uint)cells[i] >= (uint)CellCount || (i > 0 && cells[i - 1] >= cells[i]))
                    throw new ArgumentException("Cells must be valid, sorted and unique.", nameof(cells));

            if (!sources.TryGetValue(sourceId, out int[] previous))
                previous = Array.Empty<int>();
            if (cells.SequenceEqual(previous.AsSpan())) return;
            int[] next = cells.ToArray();

            int a = 0, b = 0;
            while (a < previous.Length || b < next.Length)
            {
                if (b == next.Length || (a < previous.Length && previous[a] < next[b]))
                    RemoveCell(previous[a++]);
                else if (a == previous.Length || next[b] < previous[a])
                    AddCell(next[b++]);
                else { a++; b++; }
            }

            if (next.Length == 0) sources.Remove(sourceId);
            else sources[sourceId] = next;
        }

        internal void RemoveSource(int sourceId)
        {
            if (!sources.TryGetValue(sourceId, out int[] previous)) return;
            for (int i = 0; i < previous.Length; i++) RemoveCell(previous[i]);
            sources.Remove(sourceId);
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
            dirty.Add(cell);
        }

        // Budgeted consumption for a later renderer; reused destination owned by caller.
        // Pop from the end to avoid shifting remaining entries. Order is unspecified.
        internal int DrainDirty(List<int> destination, int budget)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget));
            int n = Math.Min(budget, dirty.Count);
            for (int i = 0; i < n; i++)
            {
                int last = dirty.Count - 1;
                int cell = dirty[last];
                destination.Add(cell);
                dirty.RemoveAt(last);
                dirtyFlags[cell] = false;
            }
            return n;
        }
    }
}
