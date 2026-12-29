using MedievalStealth;

internal static class FacilityAlarmTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var policy = new FacilityAlarmPolicy();
        var groups = new Dictionary<string, int>();
        int next = 0;
        string a = FacilityAlarmPolicy.GroupKey(1, 20);
        string b = FacilityAlarmPolicy.GroupKey(1, 21);
        Check(policy.TryClaim(groups, a, 100, 6000, 120, ref next), "First group");
        Check(!policy.TryClaim(groups, a, 220, 6000, 120, ref next), "Cross-facility duplicate suppressed");
        Check(!policy.TryClaim(groups, b, 110, 6000, 120, ref next), "Global throttle");
        Check(policy.TryClaim(groups, b, 220, 6000, 120, ref next), "Separate group");
        Check(policy.TryClaim(groups, a, 6100, 6000, 120, ref next), "Reacquisition after cooldown");
        Check(FacilityAlarmPolicy.GroupKey(1, -1) != FacilityAlarmPolicy.GroupKey(2, -1), "Fallback faction isolation");
        groups.Clear(); next = 0;
        for (int i = 0; i < FacilityAlarmPolicy.MaxGroups; i++)
            Check(policy.TryClaim(groups, i.ToString(), 0, 10, 0, ref next), "Fill bounded ledger");
        Check(!policy.TryClaim(groups, "overflow", 1, 10, 0, ref next), "Bound");
        Check(policy.TryClaim(groups, "overflow", 10, 10, 0, ref next) && groups.Count == 1, "Expired entries reclaimed");
        Console.WriteLine("MFSF facility alarms: group merge, cooldown, throttle, faction fallback and bounded ledger passed.");
    }
}
