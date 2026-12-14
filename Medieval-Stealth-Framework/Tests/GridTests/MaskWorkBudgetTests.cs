using MedievalStealth;

internal static class MaskWorkBudgetTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var lane = new MaskWorkBudget();
        lane.Reset(100);
        Check(lane.TrySpend(70) && !lane.TrySpend(31) && lane.Spent == 70, "Budget denial is not charged");
        Check(lane.TrySpend(30) && !lane.TrySpend(1), "Exact budget");
        lane.Reset(10);
        Check(lane.TrySpend(1000) && !lane.TrySpend(1), "One oversized build guarantees progress");
        Check(MaskWorkBudget.Estimate(24,24)==4802 && MaskWorkBudget.Estimate(128,128)==132098,
            "Deterministic area estimate");

        var map = new MapSightRegistry(64,64,new bool[64*64]);
        lane.Reset(100);
        Check(map.TryUpsert(1,1,20,20,3,false,lane), "First source");
        int spent = lane.Spent;
        Check(map.TryUpsert(1,1,20,20,3,false,lane) && lane.Spent==spent, "Unchanged free");
        Check(!map.TryUpsert(1,1,21,20,3,false,lane), "Moving build deferred");
        Check(!map.HasCurrentMask(1,1,21,20,3,false), "Deferred mask not fresh");
        lane.Reset(100);
        Check(map.TryUpsert(1,1,21,20,3,false,lane), "Deferred source resumes");
        Check(map.HasCurrentMask(1,1,21,20,3,false), "Current geometry");

        map.Upsert(2,1,21,21,3,false);
        map.SetOpaque(22,21,true);
        Check(map.PendingOpacityRefreshes==2, "Dirty source pair");
        lane.Reset(100);
        Check(map.RefreshDirty(2,lane)==1 && map.PendingOpacityRefreshes==1, "FIFO retains deferred head");
        lane.Reset(100);
        Check(map.RefreshDirty(2,lane)==1 && map.PendingOpacityRefreshes==0, "Next tick drains head");

        lane.Reset(1);
        Check(lane.TrySpend(1), "Consume lane");
        Check(!map.TryUpsert(1,2,21,20,3,false,lane) &&
            !map.HasCurrentMask(1,1,21,20,3,false), "Deferred faction transfer withdraws old source");
        var facilityLane = new MaskWorkBudget();
        facilityLane.Reset(100);
        Check(map.TryUpsert(3,2,30,30,3,true,facilityLane), "Other lane independent");
        Console.WriteLine("MFSF mask budget: cost, unchanged, defer/resume, dirty FIFO and faction transfer passed.");
    }
}
