using MedievalStealth;

internal static class PendingOpacityTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        const int w = 97, h = 81;
        var queue = new PendingOpacityQueue(w,h);
        int a = 10*w+15, b = 10*w+14, c = 70*w+90;
        Check(queue.Enqueue(a) && !queue.Enqueue(a) && queue.Enqueue(b) && queue.Enqueue(c), "FIFO deduplication");
        Check(queue.Count == 3 && queue.Overlaps(16,10,1), "Cross-chunk boundary");
        Check(!queue.Overlaps(45,45,3), "Distant pending cells do not block unrelated sources");
        Check(queue.Dequeue()==a && queue.Overlaps(15,10,0), "Chunk count survives partial drain");
        Check(queue.Dequeue()==b && !queue.Overlaps(15,10,0), "Empty chunk removed");
        Check(queue.Dequeue()==c && !queue.Overlaps(90,70,128), "Empty fast path");
        Check(queue.Enqueue(a) && queue.Count==1, "Re-enqueue drained cell");
        queue.Clear();
        Check(queue.Count==0 && !queue.Overlaps(15,10,10), "Reset clears all state");

        var rng = new Random(4421);
        var oracle = new List<int>();
        for (int i=0;i<4000;i++)
        {
            int cell=rng.Next(w*h);
            if(rng.Next(3)==0 && oracle.Count>0)
            {
                Check(queue.Dequeue()==oracle[0], "FIFO oracle");
                oracle.RemoveAt(0);
            }
            else
            {
                bool expected=!oracle.Contains(cell);
                Check(queue.Enqueue(cell)==expected, "Dedup oracle");
                if(expected) oracle.Add(cell);
            }
            int x=rng.Next(w),z=rng.Next(h),radius=rng.Next(50);
            bool expectedChunk = oracle.Any(v=>(v%w)/16>=Math.Max(0,x-radius)/16 &&
                (v%w)/16<=Math.Min(w-1,x+radius)/16 && (v/w)/16>=Math.Max(0,z-radius)/16 &&
                (v/w)/16<=Math.Min(h-1,z+radius)/16);
            Check(queue.Overlaps(x,z,radius)==expectedChunk && queue.Count==oracle.Count, "Chunk differential");
        }
        Console.WriteLine("MFSF pending opacity: FIFO, coalescing, local overlap, reset and 4000 differential iterations passed.");
    }
}
