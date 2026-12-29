namespace MSC.Melee
{
    // Internal compatibility facade; MSCMod is the sole Verse.Mod.
    public static class MeleeMod
    {
        public static MeleeSettings Settings => global::MSC.MSCMod.Settings?.melee;
    }
}
