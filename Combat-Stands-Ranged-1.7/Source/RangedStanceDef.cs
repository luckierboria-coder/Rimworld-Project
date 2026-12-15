using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class RangedStanceDef : Def
    {
        public int requiredShootingLevel;

        // Default per-stance multiplier. Players can override it in Mod Settings.
        public float defaultFatigueMultiplier = 1f;
    }
}
