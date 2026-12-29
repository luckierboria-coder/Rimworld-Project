using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // Sparse spatial index. A pawn occupies exactly one bucket; movement within
    // the bucket only updates its cell. Caller owns main-thread lifecycle.
    internal sealed class LocalPawnIndex<T> where T : class
    {
        private readonly int width, height, size, columns;
        private readonly Dictionary<int, List<Entry>> buckets = new Dictionary<int, List<Entry>>();
        private readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>();

        internal LocalPawnIndex(int width, int height, int bucketSize)
        {
            if (width <= 0 || height <= 0 || bucketSize <= 0) throw new ArgumentOutOfRangeException();
            this.width = width; this.height = height; size = bucketSize;
            columns = (width - 1) / size + 1;
        }
        internal int Count => entries.Count;
        private int Bucket(int x, int z) => (z / size) * columns + x / size;
        internal void Upsert(int id, int x, int z, T item)
        {
            if ((uint)x >= (uint)width || (uint)z >= (uint)height || item == null)
                throw new ArgumentException("Invalid indexed pawn.");
            int key = Bucket(x, z);
            if (entries.TryGetValue(id, out var entry))
            {
                entry.X = x; entry.Z = z; entry.Item = item;
                if (entry.Key == key) return;
                Detach(entry);
            }
            else
            {
                entry = new Entry { X = x, Z = z, Item = item };
                entries.Add(id, entry);
            }
            if (!buckets.TryGetValue(key, out var bucket))
                buckets.Add(key, bucket = new List<Entry>());
            entry.Key = key; entry.Slot = bucket.Count;
            bucket.Add(entry);
        }
        internal void Remove(int id)
        {
            if (!entries.Remove(id, out var entry)) return;
            Detach(entry);
        }
        private void Detach(Entry entry)
        {
            var bucket = buckets[entry.Key];
            int last = bucket.Count - 1;
            if (entry.Slot != last)
            {
                var moved = bucket[last];
                bucket[entry.Slot] = moved;
                moved.Slot = entry.Slot;
            }
            bucket.RemoveAt(last);
            if (bucket.Count == 0) buckets.Remove(entry.Key);
        }

        // A bounded radius limits the number of buckets, not their occupancy.
        // Dense encounters still require a separate pair-work budget.
        internal void Query(int x, int z, int radius, List<T> output)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if ((uint)x >= (uint)width || (uint)z >= (uint)height || radius < 0 || radius > 512)
                throw new ArgumentOutOfRangeException();
            output.Clear();
            int minX = Math.Max(0, x - radius) / size;
            int maxX = Math.Min(width - 1, x + radius) / size;
            int minZ = Math.Max(0, z - radius) / size;
            int maxZ = Math.Min(height - 1, z + radius) / size;
            long r2 = (long)radius * radius;
            for (int bz = minZ; bz <= maxZ; bz++)
            for (int bx = minX; bx <= maxX; bx++)
            {
                if (!buckets.TryGetValue(bz * columns + bx, out var bucket)) continue;
                for (int i = 0; i < bucket.Count; i++)
                {
                    var e = bucket[i];
                    long dx = e.X - (long)x, dz = e.Z - (long)z;
                    if (dx * dx + dz * dz <= r2) output.Add(e.Item);
                }
            }
        }
        // Event-only capped lookup; limits examined entries, not just output size.
        // Dense buckets can truncate a sound event, deliberately favoring bounded work.
        internal void QueryBounded(int x, int z, int radius, int maxExamined, List<T> output)
        {
            output.Clear();
            if ((uint)x >= (uint)width || (uint)z >= (uint)height ||
                radius < 0 || radius > 512 || maxExamined <= 0) return;
            int minX = Math.Max(0, x - radius) / size;
            int maxX = Math.Min(width - 1, x + radius) / size;
            int minZ = Math.Max(0, z - radius) / size;
            int maxZ = Math.Min(height - 1, z + radius) / size;
            long r2 = (long)radius * radius;
            int examined = 0;
            for (int bz = minZ; bz <= maxZ; bz++)
            for (int bx = minX; bx <= maxX; bx++)
            {
                if (!buckets.TryGetValue(bz * columns + bx, out var bucket)) continue;
                for (int i = 0; i < bucket.Count; i++)
                {
                    if (examined++ >= maxExamined) return;
                    var e = bucket[i];
                    long dx = e.X - (long)x, dz = e.Z - (long)z;
                    if (dx * dx + dz * dz <= r2) output.Add(e.Item);
                }
            }
        }

        // One cursor per persistent observer. Absolute bucket coordinates survive
        // small origin/radius changes; no retained candidate list or Pawn reference.
        internal struct QueryCursor
        {
            internal bool Initialized;
            internal int BucketX, BucketZ, Slot;
        }

        // Unlike a truncated scan from bucket zero, this advances through dense
        // buckets between samples. Bound both examined entries and visited
        // buckets, and stop at the pair budget rather than discarding a tail.
        // Swap-removal can change slots between calls; the next sweep revisits
        // them. This is eventual coverage for a stable index, not a snapshot.
        internal int QueryRotating(int x, int z, int radius, int maxExamined,
            int maxBuckets, int maxResults, ref QueryCursor cursor, List<T> output,
            out int visitedBuckets)
        {
            output.Clear();
            visitedBuckets = 0;
            if ((uint)x >= (uint)width || (uint)z >= (uint)height ||
                radius < 0 || radius > 512 || maxExamined <= 0 ||
                maxBuckets <= 0 || maxResults <= 0) return 0;

            int minX = Math.Max(0, x - radius) / size;
            int maxX = Math.Min(width - 1, x + radius) / size;
            int minZ = Math.Max(0, z - radius) / size;
            int maxZ = Math.Min(height - 1, z + radius) / size;
            if (!cursor.Initialized || cursor.BucketX < minX || cursor.BucketX > maxX ||
                cursor.BucketZ < minZ || cursor.BucketZ > maxZ)
            {
                cursor.Initialized = true;
                cursor.BucketX = minX;
                cursor.BucketZ = minZ;
                cursor.Slot = 0;
            }

            int limit = Math.Min(maxBuckets, (maxX - minX + 1) * (maxZ - minZ + 1));
            long r2 = (long)radius * radius;
            int examined = 0;
            while (visitedBuckets < limit && examined < maxExamined && output.Count < maxResults)
            {
                visitedBuckets++;
                if (buckets.TryGetValue(cursor.BucketZ * columns + cursor.BucketX, out var bucket))
                {
                    // A moved/removed entry may shrink this bucket. Advance if
                    // the saved offset is now past its end.
                    cursor.Slot = Math.Max(0, cursor.Slot);
                    while (cursor.Slot < bucket.Count && examined < maxExamined &&
                        output.Count < maxResults)
                    {
                        var e = bucket[cursor.Slot++];
                        examined++;
                        long dx = e.X - (long)x, dz = e.Z - (long)z;
                        if (dx * dx + dz * dz <= r2) output.Add(e.Item);
                    }
                    if (cursor.Slot < bucket.Count) break;
                }
                cursor.Slot = 0;
                if (++cursor.BucketX > maxX)
                {
                    cursor.BucketX = minX;
                    if (++cursor.BucketZ > maxZ) cursor.BucketZ = minZ;
                }
            }
            return examined;
        }

        private sealed class Entry
        {
            internal int X, Z, Key, Slot;
            internal T Item;
        }
    }
}
