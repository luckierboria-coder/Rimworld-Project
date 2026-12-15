using System;
using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class RangedStanceState : IExposable
    {
        private int pawnId = -1;
        private string activeStanceDefName;
        private float fatigue;
        private float recoveryPerTick;
        private int lastUpdatedTick = -1;

        public int PawnId => pawnId;
        public string ActiveStanceDefName => activeStanceDefName;
        public float Fatigue => fatigue;

        public RangedStanceState()
        {
        }

        public RangedStanceState(int pawnId)
        {
            this.pawnId = pawnId;
        }

        public void Advance(int currentTick, RangedStanceDef activeDef)
        {
            if (lastUpdatedTick < 0 || currentTick < lastUpdatedTick)
            {
                lastUpdatedTick = currentTick;
                if (activeDef != null)
                {
                    recoveryPerTick = Math.Max(0f, activeDef.recoveryPerTick);
                }
                return;
            }

            int elapsedTicks = currentTick - lastUpdatedTick;
            if (elapsedTicks <= 0)
            {
                return;
            }

            if (activeDef != null)
            {
                float gain = Math.Max(0f, activeDef.fatiguePerTick) * elapsedTicks;
                fatigue = Math.Min(100f, fatigue + gain);
                recoveryPerTick = Math.Max(0f, activeDef.recoveryPerTick);
            }
            else
            {
                float recovery = recoveryPerTick * elapsedTicks;
                fatigue = Math.Max(0f, fatigue - recovery);
            }

            lastUpdatedTick = currentTick;
        }

        public void Activate(RangedStanceDef stance, int currentTick)
        {
            if (stance == null)
            {
                return;
            }

            activeStanceDefName = stance.defName;
            recoveryPerTick = Math.Max(0f, stance.recoveryPerTick);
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
            Scribe_Values.Look(ref recoveryPerTick, "recoveryPerTick", 0f);
            Scribe_Values.Look(ref lastUpdatedTick, "lastUpdatedTick", -1);
        }
    }
}
