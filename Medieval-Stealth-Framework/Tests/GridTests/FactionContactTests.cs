using MedievalStealth;

internal static class FactionContactTests
{
    private static void Require(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        var index = new FactionContactIndex();
        var targets = new HashSet<int> { 100, 101 };
        index.Replace(1, 10, targets);
        index.Replace(2, 10, new HashSet<int> { 100 });
        index.Replace(3, 20, new HashSet<int> { 100 });
        Require(index.TryGetWitnesses(10, 100, out var seen) && seen.SetEquals(new[] { 1, 2 }), "Overlapping witnesses");
        Require(index.TryGetWitnesses(20, 100, out seen) && seen.SetEquals(new[] { 3 }), "Faction isolation");
        targets.Clear();
        Require(index.TryGetWitnesses(10, 101, out seen) && seen.Contains(1), "Caller scratch set must not mutate index");
        index.Replace(1, 10, targets);
        Require(!index.TryGetWitnesses(10, 101, out _), "Removed target");
        Require(index.TryGetWitnesses(10, 100, out seen) && seen.SetEquals(new[] { 2 }), "Second witness retained");
        index.Replace(2, 20, new HashSet<int> { 100 });
        Require(!index.TryGetWitnesses(10, 100, out _), "Faction transfer removes old intel");
        Require(index.TryGetWitnesses(20, 100, out seen) && seen.SetEquals(new[] { 2, 3 }), "Faction transfer registers new witness");
        index.Remove(3);
        index.Remove(2);
        Require(index.ContactCount == 0 && index.ObserverCount == 0, "Withdraw all witnesses");

        var closeBook = new ContactBook();
        Require(closeBook.ForceConfirm(77, 3, 4, 500, 10), "Force close-range confirmation");
        Require(closeBook.HasRecentConfirmation(77, 500, 30), "Forced contact is immediately confirmed");
        Require(closeBook.TryLastKnown(77, 500, 30, out int forcedCell) && forcedCell == 4,
            "Forced contact records the observed cell");
        Require(!closeBook.ForceConfirm(78, 3, 5, 500, 1), "Contact capacity respected");

        var book = new ContactBook();
        var confirmed = new HashSet<int>();
        book.Sample(9, 1, 2, 100, 1, 1, 120, 10);
        book.Sample(9, 1, 2, 160, 1, 1, 120, 10);
        Require(book.HasRecentConfirmation(9, 161, 120), "Confirmed lease");
        Require(!book.IsConfirmed(9, 1, 3, 161, 120), "Sample coordinate remains historical");
        Require(book.TryLastKnown(9, 161, 120, out int cell) && cell == 2, "Last known position immutable");
        book.CollectRecentConfirmations(161, 120, confirmed);
        Require(confirmed.SetEquals(new[] { 9 }), "Publish confirmed targets");
        book.CollectRecentConfirmations(281, 120, confirmed);
        Require(confirmed.Count == 0 && !book.HasRecentConfirmation(9, 281, 120), "Expired lease not published");
        book.Sample(9, 1, 3, 162, 0, 1, 120, 10);
        Require(!book.HasRecentConfirmation(9, 162, 120), "Negative sample withdraws live confirmation");
        Require(book.TryLastKnown(9, 162, 120, out cell) && cell == 2, "Negative sample does not reveal target position");

        // Cached visibility distinguishes a valid negative from stale geometry.
        var registry = new MapSightRegistry(21,21,new bool[441]);
        registry.Upsert(1, 10, 10, 10, 6, false, 0, 60, 2);
        Require(registry.TrySourceSees(1,10,10,0,15*21+10,out bool visible) && visible, "Valid positive mask");
        Require(registry.TrySourceSees(1,10,10,0,5*21+10,out visible) && !visible, "Valid negative mask");
        Require(!registry.TrySourceSees(1,11,10,0,15*21+10,out _), "Moved origin requires revalidation");
        registry.SetOpaque(10,12,true);
        Require(!registry.TrySourceSees(1,10,10,0,15*21+10,out _), "Dirty mask requires revalidation");
        registry.RefreshDirty(1);
        Require(registry.TrySourceSees(1,10,10,0,15*21+10,out visible) && !visible, "Refreshed wall occludes");

        // Independent dictionary-of-observers oracle.
        var random = new Random(20261213);
        var reference = new Dictionary<int,(int faction,HashSet<int> targets)>();
        for (int step = 0; step < 1500; step++)
        {
            int observer = random.Next(40);
            if (random.Next(4) == 0)
            {
                index.Remove(observer);
                reference.Remove(observer);
            }
            else
            {
                int faction = random.Next(4);
                var next = Enumerable.Range(0,random.Next(12)).Select(_=>random.Next(30)).ToHashSet();
                index.Replace(observer,faction,next);
                if (next.Count==0) reference.Remove(observer);
                else reference[observer]=(faction,next);
            }
            int count=0;
            for(int faction=0;faction<4;faction++)
            for(int target=0;target<30;target++)
            {
                var expected=reference.Where(p=>p.Value.faction==faction&&p.Value.targets.Contains(target))
                    .Select(p=>p.Key).ToHashSet();
                bool found=index.TryGetWitnesses(faction,target,out var actual);
                Require(found==(expected.Count>0)&&(!found||expected.SetEquals(actual)), "Reverse index differential");
                if(found) count++;
            }
            Require(index.ContactCount==count&&index.ObserverCount==reference.Count,"Index cardinality");
        }
        Console.WriteLine("MFSF faction contact tests: overlap, expiry, withdrawal, stale masks, 1500 differential iterations passed.");
    }
}
