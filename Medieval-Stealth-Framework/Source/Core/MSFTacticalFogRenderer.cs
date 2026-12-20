using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    // Independent tactical overlay. All Unity work runs on the main thread.
    // Fixed quad geometry per chunk; only vertex colors change on dirty chunks.
    // It intentionally does not replace the original FogGrid or SectionLayers.
    internal sealed class MSFTacticalFogRenderer : IDisposable
    {
        private readonly Map map;
        private readonly FogChunkQueue queue;
        private readonly Chunk[] chunks;
        private readonly int columns, chunkSize;
        internal int PendingChunks => queue.Pending;
        private readonly List<int> dirtyCells = new List<int>();
        private byte lastKnownAlpha;
        private bool initialized;
        private bool suspended;
        private int auditChunk;
        private int auditFrame;
        private SharedTerrainView lastView;
        private long lastRevision = -1;

        internal MSFTacticalFogRenderer(Map map)
        {
            this.map = map;
            chunkSize = 16;
            queue = new FogChunkQueue(map.Size.x, map.Size.z, chunkSize);
            columns = queue.Columns;
            chunks = new Chunk[queue.Count];
        }

        internal void Update(SharedTerrainView grid, byte knownAlpha, int cellBudget, int chunkBudget)
        {
            // Vanilla fog rendering disabled: skip all per-frame overlay work.
            // Resuming rebuilds visible chunks through the normal MarkAll path.
            if (!DebugViewSettings.drawFog)
            {
                suspended = true;
                return;
            }
            if (suspended)
            {
                suspended = false;
                initialized = false;
            }
            if (!initialized || lastKnownAlpha != knownAlpha ||
                lastView != grid || lastRevision != grid.Revision)
            {
                initialized = true;
                lastKnownAlpha = knownAlpha;
                lastView = grid;
                lastRevision = grid.Revision;
                queue.MarkAll();
            }
            dirtyCells.Clear();
            grid.DrainDirty(dirtyCells, cellBudget);
            for (int i = 0; i < dirtyCells.Count; i++)
                queue.MarkCell(dirtyCells[i]);

            // Restrict refresh and vanilla-fog auditing to chunks that can be
            // drawn by the current camera view. Off-screen dirty chunks keep
            // their queued flag and are refreshed when the camera reaches them.
            var view = Find.CameraDriver.CurrentViewRect;
            const int margin = 2;
            int minX = Math.Max(0, view.minX - margin), maxX = Math.Min(map.Size.x - 1, view.maxX + margin);
            int minZ = Math.Max(0, view.minZ - margin), maxZ = Math.Min(map.Size.z - 1, view.maxZ + margin);
            int minCX = minX / chunkSize, maxCX = maxX / chunkSize;
            int minCZ = minZ / chunkSize, maxCZ = maxZ / chunkSize;
            if (minCX > maxCX || minCZ > maxCZ) return;
            int spanX = maxCX - minCX + 1, spanZ = maxCZ - minCZ + 1;
            int visibleChunks = spanX * spanZ;
            // Vanilla fog may change without a coverage transition. Audit one
            // visible chunk every few frames instead of forcing a refresh each frame.
            if (++auditFrame >= 30)
            {
                auditFrame = 0;
                int pick = auditChunk++ % visibleChunks;
                if (auditChunk >= 1000000) auditChunk = 0;
                queue.MarkChunk((minCZ + pick / spanX) * columns + minCX + pick % spanX);
            }

            int budget = chunkBudget;
            int limit = Math.Min(queue.Pending, Math.Max(chunkBudget * 8, 32));
            int rotated = 0;
            while (budget > 0 && rotated < limit && queue.TryTake(out int id))
            {
                int cx = id % columns, cz = id / columns;
                if (cx < minCX || cx > maxCX || cz < minCZ || cz > maxCZ)
                {
                    queue.MarkChunk(id);
                    rotated++;
                    continue;
                }
                Refresh(id, grid, knownAlpha);
                budget--;
            }
        }

        private void Refresh(int id, SharedTerrainView grid, byte knownAlpha)
        {
            queue.Bounds(id, out int x, out int z, out int w, out int h);
            var chunk = chunks[id] ?? (chunks[id] = new Chunk(x, z, w, h));
            bool changed = !chunk.HasColors;
            bool anyFog = false;
            int n = 0;
            for (int dz = 0; dz < h; dz++)
            for (int dx = 0; dx < w; dx++, n++)
            {
                int index = (z + dz) * map.Size.x + x + dx;
                bool visible = grid.IsVisible(index);
                if (visible) grid.Owner.MarkExplored(index);
                byte alpha = FogChunkQueue.Alpha(map.fogGrid.IsFogged(index),
                    visible, grid.IsExplored(index), knownAlpha);
                anyFog |= alpha != 0;
                if (chunk.HasColors && chunk.Alphas[n] == alpha) continue;
                changed = true;
                chunk.Alphas[n] = alpha;
                var color = new Color32(255, 255, 255, alpha);
                int v = n * 4;
                chunk.Colors[v] = chunk.Colors[v + 1] = chunk.Colors[v + 2] = chunk.Colors[v + 3] = color;
            }
            chunk.HasColors = true;
            chunk.AnyFog = anyFog;
            if (anyFog && chunk.Mesh == null)
            {
                chunk.CreateMesh();
                changed = true;
            }
            // A hidden chunk may change before it becomes visible again.
            // Upload to an existing mesh even when all alphas become zero.
            if (changed && chunk.Mesh != null) chunk.Mesh.colors32 = chunk.Colors;
        }

        internal void Draw()
        {
            if (!DebugViewSettings.drawFog) return;
            // Draw only intersecting chunks. No per-cell visibility read here.
            var view = Find.CameraDriver.CurrentViewRect;
            for (int i = 0; i < chunks.Length; i++)
            {
                var c = chunks[i];
                if (c == null || !c.AnyFog || c.Mesh == null ||
                    c.X > view.maxX || c.Z > view.maxZ ||
                    c.X + c.W - 1 < view.minX || c.Z + c.H - 1 < view.minZ) continue;
                Graphics.DrawMesh(c.Mesh, Matrix4x4.identity, MatBases.FogOfWar, 0);
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < chunks.Length; i++)
            {
                if (chunks[i]?.Mesh != null) UnityEngine.Object.Destroy(chunks[i].Mesh);
                chunks[i] = null;
            }
        }

        private sealed class Chunk
        {
            internal readonly int X, Z, W, H;
            internal readonly byte[] Alphas;
            internal readonly Color32[] Colors;
            internal bool HasColors, AnyFog;
            internal Mesh Mesh;
            internal Chunk(int x, int z, int w, int h)
            {
                X = x; Z = z; W = w; H = h;
                Alphas = new byte[w * h];
                Colors = new Color32[w * h * 4];
            }

            internal void CreateMesh()
            {
                var verts = new Vector3[Colors.Length];
                var tris = new int[W * H * 6];
                float y = AltitudeLayer.FogOfWar.AltitudeFor();
                int cell = 0;
                for (int z = Z; z < Z + H; z++)
                for (int x = X; x < X + W; x++, cell++)
                {
                    int v = cell * 4, t = cell * 6;
                    verts[v] = new Vector3(x, y, z);
                    verts[v + 1] = new Vector3(x, y, z + 1);
                    verts[v + 2] = new Vector3(x + 1, y, z + 1);
                    verts[v + 3] = new Vector3(x + 1, y, z);
                    tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                    tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
                }
                Mesh = new Mesh { name = "MFSF tactical fog chunk" };
                Mesh.MarkDynamic();
                Mesh.vertices = verts;
                Mesh.triangles = tris;
                Mesh.RecalculateBounds();
            }
        }
    }
}
