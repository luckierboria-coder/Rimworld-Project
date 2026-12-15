using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class GameComponent_RangedStanceRegistry : GameComponent
    {
        private List<RangedStanceState> states = new List<RangedStanceState>();
        private Dictionary<int, RangedStanceState> statesByPawn = new Dictionary<int, RangedStanceState>();

        public static GameComponent_RangedStanceRegistry Instance
        {
            get
            {
                return Current.Game == null
                    ? null
                    : Current.Game.GetComponent<GameComponent_RangedStanceRegistry>();
            }
        }

        public GameComponent_RangedStanceRegistry(Game game) : base(game)
        {
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref states, "rangedStancePawnStates", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                RebuildCache();
            }
        }

        public RangedStanceState GetState(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                return null;
            }

            EnsureCollections();

            int pawnId = pawn.thingIDNumber;
            if (!statesByPawn.TryGetValue(pawnId, out RangedStanceState state))
            {
                state = new RangedStanceState(pawnId);
                states.Add(state);
                statesByPawn.Add(pawnId, state);
            }

            int currentTick = Find.TickManager.TicksGame;
            RangedStanceDef activeDef = ResolveActiveDef(state.ActiveStanceDefName);

            if (!string.IsNullOrEmpty(state.ActiveStanceDefName) && activeDef == null)
            {
                state.Deactivate(currentTick);
            }

            state.Advance(currentTick, activeDef);
            return state;
        }

        public bool TrySetStance(Pawn pawn, RangedStanceDef stance, out string reason)
        {
            reason = null;

            if (pawn == null || pawn.Dead || pawn.Downed || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                reason = "Pawn is not able to use a ranged stance.";
                return false;
            }

            if (stance == null)
            {
                reason = "Stance definition is missing.";
                return false;
            }

            SkillRecord shooting = pawn.skills?.GetSkill(SkillDefOf.Shooting);
            if (shooting == null || shooting.Level < stance.requiredShootingLevel)
            {
                reason = "Shooting skill requirement is not met.";
                return false;
            }

            RangedStanceState state = GetState(pawn);
            if (state == null || state.Fatigue >= 100f)
            {
                reason = "Pawn is too fatigued to activate a stance.";
                return false;
            }

            // A single DefName is stored, so selecting a new stance replaces the previous one.
            state.Activate(stance, Find.TickManager.TicksGame);
            return true;
        }

        public void ClearStance(Pawn pawn)
        {
            RangedStanceState state = GetState(pawn);
            if (state != null)
            {
                state.Deactivate(Find.TickManager.TicksGame);
            }
        }

        private static RangedStanceDef ResolveActiveDef(string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return null;
            }

            return DefDatabase<RangedStanceDef>.GetNamedSilentFail(defName);
        }

        private void EnsureCollections()
        {
            if (states == null)
            {
                states = new List<RangedStanceState>();
            }

            if (statesByPawn == null)
            {
                RebuildCache();
            }
        }

        private void RebuildCache()
        {
            statesByPawn = new Dictionary<int, RangedStanceState>();

            if (states == null)
            {
                states = new List<RangedStanceState>();
                return;
            }

            for (int i = 0; i < states.Count; i++)
            {
                RangedStanceState state = states[i];
                if (state != null && state.PawnId >= 0)
                {
                    statesByPawn[state.PawnId] = state;
                }
            }
        }
    }
}
