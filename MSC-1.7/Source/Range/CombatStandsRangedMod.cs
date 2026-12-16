namespace MSC.Range
{
    // Internal compatibility facade; MSCMod is the sole Verse.Mod.
    public static class CombatStandsRangedMod
    {
        public static CombatStandsRangedSettings CurrentSettings => global::MSC.MSCMod.Settings?.range;
    }
}
