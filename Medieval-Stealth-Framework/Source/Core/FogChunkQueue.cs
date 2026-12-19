using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // Main-thread scheduler: coalesce changed cells into chunk IDs. No frame
    // allocations, no repeated whole-map invalidation for unchanged cells.
    internal sealed class FogChunkQueue
    {
        private readonly int width, height, size, columns;
        private readonly bool[] queued;
        private readonly Queue<int> pending = new Queue<int>();
        internal FogChunkQueue(int width, int height, int size)
        {
            if (width <= 0 || height <= 0 || size <= 0) throw new ArgumentOutOfRangeException();
            this.width = width; this.height = height; this.size = size;
            columns = (width - 1) / size + 1;
            queued = new bool[checked(columns * ((height - 1) / size + 1))];
        }
        internal int Count => queued.Length;
        internal int Pending => pending.Count;
        internal int Columns => columns;
        internal int Size => size;
        internal void MarkCell(int cell)
        {
            if ((uint)cell >= (uint)checked(width * height)) throw new ArgumentOutOfRangeException(nameof(cell));
            MarkChunk((cell / width / size) * columns + (cell % width / size));
        }
        internal void MarkChunk(int chunk)
        {
            if (queued[chunk]) return;
            queued[chunk] = true;
            pending.Enqueue(chunk);
        }
        internal void MarkAll()
        {
            for (int i = 0; i < Count; i++) MarkChunk(i);
        }
        internal bool TryTake(out int chunk)
        {
            if (!pending.TryDequeue(out chunk)) return false;
            queued[chunk] = false;
            return true;
        }
        internal void Bounds(int chunk, out int x, out int z, out int w, out int h)
        {
            if ((uint)chunk >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(chunk));
            x = chunk % columns * size; z = chunk / columns * size;
            w = Math.Min(size, width - x); h = Math.Min(size, height - z);
        }
        // Vanilla fog remains authoritative. The tactical overlay must not
        // paint a second layer over cells already obscured by the game.
        internal static byte Alpha(bool vanillaFog, bool visible, bool explored, byte knownAlpha) =>
            vanillaFog || visible ? (byte)0 : explored ? knownAlpha : (byte)255;
    }
}
