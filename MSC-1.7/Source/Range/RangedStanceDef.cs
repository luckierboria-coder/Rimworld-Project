using Verse;

namespace MSC.Range
{
    public sealed class RangedStanceDef : Def
    {
        public int requiredShootingLevel;

        // Default per-stance multiplier. Players can override it in Mod Settings.
        public float defaultStaminaCostMultiplier = 1.25f;
    }
}
