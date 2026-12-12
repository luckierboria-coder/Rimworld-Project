using MedievalStealth;

internal static class RaidNoticeTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        Check(RaidNoticePolicy.CanDiscover(true, true, true), "Shared confirmed tracked enemy");
        Check(!RaidNoticePolicy.CanDiscover(false, true, true), "Enemy knowledge cannot notify player");
        Check(!RaidNoticePolicy.CanDiscover(true, false, true), "Sound/suspicion is not confirmation");
        Check(!RaidNoticePolicy.CanDiscover(true, true, false), "Unrelated hostile not a raid member");
        Check(!RaidNoticePolicy.CanDeliver(false, true, 100, 0), "No unseen letter");
        Check(!RaidNoticePolicy.CanDeliver(true, true, 100, 101), "Throttle");
        Check(RaidNoticePolicy.CanDeliver(true, true, 101, 101), "Discovered release");
        Check(RaidNoticePolicy.CanDeliver(false, false, 101, 101), "Disabled fallback");
        Check(RaidNoticePolicy.IsExpired(false, 181, 0, 180), "Unseen expiration");
        Check(!RaidNoticePolicy.IsExpired(true, 181, 0, 180), "Confirmed letter is retained");
        Check(RaidNoticePolicy.NextDelivery(100, 120) == 220, "Interval");
        Console.WriteLine("MFSF raid notice gate: witness, confirmation, membership, throttle, expiry and disabled fallback passed.");
    }
}
