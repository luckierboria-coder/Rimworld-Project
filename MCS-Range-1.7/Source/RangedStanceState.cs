using System;
using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class RangedStanceState : IExposable
    {
        private const float TicksPerSecond = 60f;
        private int pawnId = -1;
        private string activeStanceDefName;
        private float fatigue;
        private int lastUpdatedTick = -1;

        public int PawnId => pawnId;
        public string ActiveStanceDefName => activeStanceDefName;
        public float Fatigue => fatigue;

        public RangedStanceState() { }
        public RangedStanceState(int pawnId) { this.pawnId = pawnId; }

        public void Advance(int currentTick, RangedStanceDef activeDef, CombatStandsRangedSettings settings)
        {
            float maximum = settings?.MaximumFatigue ?? 100f;
            fatigue = Math.Max(0f, Math.Min(fatigue, maximum));
            if (activeDef != null && fatigue >= maximum)
                activeStanceDefName = null;

            if (lastUpdatedTick < 0 || currentTick < lastUpdatedTick)
            {
                lastUpdatedTick = currentTick;
                return;
            }

            int elapsedTicks = currentTick - lastUpdatedTick;
            if (elapsedTicks > 0)
            {
                // MCS recovery continues while a stance is active and while no stance is active.
                float recovery = (settings?.FatigueRecoveryPerSecond ?? 0.5f) * elapsedTicks / TicksPerSecond;
                fatigue = Math.Max(0f, fatigue - recovery);
            }
            lastUpdatedTick = currentTick;
        }

        public void AddFatigue(float amount, float maximum)
        {
            if (amount <= 0f) return;
            maximum = Math.Max(1f, maximum);
            fatigue = Math.Min(maximum, fatigue + amount);
            if (fatigue >= maximum)
                activeStanceDefName = null;
        }

        public void Activate(RangedStanceDef stance, int currentTick)
        {
            if (stance == null) return;
            activeStanceDefName = stance.defName;
            lastUpdatedTick = currentTick;
        }

        public void Deactivate(int currentTick)
        {
            activeStanceDefName = null;
            lastUpdatedTick = currentTick;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawnId, "pawnId", -1);
            Scribe_Values.Look(ref activeStanceDefName, "activeStanceDefName");
            Scribe_Values.Look(ref fatigue, "fatigue", 0f);
            Scribe_Values.Look(ref lastUpdatedTick, "lastUpdatedTick", -1);
        }
    }
}
