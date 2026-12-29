using MedievalStealth;

internal static class SharedTerrainTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var own = new FactionVisibilityGrid(40,40);
        var ally = new FactionVisibilityGrid(40,40);
        var other = new FactionVisibilityGrid(40,40);
        own.ReplaceSource(1,new[] { 1,2 });
        ally.ReplaceSource(2,new[] { 2,3,1599 });
        ally.MarkExplored(1000);
        other.ReplaceSource(3,new[] { 50 });
        var view = new SharedTerrainView(own);
        Check(view.IsVisible(1) && !view.IsVisible(3), "Own-only initial");
        view.SetAllies(new[] { ally });
        long revision = view.Revision;
        Check(view.IsVisible(3) && view.IsVisible(1599) && !view.IsVisible(50), "Union excludes neutral");
        Check(!view.IsExplored(1000), "Historical allied memory not imported");
        for (int i=0;i<100;i++) Check(view.ImportVisible(17)<=17, "Bounded import");
        Check(own.IsExplored(3) && own.IsExplored(1599) && !own.IsExplored(1000), "Live memory imported only");
        view.SetAllies(new[] { ally });
        Check(view.Revision==revision, "Unchanged membership free");
        ally.ReplaceSource(2,new[] { 5,6 });
        view.RememberMask(ally,new List<int>{5,6});
        ally.RemoveSource(2);
        Check(!view.IsVisible(5) && view.IsExplored(5), "Transient mask memory retained");
        view.SetAllies(Array.Empty<FactionVisibilityGrid>());
        view.RememberMask(ally,new List<int>{7});
        Check(!view.IsVisible(3) && view.IsExplored(3) && !view.IsExplored(7), "Revocation removes live visibility, not memory");
        Check(view.Revision!=revision, "Membership invalidates rendering");

        view.SetAllies(new[] { ally,other });
        var dirty = new List<int>();
        for(int i=0;i<100;i++)
        {
            dirty.Clear();
            Check(view.DrainDirty(dirty,1)<=1 && dirty.Count<=1, "Total dirty budget");
        }
        Check(view.IsVisible(50), "Second ally visible");
        view.SetAllies(new[] { ally });
        Check(!view.IsVisible(50), "Removed ally no longer visible");
        Console.WriteLine("MFSF shared terrain: union, live-only memory, withdrawal and bounded work passed.");
    }
}
