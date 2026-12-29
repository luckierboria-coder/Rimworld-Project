using MedievalStealth;

internal static class SettingsValueTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        Check(SettingsValuePolicy.Clamp(float.NaN, 0, 1, .5f) == .5f, "NaN uses default");
        Check(SettingsValuePolicy.Clamp(float.PositiveInfinity, 0, 1, .5f) == .5f, "Infinity uses default");
        Check(SettingsValuePolicy.Clamp(-2, 0, 1, .5f) == 0, "Lower bound");
        Check(SettingsValuePolicy.Clamp(2, 0, 1, .5f) == 1, "Upper bound");
        Console.WriteLine("MFSF settings normalization bounds passed.");
    }
}
