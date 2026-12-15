using Verse;

namespace MSC.Range
{
    public sealed class RangeStanceState : IExposable
    {
        public Pawn pawn;
        public string activeStanceDefName;
        public float fatigue;

        public string ActiveStanceDefName => activeStanceDefName;

        public bool HasPersistentData =>
            !string.IsNullOrEmpty(activeStanceDefName) || fatigue > 0.0001f;

        public RangeStanceState() { }

        public RangeStanceState(Pawn owner)
        {
            pawn = owner;
            activeStanceDefName = null;
            fatigue = 0f;
        }

        public void AddFatigue(float amount, float maximum)
        {
            if (amount <= 0f) return;
            fatigue = UnityEngine.Mathf.Clamp(fatigue + amount, 0f, maximum);
            if (fatigue >= maximum)
                activeStanceDefName = null;
        }

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref activeStanceDefName, "activeStanceDefName");
            Scribe_Values.Look(ref fatigue, "fatigue", 0f);
        }
    }
}
