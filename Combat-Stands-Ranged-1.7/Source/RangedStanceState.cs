using System;
using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class RangedStanceState : IExposable
    {
        private const float TicksPerInGameHour = 2500f;

        private int pawnId = -1;
        private string activeStanceDefName;
        private float fatigue;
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

        public void Advance(int currentTick, RangedStanceDef activeDef, CombatStandsRangedSettings settings)
        {
            float maximum = settings?.MaximumFatigue ?? 100f;
            fatigue = Math.Max(0f, Math.Min(fatigue, maximum));

            if (lastUpdatedTick < 0 || currentTick < lastUpdatedTick)
            {
                lastUpdatedTick = currentTick;
                if (activeDef != null && fatigue >= maximum)
                {
                    activeStanceDefName = null;
                }
                return;
            }

            int elapsedTicks = currentTick - lastUpdatedTick;
            if (elapsedTicks <= 0)
            {
                return;
            }

            if (activeDef != null && !string.IsNullOrEmpty(activeStanceDefName))
            {
                float baseGain = settings?.FatigueGainPerHour ?? 5f;
                float multiplier = settings?.GetMultiplier(activeDef) ?? activeDef.defaultFatigueMultiplier;
                float gain = baseGain * Math.Max(0f, multiplier) * elapsedTicks / TicksPerInGameHour;
                fatigue = Math.Min(maximum, fatigue + gain);

                // MCS rule (provisional): reaching the cap automatically ends the active stance.
                if (fatigue >= maximum)
                {
                    activeStanceDefName = null;
                }
            }
            else
            {
                float recoveryPerHour = settings?.FatigueRecoveryPerHour ?? 10f;
                float recovery = recoveryPerHour * elapsedTicks / TicksPerInGameHour;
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
