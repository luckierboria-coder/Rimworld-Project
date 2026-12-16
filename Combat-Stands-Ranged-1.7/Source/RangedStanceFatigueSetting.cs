using Verse;

namespace MSC.Range
{
    public sealed class RangedStanceCostSetting : IExposable
    {
        public string stanceDefName;
        public float multiplier = 1f;

        public RangedStanceCostSetting()
        {
        }

        public RangedStanceCostSetting(string stanceDefName, float multiplier)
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
