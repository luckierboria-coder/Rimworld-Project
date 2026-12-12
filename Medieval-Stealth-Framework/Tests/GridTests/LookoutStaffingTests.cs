using MedievalStealth;

internal static class LookoutStaffingTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        Check(LookoutStaffingPolicy.Operational(true, true, true, true, true, false, true, false), "Drafted stationary guard");
        Check(LookoutStaffingPolicy.Operational(true, true, true, true, true, false, false, true), "Undrafted watch job");
        Check(!LookoutStaffingPolicy.Operational(true, true, true, true, false, false, true, false), "Travel not watch");
        Check(!LookoutStaffingPolicy.Operational(true, true, false, true, true, false, true, false), "Incapable guard");
        Check(!LookoutStaffingPolicy.Operational(true, true, true, true, true, true, true, false), "Moving guard");
        Check(!LookoutStaffingPolicy.Operational(true, true, true, true, true, false, false, false), "Unassigned task cannot watch");
        Check(!LookoutStaffingPolicy.Release(true, true, true, false, false, true, false, false), "En route");
        Check(LookoutStaffingPolicy.Release(true, true, true, false, true, true, false, false), "Departed post");
        Check(LookoutStaffingPolicy.Release(true, true, true, false, false, true, false, true), "Travel timeout");
        Check(LookoutStaffingPolicy.Release(true, true, true, true, true, false, false, false), "Undrafted or interrupted");
        Check(LookoutStaffingPolicy.Release(false, true, true, true, true, true, false, false), "Disabled");
        Check(LookoutStaffingPolicy.AutoEligible(true, true, true, true, false, 2, 1, 100, 200), "Replacement guard eligible");
        Check(!LookoutStaffingPolicy.AutoEligible(true, false, true, true, false, 2, 1, 100, 200), "Per-post opt in");
        Check(!LookoutStaffingPolicy.AutoEligible(true, true, true, false, false, 2, 1, 100, 200), "Occupied post");
        Check(!LookoutStaffingPolicy.AutoEligible(true, true, true, true, true, 2, 1, 100, 200), "Drafted excluded");
        Check(!LookoutStaffingPolicy.AutoEligible(true, true, true, true, false, 1, 1, 100, 200), "Previous guard rests");
        Check(LookoutStaffingPolicy.AutoEligible(true, true, true, true, false, 1, 1, 200, 200), "Rest ends");
        Check(LookoutStaffingPolicy.RestUntil(100, 600) == 700, "Rest deadline");
        Console.WriteLine("MFSF lookout staffing: assigned guard, arrival, eligibility, interruption and release passed.");
    }
}
