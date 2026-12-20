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
        private const int InvalidationChunkSize = 32;
        private readonly Dictionary<int, HashSet<int>> ordinaryInvalidation = new();
        private readonly Dictionary<int, HashSet<int>> hardInvalidation = new();
        private readonly int invalidationColumns;
        internal long InvalidationCandidateChecks { get; private set; }

        internal MapSightRegistry(int width, int height, bool[] initialOpacity, bool[] initialHardOpacity = null)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            int count = checked(width * height);
            if (initialOpacity == null || initialOpacity.Length != count)
                throw new ArgumentException("Opacity grid must match map dimensions.", nameof(initialOpacity));
            this.width = width;
            this.height = height;
            invalidationColumns = (width - 1) / InvalidationChunkSize + 1;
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
        // Borrowed scratch list; synchronous observers must not retain or mutate it.
        internal Action<int, FactionVisibilityGrid, List<int>> MaskBuilt { get; set; }
        // Explicit (non-disk) sources such as telescopes are recomputed by their
        // owner. Opacity changes only notify the owner; they never enter the
        // shadowcasting dirty queue.
        internal Action<int> ExplicitSourceInvalidated { get; set; }
        // Read-only opacity views for external geometry policies. Callers must
        // not mutate the returned arrays.
        internal bool[] OrdinaryOpacity => opaque;
        internal bool[] HardOpacity => hardOpaque;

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

        internal bool HasCurrentMask(int sourceId, int factionId, int x, int z, int radius,
            bool penetrateWalls, int facingSector = -1, int halfAngle = 180, int nearRadius = 0) =>
            sources.TryGetValue(sourceId, out var old) &&
            !old.Explicit && old.FactionId == factionId && old.X == x && old.Z == z &&
            old.Radius == radius && old.Penetrates == penetrateWalls &&
            old.Facing == facingSector && old.HalfAngle == halfAngle &&
            old.NearRadius == nearRadius && old.DirtyNode == null;

        // Runtime scheduler uses one independent budget per source class.
        // A deferred rebuild never counts as a fresh geometry sample.
        internal bool TryUpsert(int sourceId, int factionId, int x, int z, int radius,
            bool penetrateWalls, MaskWorkBudget budget, int facingSector = -1,
            int halfAngle = 180, int nearRadius = 0)
        {
            if (budget == null) throw new ArgumentNullException(nameof(budget));
            if (HasCurrentMask(sourceId, factionId, x, z, radius, penetrateWalls,
                facingSector, halfAngle, nearRadius)) return true;
            sources.TryGetValue(sourceId, out var previous);
            // Turning or changing only the view cone reuses the cached full
            // mask and never rescans the map, so charge the linear filter cost
            // instead of a full shadowcast rebuild.
            bool coneOnly = previous != null && !previous.Explicit && previous.DirtyNode == null && previous.FullValid &&
                previous.FactionId == factionId && previous.X == x && previous.Z == z &&
                previous.Radius == radius && previous.Penetrates == penetrateWalls;
            int cost = coneOnly ? Math.Max(1, previous.FullLength)
                : MaskWorkBudget.Estimate(radius, previous?.Radius ?? -1);
            if (!budget.TrySpend(cost))
            {
                // Do not leave an old faction's contribution after a known
                // ownership transfer. Removal is not a mask build.
                if (previous != null && previous.FactionId != factionId) Remove(sourceId);
                Diagnostics?.Add(PerfCounter.MaskBuildDeferrals);
                return false;
            }
            Diagnostics?.Add(PerfCounter.MaskWorkUnits, cost);
            Upsert(sourceId, factionId, x, z, radius, penetrateWalls, facingSector, halfAngle, nearRadius);
            return true;
        }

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
                !old.Explicit && old.FactionId == factionId && old.X == x && old.Z == z &&
                old.Radius == radius && old.Penetrates == penetrateWalls && old.Facing == facingSector && old.HalfAngle == halfAngle && old.NearRadius == nearRadius && old.DirtyNode == null)
                return;

            using var timing = Diagnostics?.Measure(PerfPhase.MaskBuild) ?? default;
            Diagnostics?.Add(PerfCounter.MaskBuilds);
            Source source = old;
            if (source == null)
                source = new Source(factionId, x, z, radius, penetrateWalls)
                { Facing = facingSector, HalfAngle = halfAngle, NearRadius = nearRadius };
            bool reusedFullMask = old != null && !old.Explicit && old.DirtyNode == null && old.FullValid &&
                old.FullX == x && old.FullZ == z && old.FullRadius == radius &&
                old.FullPenetrates == penetrateWalls;
            if (reusedFullMask)
            {
                // Turning or changing only the view cone never re-runs
                // shadowcasting or sorting; filter the cached sorted full mask.
                scratch.Clear();
                int[] full = old.FullMask;
                int count = old.FullLength;
                if (facingSector >= 0 && halfAngle < 180)
                {
                    double direction = facingSector * (Math.PI / 8);
                    double fx = Math.Sin(direction), fz = Math.Cos(direction);
                    double cosine = Math.Cos(halfAngle * (Math.PI / 180));
                    int near2 = nearRadius * nearRadius;
                    for (int i = 0; i < count; i++)
                    {
                        int cell = full[i];
                        int dx = cell % width - x, dz = cell / width - z;
                        int d2 = dx * dx + dz * dz;
                        if (d2 <= near2 || dx * fx + dz * fz + 1e-9 >= cosine * Math.Sqrt(d2))
                            scratch.Add(cell);
                    }
                }
                else
                {
                    for (int i = 0; i < count; i++) scratch.Add(full[i]);
                }
            }
            else
            {
                if (penetrateWalls && hardOpaque[z * width + x]) scratch.Clear();
                else scanner.Build(x, z, radius, penetrateWalls ? hardOpaque : opaque, false, scratch);
                // Hard cells themselves are excluded for elevated reconnaissance.
                if (penetrateWalls)
                {
                    int keptHard = 0;
                    for (int i = 0; i < scratch.Count; i++)
                    {
                        int cell = scratch[i];
                        if (!hardOpaque[cell]) scratch[keptHard++] = cell;
                    }
                    if (keptHard < scratch.Count) scratch.RemoveRange(keptHard, scratch.Count - keptHard);
                }
                StoreFullMask(source, scratch, x, z, radius, penetrateWalls);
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
            }
            MaskBuildCount++;
            var grid = GridFor(factionId);
            // Use the existing scratch list without allocating a second temporary mask.
            grid.ReplaceSource(sourceId, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(scratch));
            MaskBuilt?.Invoke(factionId, grid, scratch);
            if (old != null)
            {
                if (old.FactionId != factionId)
                    GridFor(old.FactionId).RemoveSource(sourceId);
                Unqueue(old);
                bool boundsChanged = old.X != x || old.Z != z ||
                    old.Radius != radius || old.Penetrates != penetrateWalls;
                if (boundsChanged) IndexBounds(sourceId, old, false);
                old.FactionId = factionId;
                old.X = x; old.Z = z; old.Radius = radius; old.Penetrates = penetrateWalls;
                old.Facing = facingSector; old.HalfAngle = halfAngle; old.NearRadius = nearRadius;
                old.Explicit = false;
                if (boundsChanged) IndexBounds(sourceId, old, true);
            }
            else
            {
                sources.Add(sourceId, source);
                IndexBounds(sourceId, source, true);
            }
        }

        // Explicit source registration for non-disk masks (telescope regions).
        // Cells must be sorted and unique; unchanged cells incur no coverage
        // writes. Bounds (x, z, radius) describe a square covering both the
        // observer origin and the observed region for local invalidation only.
        internal void UpsertCells(int sourceId, int factionId, int x, int z, int radius,
            bool penetrateWalls, List<int> cells)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            if ((uint)x >= (uint)width || (uint)z >= (uint)height)
                throw new ArgumentOutOfRangeException("Origin");
            if (radius < 0 || radius > SightMaskBuilder.MaxRadius)
                throw new ArgumentOutOfRangeException(nameof(radius));
            using var timing = Diagnostics?.Measure(PerfPhase.MaskBuild) ?? default;
            Diagnostics?.Add(PerfCounter.MaskBuilds);
            MaskBuildCount++;
            var grid = GridFor(factionId);
            grid.ReplaceSource(sourceId, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(cells));
            if (sources.TryGetValue(sourceId, out var old))
            {
                if (old.FactionId != factionId)
                {
                    GridFor(old.FactionId).RemoveSource(sourceId);
                    Unqueue(old);
                    IndexBounds(sourceId, old, false);
                    old.FactionId = factionId;
                    old.X = x; old.Z = z; old.Radius = radius; old.Penetrates = penetrateWalls;
                    old.Facing = -1; old.HalfAngle = 180; old.NearRadius = 0; old.Explicit = true;
                    IndexBounds(sourceId, old, true);
                }
                else
                {
                    bool boundsChanged = old.X != x || old.Z != z ||
                        old.Radius != radius || old.Penetrates != penetrateWalls;
                    Unqueue(old);
                    if (boundsChanged) IndexBounds(sourceId, old, false);
                    old.X = x; old.Z = z; old.Radius = radius; old.Penetrates = penetrateWalls;
                    old.Facing = -1; old.HalfAngle = 180; old.NearRadius = 0; old.Explicit = true;
                    if (boundsChanged) IndexBounds(sourceId, old, true);
                }
            }
            else
            {
                var source = new Source(factionId, x, z, radius, penetrateWalls)
                { Facing = -1, HalfAngle = 180, NearRadius = 0, Explicit = true };
                sources.Add(sourceId, source);
                IndexBounds(sourceId, source, true);
            }
            MaskBuilt?.Invoke(factionId, grid, cells);
        }

        private static void StoreFullMask(Source source, List<int> full, int x, int z, int radius, bool penetrates)
        {
            int count = full.Count;
            if (source.FullMask == null || source.FullMask.Length < count)
                source.FullMask = count == 0 ? Array.Empty<int>() : new int[count];
            if (count > 0) full.CopyTo(source.FullMask);
            source.FullLength = count;
            source.FullX = x;
            source.FullZ = z;
            source.FullRadius = radius;
            source.FullPenetrates = penetrates;
            source.FullValid = true;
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
            IndexBounds(sourceId, source, false);
            GridFor(source.FactionId).RemoveSource(sourceId);
            sources.Remove(sourceId);
        }

        // Building/door lifecycle integration will supply these updates. Only
        // overlapping ordinary sources are invalidated; penetrating towers
        // depend on the separate hard-opacity array. An actual change, not a repeated event,
        // creates work. Candidate enumeration is local to the changed chunk.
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

        private (int minX, int maxX, int minZ, int maxZ) Bounds(Source source) =>
            (Math.Max(0, source.X - source.Radius) / InvalidationChunkSize,
             Math.Min(width - 1, source.X + source.Radius) / InvalidationChunkSize,
             Math.Max(0, source.Z - source.Radius) / InvalidationChunkSize,
             Math.Min(height - 1, source.Z + source.Radius) / InvalidationChunkSize);

        private void IndexBounds(int id, Source source, bool add)
        {
            var index = source.Penetrates ? hardInvalidation : ordinaryInvalidation;
            var bounds = Bounds(source);
            for (int z = bounds.minZ; z <= bounds.maxZ; z++)
            for (int x = bounds.minX; x <= bounds.maxX; x++)
            {
                int key = z * invalidationColumns + x;
                if (add)
                {
                    if (!index.TryGetValue(key, out var bucket))
                        index.Add(key, bucket = new HashSet<int>());
                    bucket.Add(id);
                }
                else if (index.TryGetValue(key, out var bucket))
                {
                    bucket.Remove(id);
                    if (bucket.Count == 0) index.Remove(key);
                }
            }
        }

        private void Invalidate(int x, int z, bool hard)
        {
            var index = hard ? hardInvalidation : ordinaryInvalidation;
            int key = (z / InvalidationChunkSize) * invalidationColumns +
                x / InvalidationChunkSize;
            if (!index.TryGetValue(key, out var candidates)) return;
            InvalidationCandidateChecks += candidates.Count;
            Diagnostics?.Add(PerfCounter.OpacitySourceCandidates, candidates.Count);
            foreach (int id in candidates)
            {
                var source = sources[id];
                if (source.Explicit)
                {
                    long ex = x - (long)source.X, ez = z - (long)source.Z;
                    if (Math.Abs(ex) <= source.Radius && Math.Abs(ez) <= source.Radius)
                        ExplicitSourceInvalidated?.Invoke(id);
                    continue;
                }
                if (source.DirtyNode != null) continue;
                long dx = x - (long)source.X, dz = z - (long)source.Z;
                if (Math.Abs(dx) <= source.Radius && Math.Abs(dz) <= source.Radius)
                {
                    source.DirtyNode = dirty.AddLast(id);
                    Diagnostics?.Add(PerfCounter.OpacitySourcesQueued);
                }
            }
        }

        // A bound in sources, not milliseconds. Integrating code must also cap
        // configured radius and enforce a suitable tick scheduling budget.
        internal int RefreshDirty(int budget, MaskWorkBudget work = null)
        {
            if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget));
            int done = 0;
            while (done < budget && dirty.First != null)
            {
                int id = dirty.First.Value;
                var source = sources[id];
                if (work == null)
                    Upsert(id, source.FactionId, source.X, source.Z, source.Radius,
                        source.Penetrates, source.Facing, source.HalfAngle, source.NearRadius);
                else if (!TryUpsert(id, source.FactionId, source.X, source.Z, source.Radius,
                    source.Penetrates, work, source.Facing, source.HalfAngle, source.NearRadius))
                    break; // leave FIFO head for the next tick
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
            internal bool Explicit;
            internal LinkedListNode<int> DirtyNode;
            internal int[] FullMask = Array.Empty<int>();
            internal int FullLength, FullX, FullZ, FullRadius;
            internal bool FullPenetrates, FullValid;
            internal Source(int factionId, int x, int z, int radius, bool penetrates)
            {
                FactionId = factionId; X = x; Z = z; Radius = radius; Penetrates = penetrates;
            }
        }
    }
}
