using MedievalStealth;

internal static class MapSightRegistryTests
{
    private static void Require(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        const int w = 21, h = 21;
        var map = new MapSightRegistry(w, h, new bool[w * h]);
        int enemyCell = 10 * w + 12;
        var player = map.GridFor(1);
        var enemy = map.GridFor(2);
        map.Upsert(10, 1, 8, 10, 7, false);
        Require(player.IsVisible(enemyCell) && !enemy.IsVisible(enemyCell), "Faction isolation");
        long builds = map.MaskBuildCount;
        map.Upsert(10, 1, 8, 10, 7, false);
        Require(map.MaskBuildCount == builds, "Identical source should not rebuild");
        map.Upsert(11, 1, 8, 10, 7, true);
        for (int z = 3; z <= 17; z++) map.SetOpaque(10, z, true);
        Require(map.PendingOpacityRefreshes == 1, "Opacity updates coalesce; towers remain clean");
        Require(!map.SetOpaque(10, 10, true), "Identical opacity change must be free");
        Require(map.RefreshDirty(0) == 0, "Zero budget must be respected");
        Require(map.RefreshDirty(1) == 1 && map.PendingOpacityRefreshes == 0, "Refresh budget");
        Require(player.IsVisible(enemyCell), "Penetrating tower retains visibility");
        map.Remove(11);
        Require(!player.IsVisible(enemyCell) && player.IsExplored(enemyCell),
            "Removing tower restores wall shadow, not exploration");

        map.Upsert(10, 2, 8, 10, 7, true);
        Require(!player.IsVisible(enemyCell) && enemy.IsVisible(enemyCell),
            "Faction transfer must withdraw old coverage");
        map.Upsert(10, 2, 18, 19, 1, true);
        Require(!enemy.IsVisible(enemyCell) && enemy.IsExplored(enemyCell),
            "Moving source withdraws old mask");
        map.Remove(10);
        Require(map.SourceCount == 0, "Source removed");

        map.Upsert(20, 1, 8, 10, 7, false);
        map.Upsert(21, 1, 8, 11, 7, false);
        map.Upsert(22, 1, 19, 19, 1, false);
        map.SetOpaque(10, 10, false);
        Require(map.PendingOpacityRefreshes == 2, "Distant source must not be invalidated");
        map.Remove(20);
        Require(map.PendingOpacityRefreshes == 1, "Removing source cancels queued refresh");
        Require(map.RefreshDirty(1) == 1, "Remaining refresh processed");

        // Hard blockers affect only penetrating sources, and cannot reveal
        // occupants on the blocker cell or behind a continuous rock/roof barrier.
        var hard = new MapSightRegistry(w, h, new bool[w * h], new bool[w * h]);
        hard.Upsert(100, 1, 8, 10, 7, true);
        hard.Upsert(101, 2, 8, 10, 7, false);
        for (int z = 3; z <= 17; z++) hard.SetHardOpaque(10, z, true);
        Require(hard.PendingOpacityRefreshes == 1, "Hard changes invalidate penetrating sources only");
        Require(!hard.SourceSees(100, 8, 10, -1, enemyCell), "Dirty mask cannot confirm");
        hard.RefreshDirty(1);
        Require(!hard.GridFor(1).IsVisible(enemyCell), "Rock or thick roof occludes tower");
        Require(!hard.GridFor(1).IsVisible(10 * w + 10), "Hard cell cannot expose occupants");
        Require(hard.GridFor(2).IsVisible(enemyCell), "Ordinary opacity remains independent");
        for (int z = 3; z <= 17; z++) hard.SetHardOpaque(10, z, false);
        hard.RefreshDirty(1);
        Require(hard.GridFor(1).IsVisible(enemyCell), "Removing hard wall restores sight");
        hard.SetHardOpaque(8, 10, true);
        hard.RefreshDirty(1);
        Require(!hard.GridFor(1).IsVisible(enemyCell), "Hard-covered tower origin fails closed");
        hard.Remove(100);
        Require(hard.GridFor(1).IsExplored(enemyCell), "Exploration remains after withdrawal");

        // Compare every cell with independent full rebuilding after randomized changes.
        var rng = new Random(39042);
        var opacity = new bool[w*h];
        var registry = new MapSightRegistry(w,h,opacity);
        var scanner = new SightMaskBuilder(w,h);
        var sources = new Dictionary<int,(int faction,int x,int z,int radius,bool through)>();
        var temp = new List<int>();
        var seen = new bool[2,w*h];
        for (int step=0; step<400; step++)
        {
            int id=rng.Next(12);
            if (rng.Next(4)==0)
            {
                registry.Remove(id);
                sources.Remove(id);
            }
            else if (rng.Next(2)==0)
            {
                int x=rng.Next(w), z=rng.Next(h);
                opacity[z*w+x]=!opacity[z*w+x];
                registry.SetOpaque(x,z,opacity[z*w+x]);
            }
            else
            {
                var spec=(faction:rng.Next(2),x:rng.Next(w),z:rng.Next(h),radius:rng.Next(7),through:rng.Next(2)==0);
                sources[id]=spec;
                registry.Upsert(id,spec.faction,spec.x,spec.z,spec.radius,spec.through);
            }
            registry.RefreshDirty(int.MaxValue);
            for(int faction=0; faction<2; faction++)
            {
                var visible=new bool[w*h];
                foreach(var src in sources.Values)
                {
                    if(src.faction!=faction) continue;
                    scanner.Build(src.x,src.z,src.radius,opacity,src.through,temp);
                    foreach(int cell in temp) visible[cell]=true;
                }
                var grid=registry.GridFor(faction);
                for(int cell=0;cell<visible.Length;cell++)
                {
                    seen[faction,cell]|=visible[cell];
                    Require(grid.IsVisible(cell)==visible[cell], $"Registry differential mismatch at {step}/{faction}/{cell}");
                    Require(!seen[faction,cell] || grid.IsExplored(cell),"Exploration lost");
                }
            }
        }
        Console.WriteLine("MFSF source registry: caching, local invalidation, lifecycle, factions and randomized checks passed.");
    }
}
