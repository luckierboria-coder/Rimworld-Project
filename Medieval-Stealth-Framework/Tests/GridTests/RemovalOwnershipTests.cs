using MedievalStealth;

internal static class RemovalOwnershipTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        Check(RemovalOwnershipPolicy.IsFacility("MFSF_LookoutPost"), "Owned lookout");
        Check(RemovalOwnershipPolicy.IsFacility("MFSF_WatchcrowTower"), "Owned crow");
        Check(!RemovalOwnershipPolicy.IsFacility("MFSF_OtherMod") && !RemovalOwnershipPolicy.IsFacility("Wall"), "Exact facility ownership");
        foreach (string def in new[] { "MFSF_Patrol", "MFSF_LostContactSearch", "MFSF_ManLookout", "MFSF_RefillWatchcrow" })
            Check(RemovalOwnershipPolicy.IsJob(def), "Owned job " + def);
        Check(!RemovalOwnershipPolicy.IsJob("Goto") && !RemovalOwnershipPolicy.IsJob("HaulToCell") && !RemovalOwnershipPolicy.IsJob(null), "Vanilla untouched");
        Check(RemovalOwnershipPolicy.IsWorkType("MFSF_PatrolWorkType") && RemovalOwnershipPolicy.IsWorkType("MFSF_LookoutWorkType"), "Owned work types");
        Check(!RemovalOwnershipPolicy.IsWorkType("Hauling"), "Vanilla work untouched");
        Console.WriteLine("MFSF exact removal ownership checks passed.");
    }
}
