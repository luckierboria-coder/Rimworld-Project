using MedievalStealth;

internal static class PerceptionTests
{
    private static void Require(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        const int w=21,h=21;
        var registry=new MapSightRegistry(w,h,new bool[w*h]);
        int front=15*w+10, back=5*w+10, close=9*w+10;
        registry.Upsert(1,1,10,10,7,false,0,60,2);
        Require(registry.SourceSees(1,10,10,0,front),"Facing north sees front");
        Require(!registry.SourceSees(1,10,10,0,back),"Far rear is outside cone");
        Require(registry.SourceSees(1,10,10,0,close),"Close sight is omnidirectional");
        Require(!registry.SourceSees(1,11,10,0,front),"Stale origin rejected");
        Require(!registry.SourceSees(1,10,10,8,front),"Stale orientation rejected");
        long builds=registry.MaskBuildCount;
        registry.Upsert(1,1,10,10,7,false,0,60,2);
        Require(registry.MaskBuildCount==builds,"Unchanged direction cached");
        registry.Upsert(1,1,10,10,7,false,8,60,2);
        Require(registry.SourceSees(1,10,10,8,back)&&!registry.SourceSees(1,10,10,8,front),"Rotation changes cone");
        registry.SetOpaque(10,8,true);
        Require(!registry.SourceSees(1,10,10,8,back),"Invalidated mask cannot authorize contact");
        registry.RefreshDirty(1);
        Require(!registry.SourceSees(1,10,10,8,back),"Wall blocks refreshed cone");
        registry.Upsert(2,1,10,10,7,true);
        Require(registry.SourceSees(2,10,10,-1,back)&&registry.SourceSees(2,10,10,-1,front),"Facility remains omnidirectional and penetrating");

        var book=new ContactBook();
        book.Sample(8,10,20,100,1f,0.5f,180,128);
        Require(!book.IsConfirmed(8,10,20,100,180),"First sample must not instantly confirm");
        book.Sample(8,10,20,160,1f,0.5f,180,128);
        Require(book.IsConfirmed(8,10,20,160,180),"Continuous positive exposure confirms");
        Require(!book.IsConfirmed(8,10,21,160,180),"Target movement invalidates current coordinate");
        Require(!book.IsConfirmed(8,11,20,160,180),"Observer movement invalidates sample");
        book.Sample(8,10,21,161,0f,0.5f,180,128);
        Require(!book.IsConfirmed(8,10,21,161,180),"Loss of sight revokes confirmation");
        Require(book.TryLastKnown(8,162,180,out int cell)&&cell==20,"Last known position remains old");
        Require(!book.TryLastKnown(8,341,180,out _),"History expires");
        book.Sample(8,10,21,400,1f,0.5f,180,128);
        Require(!book.IsConfirmed(8,10,21,400,180),"Long gap must not accrue exposure");
        book.Prune(1000,180,180);
        Require(book.Count==0,"Expired contacts removed");
        book.Sample(1,1,2,10,1,1,180,1);
        book.Sample(2,1,3,10,1,1,180,1);
        Require(book.Count==1,"Contact capacity enforced");
        book.Forget(1);
        Require(book.Count==0,"Explicit removal");

        var capped = new ContactBook();
        for (int t = 100; t <= 250; t += 30)
        {
            capped.Sample(42, 1, 2, t, 0.001f, 0.12f, 180, 10, 150);
            if (t < 250)
                Require(!capped.HasRecentConfirmation(42, t, 180),
                    "Max exposure window must not confirm early");
        }
        Require(capped.HasRecentConfirmation(42, 250, 180),
            "Continuous positive exposure must confirm within the max exposure window");
        capped.Sample(42, 1, 2, 280, 0f, 0.12f, 180, 10, 150);
        Require(!capped.HasRecentConfirmation(42, 280, 180),
            "Sight loss revokes a capped confirmation");
        capped.Sample(42, 1, 2, 310, 0.001f, 0.12f, 180, 10, 150);
        Require(!capped.HasRecentConfirmation(42, 310, 180),
            "Exposure timer restarts after sight loss");
        for (int t = 340; t <= 460; t += 30)
            capped.Sample(42, 1, 2, t, 0.001f, 0.12f, 180, 10, 150);
        Require(capped.HasRecentConfirmation(42, 460, 180),
            "Restarted continuous exposure still confirms within the max window");
        Require(DetectionLatencyPolicy.MaxExposureTicks(3f, 1f, 30) == 150,
            "Daylight 3 s window must leave one sampling interval of margin");
        Require(DetectionLatencyPolicy.MaxExposureTicks(3f, 0.25f, 30) == 690,
            "Pitch darkness must scale the max window by the light factor");
        Require(DetectionLatencyPolicy.MaxExposureTicks(3f, 0.5f, 30) == 330,
            "Partial darkness must scale the max window proportionally");
        Require(DetectionLatencyPolicy.MaxExposureTicks(float.NaN, 0f, 0) >= 1 &&
            DetectionLatencyPolicy.MaxExposureTicks(0.5f, 1f, 600) >= 1,
            "Latency bounds must stay safe for invalid or extreme inputs");

        var rng=new Random(20261212);
        var index=new LocalPawnIndex<object>(101,73,12);
        var reference=new Dictionary<int,(int x,int z,object item)>();
        var nearby=new List<object>();
        for(int step=0;step<2000;step++)
        {
            int id=rng.Next(100);
            if(rng.Next(4)==0)
            {
                index.Remove(id);
                reference.Remove(id);
            }
            else
            {
                int x=rng.Next(101),z=rng.Next(73);
                object item=reference.TryGetValue(id,out var previous)?previous.item:new object();
                reference[id]=(x,z,item);
                index.Upsert(id,x,z,item);
            }
            int ox=rng.Next(101),oz=rng.Next(73),r=rng.Next(35);
            index.Query(ox,oz,r,nearby);
            var expected=reference.Values.Where(e=>(e.x-ox)*(e.x-ox)+(e.z-oz)*(e.z-oz)<=r*r)
                .Select(e=>e.item).ToHashSet();
            Require(nearby.Count==expected.Count&&expected.SetEquals(nearby),"Spatial index differential mismatch");
            Require(index.Count==reference.Count,"Spatial index count");
        }
        Console.WriteLine("MFSF directional masks, local index and contact-memory checks passed.");
    }
}
