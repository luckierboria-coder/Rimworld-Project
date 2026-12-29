using MedievalStealth;

internal static class TargetMarkerPolicyTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        Check(TargetMarkerPolicy.Suppress(true, true, false), "Hidden Pawn marker suppressed");
        Check(!TargetMarkerPolicy.Suppress(true, true, true), "Visible Pawn marker preserved");
        Check(!TargetMarkerPolicy.Suppress(false, true, false), "Disabled preserves native");
        Check(!TargetMarkerPolicy.Suppress(true, false, false), "Cell/world/unrelated marker preserved");
        Console.WriteLine("MFSF target marker policy passed.");
    }
}
