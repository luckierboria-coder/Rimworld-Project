using MedievalStealth;

internal static class PerformanceDiagnosticsTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var h = new TimingHistogram();
        for (int i = 0; i < 98; i++) h.Add(1);
        h.Add(10); h.Add(6000); h.Add(double.NaN); h.Add(-1);
        Check(h.Count == 100 && h.Max == 6000 && h.Sum == 6108, "Exact distribution statistics");
        Check(h.PercentileUpper(.95) == 1 && h.PercentileUpper(.99) == 16, "Histogram quantile bound");
        Check(h.PercentileUpper(1) == 6000, "Overflow bucket uses observed maximum");
        var capture = new PerformanceDiagnostics();
        capture.Record(PerfPhase.MapTick, 100);
        Check(capture.Report(0).Contains("No capture"), "Disabled capture");
        capture.SetEnabled(true, 0);
        capture.Record(PerfPhase.MapTick, 1);
        capture.Add(PerfCounter.AttackJobsEnded, 2);
        Check(capture.Report(60).Contains("AttackJobsEnded=2"), "Counter report");
        capture.SetEnabled(false, 60);
        capture.Add(PerfCounter.AttackJobsEnded, 1);
        Check(capture.Report(120).Contains("gameTicks=60") && capture.Report(120).Contains("AttackJobsEnded=2"), "Disabled freezes capture");
        capture.SetEnabled(true, 120);
        Check(capture.Report(120).Contains("AttackJobsEnded=0"), "New session");
        capture.Add(PerfCounter.PawnChecks);
        capture.Reset(130);
        Check(capture.Report(130).Contains("PawnChecks=0"), "Manual reset");
        Console.WriteLine("MFSF performance histogram: exact aggregates, bounded percentiles, disabled freeze and reset passed.");
    }
}
