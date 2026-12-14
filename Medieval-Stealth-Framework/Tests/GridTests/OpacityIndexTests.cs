using MedievalStealth;

internal static class OpacityIndexTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var map = new MapSightRegistry(256, 256, new bool[256 * 256]);
        map.Upsert(1, 1, 15, 15, 2, false);
        map.Upsert(2, 1, 15, 15, 2, true);
        for (int i = 0; i < 500; i++)
            map.Upsert(i + 10, 1, 200, 200, 2, false);
        long before = map.InvalidationCandidateChecks;
        map.SetOpaque(16, 16, true);
        Check(map.PendingOpacityRefreshes == 1, "Boundary chunk and class isolation");
        Check(map.InvalidationCandidateChecks - before == 1, "Distant 500 sources never enumerated");
        map.RefreshDirty(1);
        map.Upsert(1, 1, 100, 100, 3, false);
        map.SetOpaque(16, 16, false);
        Check(map.PendingOpacityRefreshes == 0, "Old bounds removed on movement");
        map.SetOpaque(102, 102, true);
        Check(map.PendingOpacityRefreshes == 1, "New bounds indexed");
        map.Upsert(1, 1, 100, 100, 3, true);
        Check(map.PendingOpacityRefreshes == 0, "Dirty source upsert coalesces");
        map.SetOpaque(102, 102, false);
        Check(map.PendingOpacityRefreshes == 0, "Old opacity class removed");
        map.SetHardOpaque(102, 102, true);
        Check(map.PendingOpacityRefreshes == 1, "Hard opacity class indexed");
        map.Remove(1);
        Check(map.PendingOpacityRefreshes == 0, "Removed source cancels queued refresh");
        map.SetHardOpaque(102, 102, false);
        Check(map.PendingOpacityRefreshes == 0, "No stale source after removal");
        var rng = new Random(144);
        var index = new MapSightRegistry(79, 73, new bool[79*73]);
        var sources = new Dictionary<int,(int x,int z,int radius,bool hard)>();
        var ordinary = new bool[79*73];
        var hard = new bool[79*73];
        for(int step=0;step<1200;step++)
        {
            int id=rng.Next(40);
            if(rng.Next(3)==0)
            {
                index.Remove(id); sources.Remove(id);
            }
            else
            {
                var spec=(x:rng.Next(79),z:rng.Next(73),radius:rng.Next(18),hard:rng.Next(2)==0);
                sources[id]=spec;
                index.Upsert(id,1,spec.x,spec.z,spec.radius,spec.hard);
            }
            int x=rng.Next(79), z=rng.Next(73);
            bool through=rng.Next(2)==0;
            var grid=through?hard:ordinary;
            grid[z*79+x]=!grid[z*79+x];
            if(through) index.SetHardOpaque(x,z,grid[z*79+x]);
            else index.SetOpaque(x,z,grid[z*79+x]);
            int expected=sources.Values.Count(v=>v.hard==through &&
                Math.Abs(v.x-x)<=v.radius && Math.Abs(v.z-z)<=v.radius);
            Check(index.PendingOpacityRefreshes==expected, "Invalidation differential " + step);
            index.RefreshDirty(int.MaxValue);
        }
        Console.WriteLine("MFSF opacity chunk index: boundary, lifecycle, class isolation, 1200 differential iterations passed.");
    }
}
