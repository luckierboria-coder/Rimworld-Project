namespace MedievalStealth
{
    // Exact owned definitions, not prefix matches or other mods' content.
    internal static class RemovalOwnershipPolicy
    {
        internal static bool IsFacility(string defName) =>
            defName == "MFSF_LookoutPost" || defName == "MFSF_WatchcrowTower";

        internal static bool IsJob(string defName) =>
            defName == "MFSF_Patrol" || defName == "MFSF_LostContactSearch" ||
            defName == "MFSF_ManLookout" || defName == "MFSF_RefillWatchcrow" ||
            defName == "MFSF_UseTelescope";

        internal static bool IsWorkType(string defName) =>
            defName == "MFSF_PatrolWorkType" || defName == "MFSF_LookoutWorkType";
    }
}
