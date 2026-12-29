using MedievalStealth;

internal static class FogMapScopeTests
{
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        // All categories default on to preserve the prior all-map behavior.
        foreach (FogMapKind kind in Enum.GetValues<FogMapKind>())
            Require(FogMapScopePolicy.IsEnabled(kind, true, true, true, true, true),
                "Default scope must include every map category");

        Require(FogMapScopePolicy.IsEnabled(FogMapKind.PlayerHome, false, true, true, true, true) == false,
            "Player home toggle");
        Require(FogMapScopePolicy.IsEnabled(FogMapKind.HostileSettlement, true, false, true, true, true) == false,
            "Hostile settlement toggle");
        Require(FogMapScopePolicy.IsEnabled(FogMapKind.OtherSettlement, true, true, false, true, true) == false,
            "Other settlement toggle");
        Require(FogMapScopePolicy.IsEnabled(FogMapKind.QuestOrEncounter, true, true, true, false, true) == false,
            "Quest/encounter toggle");
        Require(FogMapScopePolicy.IsEnabled(FogMapKind.Other, true, true, true, true, false) == false,
            "Other map toggle");

        Require(!FogMapScopePolicy.IsEnabled((FogMapKind)999, true, true, true, true, true),
            "Unknown map category fails closed");
        Console.WriteLine("MFSF map scope: five independent categories and defaults passed.");
    }
}
