using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class RangedStanceDef : Def
    {
        public int requiredShootingLevel;
        public float fatiguePerTick;
        public float recoveryPerTick;
    }
}
