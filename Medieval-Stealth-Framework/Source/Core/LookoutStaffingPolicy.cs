namespace MedievalStealth
{
    internal static class LookoutStaffingPolicy
    {
        internal static bool Operational(bool enabled, bool assigned, bool capable, bool sameMap,
            bool atPost, bool moving, bool drafted, bool workJob)
        {
            return enabled && assigned && capable && sameMap && atPost && !moving && (drafted || workJob);
        }

        internal static bool Release(bool enabled, bool capable, bool sameMap, bool atPost,
            bool arrived, bool drafted, bool workJob, bool travelExpired)
        {
            return !enabled || !capable || !sameMap || (!drafted && !workJob) ||
                (arrived && !atPost) || (!arrived && !atPost && travelExpired);
        }
    }
}
