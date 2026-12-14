using MedievalStealth;

internal static class RotatingCandidateTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var index = new LocalPawnIndex<object>(96, 96, 12);
        var expected = new HashSet<object>();
        var output = new List<object>();
        for (int i = 0; i < 1000; i++)
        {
            var item = new object();
            expected.Add(item);
            index.Upsert(i, 5, 5, item);
        }
        var cursor = new LocalPawnIndex<object>.QueryCursor();
        var seen = new HashSet<object>();
        for (int i = 0; i < 100; i++)
        {
            int examined = index.QueryRotating(5, 5, 5, 64, 8, 17, ref cursor, output, out int buckets);
            Check(examined <= 64 && buckets <= 8 && output.Count <= 17, "Dense query ceilings");
            foreach (var item in output) seen.Add(item);
        }
        Check(expected.SetEquals(seen), "Dense stable bucket eventually covered");

        var sparse = new LocalPawnIndex<object>(96, 96, 12);
        var edge = new object();
        sparse.Upsert(1, 90, 90, edge);
        cursor = default;
        seen.Clear();
        for (int i = 0; i < 64; i++)
        {
            int examined = sparse.QueryRotating(48, 48, 64, 3, 2, 3, ref cursor, output, out int buckets);
            Check(examined <= 3 && buckets <= 2 && output.Count <= 3, "Sparse bucket ceiling");
            foreach (var item in output) seen.Add(item);
        }
        Check(seen.Contains(edge), "Sparse distant bucket eventually reached");

        cursor = default;
        index.QueryRotating(5, 5, 5, 128, 8, 64, ref cursor, output, out _);
        for (int i = 0; i < 998; i++) index.Remove(i);
        index.Upsert(999, 90, 90, new object());
        for (int i = 0; i < 10; i++)
        {
            int examined = index.QueryRotating(5, 5, 5, 8, 4, 8, ref cursor, output, out int buckets);
            Check(examined <= 8 && buckets <= 4 && output.Count <= 1, "Mutated bucket safe");
        }
        var moved = new object();
        index.Upsert(999, 90, 90, moved);
        index.QueryRotating(90, 90, 1, 8, 4, 8, ref cursor, output, out _);
        Check(output.Contains(moved), "Cursor rebases when observer moves outside old window");
        Console.WriteLine("MFSF rotating candidate tests: dense, sparse, movement and removal passed.");
    }
}
