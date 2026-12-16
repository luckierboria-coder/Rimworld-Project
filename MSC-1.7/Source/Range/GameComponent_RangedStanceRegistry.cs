using System.Collections.Generic;
using RimWorld;
using Verse;
using MSC.Core;

namespace MSC.Range
{
    public sealed class GameComponent_RangedStanceRegistry : GameComponent
    {
        private List<RangedStanceState> states = new List<RangedStanceState>();
        private Dictionary<int, RangedStanceState> statesByPawn = new Dictionary<int, RangedStanceState>();

        public GameComponent_RangedStanceRegistry(Game game) {}

        private static Game cachedGame;
        private static GameComponent_RangedStanceRegistry cachedComponent;
        public static GameComponent_RangedStanceRegistry Instance
        {
            get
            {
                if (SafeUninstall.Prepared) return null;
                var game = Current.Game;
                if (game != cachedGame || cachedComponent == null)
                { cachedGame = game; cachedComponent = game?.GetComponent<GameComponent_RangedStanceRegistry>(); }
                return cachedComponent;
            }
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
                ClearStance(pawn);
            }

            if (CombatStamina.Read(pawn) <= 0f) ClearStance(pawn);
            return state;
        }

        public bool IsUnlocked(Pawn pawn, RangedStanceDef def)
            => PermanentStanceUnlocks.RangeUnlocked(pawn, def);
        private bool CanMaintain(Pawn pawn, RangedStanceDef def)
            => CombatStamina.Eligible(pawn) && !pawn.Downed &&
                (pawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Consciousness) ?? false) &&
                (pawn.Faction == Faction.OfPlayer ? pawn.Drafted : global::MSC.Melee.MeleeNpcStanceAI.IsInCombat(pawn)) &&
                IsUnlocked(pawn, def);
        public RangedStanceDef GetActiveStance(Pawn pawn)
        {
            if (pawn == null || !statesByPawn.TryGetValue(pawn.thingIDNumber, out var state)) return null;
            var def = ResolveActiveDef(state.ActiveStanceDefName);
            if (def == null) return null;
            var melee = global::MSC.Melee.MeleeGameComponent.Instance;
            if ((melee != null && melee.GetStance(pawn) != global::MSC.Melee.MeleeStance.None) || !CanMaintain(pawn, def))
            { ClearStance(pawn); return null; }
            return def;
        }
        internal RangedStanceDef GetRawStance(Pawn pawn) => pawn != null && statesByPawn.TryGetValue(pawn.thingIDNumber, out var state) ? ResolveActiveDef(state.ActiveStanceDefName) : null;
        internal bool HasRawStance(Pawn pawn) => pawn != null &&
            statesByPawn.TryGetValue(pawn.thingIDNumber, out var state) && !string.IsNullOrEmpty(state.ActiveStanceDefName);
        public void ValidateActive(Pawn pawn) { GetActiveStance(pawn); }
        internal float QuoteEvent(Pawn pawn, bool received, float factor)
        {
            var settings = CombatStandsRangedMod.CurrentSettings;
            float cost = received ? settings?.receivedHitCost ?? 1f : settings?.attackCost ?? 0.5f;
            return CombatStamina.Quote(pawn, UnityEngine.Mathf.Clamp(cost, 0.1f, 100f) * factor);
        }
        public bool IsMaster(Pawn pawn) => GetActiveStance(pawn)?.defName == "MSC_Range_Master";
        public void RecoverMaster(Pawn pawn, bool killed)
        {
            var settings = CombatStandsRangedMod.CurrentSettings;
            float percent = killed ? settings?.masterKillRecovery ?? 10f : settings?.masterDownRecovery ?? 10f;
            CombatStamina.Restore(pawn, CombatStamina.Maximum * UnityEngine.Mathf.Clamp(percent, 0f, 100f) / 100f);
        }
        public bool TrySetStance(Pawn pawn, RangedStanceDef stance, out string reason)
        {
            reason = null;

            if (pawn == null || pawn.Dead || pawn.Downed || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                reason = "MSC_Err_RangeInvalid".Translate();
                return false;
            }

            if (stance == null)
            {
                reason = "MSC_Err_DefMissing".Translate();
                return false;
            }

            if (!CanMaintain(pawn, stance))
            {
                reason = "MSC_Err_RangeRequirement".Translate();
                return false;
            }

            RangedStanceState state = GetState(pawn);
            if (state == null)
            {
                reason = "MSC_Err_RangeState".Translate();
                return false;
            }

            // Selecting the already active stance is a no-op, not a new activation.
            if (state.ActiveStanceDefName == stance.defName)
            {
                return true;
            }

            if (!CombatStamina.CanActivate(pawn))
            {
                reason = "MSC_UI_StaminaLow".Translate();
                return false;
            }

            // No cooldown: with sufficient combat stamina, a Pawn may switch immediately.
            // A single active DefName guarantees stance exclusivity.
            global::MSC.Melee.MeleeGameComponent.Instance?.ClearDepletedStance(pawn);
            state.Activate(stance, Find.TickManager.TicksGame);
            CombatStamina.StanceChanged(pawn);
            return true;
        }

        public void ForgetPawn(Pawn pawn)
        {
            if (pawn == null || !statesByPawn.TryGetValue(pawn.thingIDNumber, out var state)) return;
            statesByPawn.Remove(pawn.thingIDNumber);
            states.Remove(state);
        }

        public void ClearStance(Pawn pawn)
        {
            if (pawn != null && statesByPawn.TryGetValue(pawn.thingIDNumber, out var state) &&
                !string.IsNullOrEmpty(state.ActiveStanceDefName))
            {
                state.Deactivate(Find.TickManager.TicksGame);
                CombatStamina.StanceChanged(pawn);
            }
        }

        // Call exactly once per verified CE ranged attack attempt / actual ranged hit.
        // No active stance is required; stance only changes the cost multiplier.
        public void RecordAttack(Pawn pawn, float factor = 1f) => SpendForEvent(pawn, false, factor);
        public void RecordReceivedHit(Pawn pawn, float factor = 1f) => SpendForEvent(pawn, true, factor);
        private void SpendForEvent(Pawn pawn, bool received, float factor)
        {
            if (!CombatStamina.Eligible(pawn)) return;
            var settings = CombatStandsRangedMod.CurrentSettings;
            float cost = received ? settings?.receivedHitCost ?? 1f : settings?.attackCost ?? 0.5f;
            CombatStamina.SpendCombatEvent(pawn, UnityEngine.Mathf.Clamp(cost, 0.1f, 100f) * factor);
        }

        public float GetActiveStanceCostMultiplier(Pawn pawn)
        {
            var def = GetActiveStance(pawn);
            if (def == null) return 1f;
            return UnityEngine.Mathf.Clamp(CombatStandsRangedMod.CurrentSettings?.GetMultiplier(def)
                ?? def.defaultStaminaCostMultiplier, 1.05f, 10f);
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
