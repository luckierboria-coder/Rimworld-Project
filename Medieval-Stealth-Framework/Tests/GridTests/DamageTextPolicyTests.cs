using MedievalStealth;
internal static class DamageTextPolicyTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        Check(DamageTextPolicy.Suppress(true, true, true, .5f, .5f), "Local hidden-victim text");
        Check(!DamageTextPolicy.Suppress(false, true, true, 0, 0), "Disabled");
        Check(!DamageTextPolicy.Suppress(true, false, true, 0, 0), "Visible or unscoped damage");
        Check(!DamageTextPolicy.Suppress(true, true, false, 0, 0), "Different map");
        Check(!DamageTextPolicy.Suppress(true, true, true, 2f, 0), "Unrelated distant text");
        Check(!DamageTextPolicy.Suppress(true, true, true, float.NaN, 0), "Invalid coordinates");
        Console.WriteLine("MFSF scoped damage text policy passed.");
    }
}
