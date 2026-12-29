namespace MedievalStealth
{
    internal enum FogMapKind
    {
        PlayerHome,
        HostileSettlement,
        OtherSettlement,
        QuestOrEncounter,
        Other
    }

    // Pure policy: easy to test and independent of RimWorld map internals.
    internal static class FogMapScopePolicy
    {
        internal static bool IsEnabled(FogMapKind kind,
            bool playerHome, bool hostileSettlement, bool otherSettlement,
            bool questOrEncounter, bool other)
        {
            return kind switch
            {
                FogMapKind.PlayerHome => playerHome,
                FogMapKind.HostileSettlement => hostileSettlement,
                FogMapKind.OtherSettlement => otherSettlement,
                FogMapKind.QuestOrEncounter => questOrEncounter,
                FogMapKind.Other => other,
                _ => false
            };
        }
    }
}
