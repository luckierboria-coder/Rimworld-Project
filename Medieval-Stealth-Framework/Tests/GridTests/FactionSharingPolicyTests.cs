using MedievalStealth;

internal static class FactionSharingPolicyTests
{
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        var allies = new List<int> { 7, 8, 7, 3, 9, 8 };
        var output = new List<int> { 999 };
        FactionSharingPolicy.Fill(3, true, allies, output);
        Require(output.SequenceEqual(new[] { 3, 7, 8, 9 }),
            "Owner plus unique allies only");

        FactionSharingPolicy.Fill(3, false, allies, output);
        Require(output.SequenceEqual(new[] { 3 }),
            "Disabled ally sharing keeps faction-local contacts");

        FactionSharingPolicy.Fill(3, true, null, output);
        Require(output.SequenceEqual(new[] { 3 }),
            "Missing ally list keeps owner faction");

        FactionSharingPolicy.Fill(0, true, new List<int> { 0, 1, 2 }, output);
        Require(output.SequenceEqual(new[] { 0, 1, 2 }),
            "Owner is not duplicated");

        Console.WriteLine("MFSF faction sharing policy: owner, ally deduplication and toggle passed.");
    }
}
