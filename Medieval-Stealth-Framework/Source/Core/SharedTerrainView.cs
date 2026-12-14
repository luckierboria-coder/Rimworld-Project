using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // Read-time union of own and directly allied grids. Never copies allied
    // source masks or grants access to an ally's historical exploration.
    internal sealed class SharedTerrainView
    {
        internal FactionVisibilityGrid Owner { get; }
        private readonly List<FactionVisibilityGrid> allies = new();
        private readonly Dictionary<FactionVisibilityGrid, int> importCursor = new();
        private readonly List<FactionVisibilityGrid> removed = new();
        private int dirtyCursor, importNext;
        internal long Revision { get; private set; }

        internal SharedTerrainView(FactionVisibilityGrid owner) =>
            Owner = owner ?? throw new ArgumentNullException(nameof(owner));

        internal void SetAllies(IReadOnlyList<FactionVisibilityGrid> next)
        {
            bool same = next.Count == allies.Count;
            if (same)
                for (int i = 0; i < next.Count; i++)
                    if (next[i] != allies[i]) { same = false; break; }
            if (same) return;
            removed.Clear();
            foreach (var existing in allies)
            {
                bool keep = false;
                for (int i = 0; i < next.Count; i++)
                    if (next[i] == existing) { keep = true; break; }
                if (!keep) removed.Add(existing);
            }
            foreach (var grid in removed) importCursor.Remove(grid);
            for (int i = 0; i < next.Count; i++)
            {
                var grid = next[i];
                if (grid == Owner || grid.CellCount != Owner.CellCount)
                    throw new ArgumentException("Invalid allied grid.");
                if (!allies.Contains(grid)) importCursor[grid] = 0;
            }
            allies.Clear();
            for (int i = 0; i < next.Count; i++) allies.Add(next[i]);
            dirtyCursor = importNext = 0;
            Revision++;
        }

        internal bool IsVisible(int cell)
        {
            if (Owner.IsVisible(cell)) return true;
            foreach (var grid in allies)
                if (grid.IsVisible(cell)) return true;
            return false;
        }

        // This memory is the owner's, not the ally's historical bitset.
        internal bool IsExplored(int cell) => Owner.IsExplored(cell);

        // Called only from an authorized mask build. Capture all currently
        // seen cells, including transient sight between renderer frames.
        internal void RememberMask(FactionVisibilityGrid source, List<int> cells)
        {
            if (!allies.Contains(source)) return;
            for (int i = 0; i < cells.Count; i++) Owner.MarkExplored(cells[i]);
        }

        // Newly shared pre-existing coverage is imported incrementally, not
        // copied from the ally's old exploration or scanned all in one tick.
        internal int ImportVisible(int budget)
        {
            int spent = 0, visits = 0;
            while (spent < budget && visits < allies.Count && importCursor.Count > 0)
            {
                if (importNext >= allies.Count) importNext = 0;
                var grid = allies[importNext++];
                visits++;
                if (!importCursor.TryGetValue(grid, out int start)) continue;
                int count = Math.Min(budget - spent, Math.Min(256, grid.CellCount - start));
                for (int i = start; i < start + count; i++)
                    if (grid.IsVisible(i)) Owner.MarkExplored(i);
                spent += count;
                start += count;
                if (start == grid.CellCount) importCursor.Remove(grid);
                else importCursor[grid] = start;
            }
            return spent;
        }

        // Total dirty budget across all grids. Rotation prevents a busy ally
        // from consuming the owner's entire update allowance.
        internal int DrainDirty(List<int> destination, int budget)
        {
            int grids = allies.Count + 1, spent = 0;
            for (int visited = 0; visited < grids && spent < budget; visited++)
            {
                if (dirtyCursor >= grids) dirtyCursor = 0;
                var grid = dirtyCursor == 0 ? Owner : allies[dirtyCursor - 1];
                dirtyCursor++;
                int slice = Math.Min(budget - spent, Math.Max(1, budget / grids));
                spent += grid.DrainDirty(destination, slice);
            }
            return spent;
        }
    }
}
