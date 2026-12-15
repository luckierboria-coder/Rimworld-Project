using Verse;

namespace MSC.Range
{
    public sealed class RangeStanceFatigueSetting : IExposable
    {
        public string stanceDefName;
        public float multiplier = 1f;

        public RangeStanceFatigueSetting() { }

        public RangeStanceFatigueSetting(string stanceDefName, float multiplier)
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
