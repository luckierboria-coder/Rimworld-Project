using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    /// <summary>
    /// Pure-data map sight service, single-threaded. Integrates the sight-mask
    /// builder with faction coverage, source lifetime and local invalidation.
    /// Source geometry changes are synchronous; callers must budget moving-source
    /// updates. Opacity changes coalesce in a FIFO and use bounded refresh calls.
    /// </summary>
    internal sealed class MapSightRegistry
    {
        private readonly int width, height;
        private readonly bool[] opaque, hardOpaque;
        private readonly SightMaskBuilder scanner;
        private readonly List<int> scratch = new List<int>();
        private readonly Dictionary<int, FactionVisibilityGrid> factions = new Dictionary<int, FactionVisibilityGrid>();
        private readonly Dictionary<int, Source> sources = new Dictionary<int, Source>();
        private readonly LinkedList<int> dirty = new LinkedList<int>();

        internal MapSightRegistry(int width, int height, bool[] initialOpacity, bool[] initialHardOpacity = null)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            int count = checked(width * height);
            if (initialOpacity == null || initialOpacity.Length != count)
                throw new ArgumentException("Opacity grid must match map dimensions.", nameof(initialOpacity));
            this.width = width;
            this.height = height;
            opaque = (bool[])initialOpacity.Clone();
            if (initialHardOpacity != null && initialHardOpacity.Length != count)
                throw new ArgumentException("Hard opacity grid must match map dimensions.", nameof(initialHardOpacity));
            hardOpaque = initialHardOpacity == null ? new bool[count] : (bool[])initialHardOpacity.Clone();
            scanner = new SightMaskBuilder(width, height);
        }

        internal int SourceCount => sources.Count;
        internal int PendingOpacityRefreshes => dirty.Count;
        // Instrumentation for deterministic tests/profiling, not a gameplay counter.
        internal long MaskBuildCount { get; private set; }
        internal PerformanceDiagnostics Diagnostics { get; set; }

        internal FactionVisibilityGrid GridFor(int factionId)
        {
            if (!factions.TryGetValue(factionId, out var grid))
            {
                grid = new FactionVisibilityGrid(width, height);
                factions.Add(factionId, grid);
            }
            return grid;
        }

        // Read-only lookups must not allocate grids for factions with no sources.
        internal bool TryGetGrid(int factionId, out FactionVisibilityGrid grid) =>
            factions.TryGetValue(factionId, out grid);

        // ID must be unique across Pawn and building sources on this map.
        // Unchanged, non-invalidated sources do not scan or allocate.
        internal void Upsert(int sourceId, int factionId, int x, int z, int radius, bool penetrateWalls, int facingSector = -1, int halfAngle = 180, int nearRadius = 0)
        {
            if ((uint)x >= (uint)width || (uint)z >= (uint)height)
                throw new ArgumentOutOfRangeException("Origin");
            if (radius < 0 || radius > SightMaskBuilder.MaxRadius)
                throw new ArgumentOutOfRangeException(nameof(radius));

            if (facingSector < -1 || facingSector >= 16 || halfAngle < 0 || halfAngle > 180 || nearRadius < 0 || nearRadius > SightMaskBuilder.MaxRadius)
                throw new ArgumentOutOfRangeException("Sight direction");

            if (sources.TryGetValue(sourceId, out var old) &&
                old.FactionId == factionId && old.X == x && old.Z == z &&
                old.Radius == radius && old.Penetrates == penetrateWalls && old.Facing == facingSector && old.HalfAngle == halfAngle && old.NearRadius == nearRadius && old.DirtyNode == null)
                return;

            using var timing = Diagnostics?.Measure(PerfPhase.MaskBuild) ?? default;
            Diagnostics?.Add(PerfCounter.MaskBuilds);
            if (penetrateWalls && hardOpaque[z * width + x]) scratch.Clear();
            else scanner.Build(x, z, radius, penetrateWalls ? hardOpaque : opaque, false, scratch);
            // Hard cells themselves are excluded for elevated reconnaissance.
            if (penetrateWalls) scratch.RemoveAll(cell => hardOpaque[cell]);
            if (facingSector >= 0 && halfAngle < 180)
            {
                double direction = facingSector * (Math.PI / 8);
                double fx = Math.Sin(direction), fz = Math.Cos(direction);
                double cosine = Math.Cos(halfAngle * (Math.PI / 180));
                int kept = 0, near2 = nearRadius * nearRadius;
                for (int i = 0; i < scratch.Count; i++)
                {
                    int cell = scratch[i];
                    int dx = cell % width - x, dz = cell / width - z;
                    int d2 = dx * dx + dz * dz;
                    if (d2 <= near2 || dx * fx + dz * fz + 1e-9 >= cosine * Math.Sqrt(d2))
                        scratch[kept++] = cell;
                }
                if (kept < scratch.Count) scratch.RemoveRange(kept, scratch.Count - kept);
            }
            MaskBuildCount++;
            var grid = GridFor(factionId);
            // Use the existing scratch list without allocating a second temporary mask.
            grid.ReplaceSource(sourceId, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(scratch));
            if (old != null)
            {
                if (old.FactionId != factionId)
                    GridFor(old.FactionId).RemoveSource(sourceId);
                Unqueue(old);
                old.FactionId = factionId;
                old.X = x; old.Z = z; old.Radius = radius; old.Penetrates = penetrateWalls;
                old.Facing = facingSector; old.HalfAngle = halfAngle; old.NearRadius = nearRadius;
            }
            else
            {
                sources.Add(sourceId, new Source(factionId, x, z, radius, penetrateWalls) { Facing = facingSector, HalfAngle = halfAngle, NearRadius = nearRadius });
            }
        }

        // Reject stale origin/facing or opacity-invalidated masks for detection.
        // The renderer may still use budgeted faction coverage until refreshed.
        internal bool SourceSees(int sourceId, int x, int z, int facingSector, int cell)
        {
            return TrySourceSees(sourceId, x, z, facingSector, cell, out bool visible) && visible;
        }

        // Distinguish a valid negative mask from a missing/stale mask.
        internal bool TrySourceSees(int sourceId, int x, int z, int facingSector, int cell, out bool visible)
        {
            visible = false;
            if (!sources.TryGetValue(sourceId, out var source) ||
                source.X != x || source.Z != z || source.Facing != facingSector ||
                source.DirtyNode != null || !TryGetGrid(source.FactionId, out var grid)) return false;
            visible = grid.SourceContains(sourceId, cell);
            return true;
        }

        internal void Remove(int sourceId)
        {
            if (!sources.TryGetValue(sourceId, out var source)) return;
            Unqueue(source);
            GridFor(source.FactionId).RemoveSource(sourceId);
            sources.Remove(sourceId);
        }

        // Building/door lifecycle integration will supply these updates. Only
        // overlapping ordinary sources are invalidated; penetrating towers
        // depend on the separate hard-opacity array. An actual change, not a repeated event,
        // creates work. This O(active sources) operation is event driven.
        internal bool SetOpaque(int x, int z, bool value)
        {
            if ((uint)x >= (uint)width || (uint)z >= (uint)height)
                throw new ArgumentOutOfRangeException("Cell");
            int cell = z * width + x;
            if (opaque[cell] == value) return false;
            opaque[cell] = value;
            Invalidate(x, z, false);
            return true;
        }

        internal bool SetHardOpaque(int x, int z, bool value)
        {
            if ((uint)x >= (uint)width || (uint)z >= (uint)height)
                throw new ArgumentOutOfRangeException("Cell");
            int cell = z * width + x;
            if (hardOpaque[cell] == value) return false;
            hardOpaque[cell] = value;
            Invalidate(x, z, true);
            return true;
        }

        private void Invalidate(int x, int z, bool hard)
        {
            foreach (var pair in sources)
            {
                var source = pair.Value;
                if (source.Penetrates != hard || source.DirtyNode != null) continue;
                long dx = x - (long)source.X, dz = z - (long)source.Z;
                // Conservative square rather than circle: corner occluders used
                // by shadowcasting can lie outside the output disk.
                if (Math.Abs(dx) <= source.Radius && Math.Abs(dz) <= source.Radius)
                    source.DirtyNode = dirty.AddLast(pair.Key);
            }
        }

        // A bound in sources, not milliseconds. Integrating code must also cap
        // configured radius and enforce a suitable tick scheduling budget.
        internal int RefreshDirty(int budget)
        {
            if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget));
            int done = 0;
            while (done < budget && dirty.First != null)
            {
                int id = dirty.First.Value;
                var source = sources[id];
                Upsert(id, source.FactionId, source.X, source.Z, source.Radius, source.Penetrates, source.Facing, source.HalfAngle, source.NearRadius);
                done++;
            }
            return done;
        }

        private void Unqueue(Source source)
        {
            if (source.DirtyNode == null) return;
            dirty.Remove(source.DirtyNode);
            source.DirtyNode = null;
        }

        private sealed class Source
        {
            internal int FactionId, X, Z, Radius, Facing, HalfAngle, NearRadius;
            internal bool Penetrates;
            internal LinkedListNode<int> DirtyNode;
            internal Source(int factionId, int x, int z, int radius, bool penetrates)
            {
                FactionId = factionId; X = x; Z = z; Radius = radius; Penetrates = penetrates;
            }
        }
    }
}
