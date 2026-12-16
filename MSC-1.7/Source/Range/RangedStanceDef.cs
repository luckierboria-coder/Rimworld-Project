using Verse;

namespace MSC.Range
{
    public sealed class RangedStanceDef : Def
    {
        public int requiredShootingLevel;
        public float accuracyOffset, warmupFactor = 1f, swayFactor = 1f, moveFactor = 1f;

        // Default per-stance multiplier. Players can override it in Mod Settings.
        public float defaultStaminaCostMultiplier = 1.25f;
    }
}
