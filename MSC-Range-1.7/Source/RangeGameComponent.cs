using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MSC.Range
{
    public sealed class RangeGameComponent : GameComponent
    {
        private List<RangeStanceState> pawnStates = new List<RangeStanceState>();
        private Dictionary<int, RangeStanceState> statesByPawnId = new Dictionary<int, RangeStanceState>();

        public static RangeGameComponent Instance => Current.Game?.GetComponent<RangeGameComponent>();

        public RangeGameComponent(Game game) : base(game) { }

        public RangeStanceState GetState(Pawn pawn, bool createIfMissing = false)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                return null;
            int pawnId = pawn.thingIDNumber;
            if (statesByPawnId.TryGetValue(pawnId, out RangeStanceState existing))
                return existing;
            if (!createIfMissing)
                return null;
            RangeStanceState created = new RangeStanceState(pawn);
            pawnStates.Add(created);
            statesByPawnId[pawnId] = created;
            return created;
        }

        public bool TrySetStance(Pawn pawn, RangeStanceDef stance, out string failureReason)
        {
            failureReason = null;
            if (pawn == null || pawn.Dead || pawn.Downed || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                failureReason = "MSC: Range — invalid Pawn.";
                return false;
            }
            if (stance == null)
            {
                failureReason = "MSC: Range — stance definition is missing.";
                return false;
            }
            int shootingLevel = pawn.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0;
            if (shootingLevel < stance.requiredShootingLevel)
            {
                failureReason = "MSC: Range — Shooting skill requirement is not met.";
                return false;
            }

            RangeStanceState state = GetState(pawn, true);
            if (state.activeStanceDefName == stance.defName)
                return true;

            float threshold = RangeMod.Settings?.ActivationBlockThreshold ?? 75f;
            if (state.fatigue > threshold)
            {
                failureReason = "MSC: Range — fatigue is above the stance activation threshold.";
                return false;
            }
            if (CannotMaintainStance(pawn))
            {
                failureReason = "MSC: Range — this Pawn cannot maintain a ranged stance now.";
                return false;
            }

            // No cooldown and no fatigue cost for switching.
            state.activeStanceDefName = stance.defName;
            return true;
        }

        public void ClearStance(Pawn pawn)
        {
            RangeStanceState state = GetState(pawn);
            if (state != null)
                state.activeStanceDefName = null;
        }

        // Hit and miss both count. The CE attack-attempt hook is added in M1.
        public void AddRangedAttackFatigue(Pawn pawn)
        {
            AddEventFatigue(pawn, RangeMod.Settings?.RangedAttackFatigueBase ?? 1f);
        }

        // Call only for an actual received ranged hit. The CE received-hit hook is added in M1.
        public void AddReceivedRangedHitFatigue(Pawn pawn)
        {
            AddEventFatigue(pawn, RangeMod.Settings?.ReceivedRangedHitFatigueBase ?? 1f);
        }

        private void AddEventFatigue(Pawn pawn, float baseAmount)
        {
            RangeStanceState state = GetState(pawn);
            if (state == null || string.IsNullOrEmpty(state.activeStanceDefName) || baseAmount <= 0f)
                return;

            RangeStanceDef activeDef = DefDatabase<RangeStanceDef>.GetNamedSilentFail(state.activeStanceDefName);
            if (activeDef == null)
            {
                state.activeStanceDefName = null;
                return;
            }

            float multiplier = RangeMod.Settings?.GetMultiplier(activeDef) ?? activeDef.defaultFatigueMultiplier;
            float maximum = RangeMod.Settings?.MaximumFatigue ?? 100f;
            state.AddFatigue(baseAmount * multiplier, maximum);
            if (CannotMaintainStance(pawn))
                state.activeStanceDefName = null;
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            if (pawnStates == null || pawnStates.Count == 0)
                return;

            float maximum = Mathf.Max(1f, RangeMod.Settings?.MaximumFatigue ?? 100f);
            float recoveryPerTick = Mathf.Max(0f, RangeMod.Settings?.FatigueRecoveryPerSecond ?? 0.5f) / 60f;

            // Iterate only MSC: Range-registered state records; never scan every map Pawn.
            for (int i = pawnStates.Count - 1; i >= 0; i--)
            {
                RangeStanceState state = pawnStates[i];
                if (state == null || state.pawn == null || state.pawn.Dead)
                {
                    RemoveAt(i);
                    continue;
                }

                if (!string.IsNullOrEmpty(state.activeStanceDefName) && CannotMaintainStance(state.pawn))
                    state.activeStanceDefName = null;

                if (state.fatigue > 0f && recoveryPerTick > 0f)
                    state.fatigue = Mathf.Max(0f, state.fatigue - recoveryPerTick);

                if (state.fatigue >= maximum)
                    state.activeStanceDefName = null;

                if (!state.HasPersistentData)
                    RemoveAt(i);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref pawnStates, "mscRangePawnStates", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                RebuildIndex();
        }

        private void RebuildIndex()
        {
            if (pawnStates == null)
                pawnStates = new List<RangeStanceState>();
            statesByPawnId.Clear();
            for (int i = pawnStates.Count - 1; i >= 0; i--)
            {
                RangeStanceState state = pawnStates[i];
                if (state == null || state.pawn == null || !state.pawn.RaceProps.Humanlike)
                {
                    pawnStates.RemoveAt(i);
                    continue;
                }
                statesByPawnId[state.pawn.thingIDNumber] = state;
            }
        }

        private void RemoveAt(int index)
        {
            RangeStanceState state = pawnStates[index];
            if (state?.pawn != null)
                statesByPawnId.Remove(state.pawn.thingIDNumber);
            pawnStates.RemoveAt(index);
        }

        private static bool CannotMaintainStance(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || pawn.health == null || pawn.health.capacities == null)
                return true;
            if (pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness) <
                PawnCapacityDefOf.Consciousness.minForCapable)
                return true;
            return pawn.Faction == Faction.OfPlayer && !pawn.Drafted;
        }
    }
}
