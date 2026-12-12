namespace MedievalStealth
{
    internal static class LookoutStaffingPolicy
    {
        internal static bool Operational(bool enabled, bool assigned, bool capable, bool sameMap,
            bool atPost, bool moving, bool drafted, bool workJob)
        {
            return enabled && assigned && capable && sameMap && atPost && !moving && (drafted || workJob);
        }

        internal static bool AutoEligible(bool enabled, bool optedIn, bool eligible, bool vacant,
            bool drafted, int pawnId, int lastGuardId, int now, int restUntil)
        {
            return enabled && optedIn && eligible && vacant && !drafted &&
                (pawnId != lastGuardId || now >= restUntil);
        }

        internal static int RestUntil(int now, int cooldown) =>
            (int)System.Math.Min(int.MaxValue, (long)now + System.Math.Clamp(cooldown, 0, 60000));

        internal static bool Release(bool enabled, bool capable, bool sameMap, bool atPost,
            bool arrived, bool drafted, bool workJob, bool travelExpired)
        {
            return !enabled || !capable || !sameMap || (!drafted && !workJob) ||
                (arrived && !atPost) || (!arrived && !atPost && travelExpired);
        }
    }
}
