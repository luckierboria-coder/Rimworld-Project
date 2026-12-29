using MedievalStealth;

internal static class SightMaskTests
{
    private static void Require(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        const int w = 19, h = 15;
        var scan = new SightMaskBuilder(w, h);
        var opaque = new bool[w * h];
        var actual = new List<int>();
        var expected = new List<int>();

        // Independent Euclidean disk reference, including map edges and radius zero.
        for (int r = 0; r <= 12; r++)
        foreach (var (x, z) in new[] { (0, 0), (w - 1, h - 1), (9, 7), (0, 7) })
        {
            expected.Clear();
            for (int tz = 0; tz < h; tz++)
            for (int tx = 0; tx < w; tx++)
                if ((tx - x) * (tx - x) + (tz - z) * (tz - z) <= r * r)
                    expected.Add(tz * w + tx);
            scan.Build(x, z, r, null, true, actual);
            Require(expected.SequenceEqual(actual), "Penetrating disk differs from reference");
            scan.Build(x, z, r, opaque, false, actual);
            Require(expected.SequenceEqual(actual), "Open shadowcast differs from disk");
        }

        // Opaque wall is visible, but floor directly behind it is not.
        for (int z = 0; z < h; z++) opaque[z * w + 9] = true;
        scan.Build(6, 7, 10, opaque, false, actual);
        Require(actual.Contains(7 * w + 9), "Wall itself should be visible");
        Require(!actual.Any(i => i % w > 9), "Full wall must block floor behind it");
        scan.Build(6, 7, 10, opaque, true, actual);
        Require(actual.Contains(7 * w + 12), "Lookout/crow source must see across wall");

        // Integrate masks with overlapping faction coverage and removal.
        var grid = new FactionVisibilityGrid(w, h);
        int target = 7 * w + 12;
        grid.ReplaceSource(100, actual.ToArray());
        scan.Build(12, 7, 2, null, true, actual);
        grid.ReplaceSource(101, actual.ToArray());
        grid.RemoveSource(100);
        Require(grid.IsVisible(target), "Second tower must retain shared vision");
        grid.RemoveSource(101);
        Require(!grid.IsVisible(target) && grid.IsExplored(target),
            "Deactivation must withdraw current visibility, not exploration");

        // Symmetry for floor-to-floor visibility, deterministic random maps.
        // Opaque cells themselves need not have reciprocal visibility.
        var random = new Random(20261212);
        const int n = 11;
        var small = new SightMaskBuilder(n, n);
        var blockers = new bool[n * n];
        var masks = new HashSet<int>[n * n];
        for (int map = 0; map < 12; map++)
        {
            for (int i = 0; i < blockers.Length; i++)
                blockers[i] = random.Next(5) == 0;
            for (int i = 0; i < blockers.Length; i++)
            {
                if (blockers[i]) { masks[i] = null; continue; }
                small.Build(i % n, i / n, 7, blockers, false, actual);
                Require(actual.Count == actual.Distinct().Count(), "Duplicate cell");
                Require(actual.SequenceEqual(actual.OrderBy(v => v)), "Unsorted cell");
                masks[i] = actual.ToHashSet();
            }
            for (int a = 0; a < blockers.Length; a++)
            for (int b = a + 1; b < blockers.Length; b++)
                if (!blockers[a] && !blockers[b])
                    Require(masks[a].Contains(b) == masks[b].Contains(a),
                        $"Asymmetric floor sight on map {map}: {a}, {b}");
        }
        Console.WriteLine("MFSF sight masks: open-disk, wall, overlap, deactivation and symmetry checks passed.");
    }
}
