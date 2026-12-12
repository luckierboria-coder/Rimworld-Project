using MedievalStealth;

internal static class CombatContactLeaseTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var lease = new CombatContactLease();
        Check(CombatContactLease.IsAttackJob("AttackMelee") && CombatContactLease.IsAttackJob("AttackStatic"), "Exact vanilla attacks");
        Check(!CombatContactLease.IsAttackJob("Hunt") && !CombatContactLease.IsAttackJob("Rescue") &&
              !CombatContactLease.IsAttackJob("Goto") && !CombatContactLease.IsAttackJob("OtherAttack"), "Unrelated jobs untouched");
        Check(lease.ShouldCheck(1, 100), "First sample");
        Check(!lease.Sample(1, 100, false, false, 60, 30), "Initial grace");
        Check(!lease.ShouldCheck(1, 129), "Throttle");
        Check(lease.ShouldCheck(1, 130), "Next check");
        Check(!lease.Sample(1, 130, false, false, 60, 30), "Short loss");
        Check(!lease.Sample(1, 160, false, true, 60, 30), "Busy stance protected");
        Check(lease.Sample(1, 190, false, false, 60, 30), "Sustained loss");
        Check(!lease.Sample(1, 220, true, false, 60, 30), "Reacquisition");
        Check(!lease.Sample(1, 250, false, false, 60, 30), "New loss starts grace");
        Check(lease.ShouldCheck(2, 251), "Changed target immediate check");
        Check(!lease.Sample(2, 251, false, false, 60, 30), "Changed target independent grace");
        lease.Reset();
        Check(lease.ShouldCheck(2, 252), "No stale state after unrelated job");
        Check(lease.Sample(2, 252, false, false, 0, 30), "Zero grace optional");
        Console.WriteLine("MFSF existing combat lease: scope, grace, throttle, busy stance and reacquisition passed.");
    }
}
