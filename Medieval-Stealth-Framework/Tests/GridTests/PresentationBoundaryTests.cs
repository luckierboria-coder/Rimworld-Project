using MedievalStealth;

internal static class PresentationBoundaryTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        Check(PresentationBoundaryPolicy.Allows(false, false, true, false, false, false), "Disabled vanilla");
        Check(PresentationBoundaryPolicy.Allows(true, true, true, false, false, false), "Own pawn while rebuilding");
        Check(PresentationBoundaryPolicy.Allows(true, false, false, false, false, false), "Excluded map vanilla");
        Check(!PresentationBoundaryPolicy.Allows(true, false, true, false, false, true), "No stale visibility during rebuild");
        Check(!PresentationBoundaryPolicy.Allows(true, false, true, true, true, true), "Vanilla fog still authoritative");
        Check(!PresentationBoundaryPolicy.Allows(true, false, true, true, false, false), "Unconfirmed hidden");
        Check(PresentationBoundaryPolicy.Allows(true, false, true, true, false, true), "Confirmed visible");
        Console.WriteLine("MFSF presentation boundary: bootstrap, scope, native fog and confirmation passed.");
    }
}
