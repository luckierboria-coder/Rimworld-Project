using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class RangedStanceFatigueSetting : IExposable
    {
        public string stanceDefName;
        public float multiplier = 1f;

        public RangedStanceFatigueSetting()
        {
        }

        public RangedStanceFatigueSetting(string stanceDefName, float multiplier)
        {
            this.stanceDefName = stanceDefName;
            this.multiplier = multiplier;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref stanceDefName, "stanceDefName");
            Scribe_Values.Look(ref multiplier, "multiplier", 1f);
        }
    }
}
