using Verse;
namespace MSC.Range
{
    public sealed class RangedStanceState : IExposable
    {
        private int pawnId = -1;
        private string activeStanceDefName;
        public int PawnId => pawnId;
        public string ActiveStanceDefName => activeStanceDefName;
        public RangedStanceState() {}
        public RangedStanceState(int pawnId) { this.pawnId = pawnId; }
        public void Activate(RangedStanceDef stance, int currentTick) { if (stance != null) activeStanceDefName = stance.defName; }
        public void Deactivate(int currentTick) { activeStanceDefName = null; }
        public void ExposeData()
        {
            Scribe_Values.Look(ref pawnId, "pawnId", -1);
            Scribe_Values.Look(ref activeStanceDefName, "activeStanceDefName");
        }
    }
}
