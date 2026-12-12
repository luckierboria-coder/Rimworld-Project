using MedievalStealth;

internal static class NoisePolicyTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        Check(NoisePolicy.ClassifyRanged("MO_Crossbow", "", "", "") == NoiseKind.Crossbow, "Crossbow before bow");
        Check(NoisePolicy.ClassifyRanged("MO_Longbow", "", "", "") == NoiseKind.Bow, "Bow");
        Check(NoisePolicy.ClassifyRanged("Gun_BoltActionRifle", "", "", "") == NoiseKind.Firearm, "Firearm");
        Check(NoisePolicy.ClassifyRanged("MagicStaff", "", "", "") == NoiseKind.UnknownRanged, "Unknown is not gun");
        Check(NoisePolicy.ClassifyRanged("MO_Weapon", "", " other, MO_Weapon ", "") == NoiseKind.Crossbow, "Explicit override");
        Check(NoisePolicy.ClassifyRanged("Gun_Custom", "Gun_Custom", "", "") == NoiseKind.Bow, "Override precedes heuristic");
        Check(NoisePolicy.InHearingRange(3, 4, 5, 1f), "Radius boundary");
        Check(!NoisePolicy.InHearingRange(3, 4, 5, 0.5f), "Hearing capacity scales radius");
        Check(!NoisePolicy.InHearingRange(0, 0, 5, 0f), "Deaf listener");
        Check(NoisePolicy.ApproximateCoordinate(4, 3, 10) == 4, "Region center");
        Check(NoisePolicy.ApproximateCoordinate(9, 3, 10) == 9, "Map edge");
        Check(NoisePolicy.Exposure(0.25f, true, 2f) == 0.5f, "Attack multiplier");
        Check(NoisePolicy.Exposure(0.25f, false, 2f) == 0.25f, "Expired exposure");
        var hints = new NoiseHintBook();
        hints.Set(7, new NoiseHint(3, 5, 100));
        Check(hints.TryGet(7, 99, out var hint) && hint.X == 3 && hint.Z == 5, "Live hint");
        Check(!hints.TryGet(8, 99, out _) && !hints.TryGet(7, 100, out _), "Local and expiring");
        hints.Prune(7, 100);
        var index = new LocalPawnIndex<object>(30, 30, 12);
        for (int i = 0; i < 50; i++) index.Upsert(i, 5, 5, new object());
        var output = new List<object>();
        index.QueryBounded(5, 5, 10, 8, output);
        Check(output.Count == 8, "Candidate examination cap");
        index.QueryBounded(5, 5, 10, 100, output);
        Check(output.Count == 50, "All local candidates when within budget");
        Check(NoisePolicy.AllowsMeleeContact(1, 1, 2, true, true, true, true, true), "Actual close melee");
        Check(!NoisePolicy.AllowsMeleeContact(3, 0, 2, true, true, true, true, true), "No remote contact");
        Check(!NoisePolicy.AllowsMeleeContact(1, 0, 2, true, true, true, false, true), "No damage no contact");
        Check(!NoisePolicy.AllowsMeleeContact(1, 0, 2, true, true, true, true, false), "No through-wall contact");
        Check(!NoisePolicy.AllowsMeleeContact(1, 0, 2, true, true, false, true, true), "Incapable victim");
        Console.WriteLine("MFSF noise policy: classification, hearing, approximate hints, expiry, exposure and local budget passed.");
    }
}
