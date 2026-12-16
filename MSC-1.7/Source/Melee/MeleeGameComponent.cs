using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
using MSC.Core;

namespace MSC.Melee
{
    public sealed class MeleeGameComponent : GameComponent
    {
        private List<PawnMeleeState> pawnStates = new List<PawnMeleeState>();
        private Dictionary<int, PawnMeleeState> statesByPawnId = new Dictionary<int, PawnMeleeState>();
        private List<PawnMeleeState> activeStates = new List<PawnMeleeState>();
        private HashSet<int> activePawnIds = new HashSet<int>();

        private static Game cachedGame;
        private static MeleeGameComponent cachedComponent;
        public static MeleeGameComponent Instance
        {
            get
            {
                if (SafeUninstall.Prepared) return null;
                var game = Current.Game;
                if (game != cachedGame || cachedComponent == null)
                { cachedGame = game; cachedComponent = game?.GetComponent<MeleeGameComponent>(); }
                return cachedComponent;
            }
        }

        public MeleeGameComponent(Game game) { }

        public PawnMeleeState GetState(Pawn pawn, bool createIfMissing = false)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike) return null;
            int id = pawn.thingIDNumber;
            if (statesByPawnId.TryGetValue(id, out PawnMeleeState existing)) return existing;
            if (!createIfMissing) return null;
            PawnMeleeState created = new PawnMeleeState(pawn);
            pawnStates.Add(created);
            statesByPawnId[id] = created;
            return created;
        }

        public void NotifyStateChanged(PawnMeleeState state)
        {
            if (state?.pawn == null) return;
            CombatStamina.StanceChanged(state.pawn);
            int id = state.pawn.thingIDNumber;
            bool needsTick = state.stance != MeleeStance.None;
            if (needsTick)
            {
                if (activePawnIds.Add(id)) activeStates.Add(state);
            }
            else if (activePawnIds.Remove(id))
            {
                for (int i = activeStates.Count - 1; i >= 0; i--)
                    if (activeStates[i] == state) { activeStates.RemoveAt(i); break; }
            }
        }

        public void ForgetPawn(Pawn pawn)
        {
            if (pawn == null) return;
            int id = pawn.thingIDNumber;
            if (!statesByPawnId.TryGetValue(id, out PawnMeleeState state)) return;

            statesByPawnId.Remove(id);
            pawnStates.Remove(state);
            if (activePawnIds.Remove(id))
            {
                for (int i = activeStates.Count - 1; i >= 0; i--)
                    if (activeStates[i] == state) { activeStates.RemoveAt(i); break; }
            }
        }

        public void ClearDepletedStance(Pawn pawn)
        {
            PawnMeleeState state = GetState(pawn);
            if (state == null || state.stance == MeleeStance.None) return;
            state.stance = MeleeStance.None;
            NotifyStateChanged(state);
        }

        public MeleeStance GetStance(Pawn pawn) => GetState(pawn)?.stance ?? MeleeStance.None;

        public void GrantPermanentUnlock(Pawn pawn, MeleeStance stance)
        {
            GetState(pawn, true)?.GrantPermanentUnlock(stance);
        }

        internal static float QuoteAttack(Pawn pawn, float factor)
            => CombatStamina.Quote(pawn, Setting("Fatigue.MeleeAttackBase", 2f) * factor);
        internal static float QuoteReceived(Pawn pawn, float factor)
            => CombatStamina.Quote(pawn, Setting("Fatigue.ReceivedMeleeHitBase", 1.5f) * factor);
        internal static float QuoteDefense(Pawn pawn, string kind, float factor = 1f)
            => CombatStamina.Quote(pawn, Setting("Fatigue." + kind + "Base", 1f) * factor);

        public void AddAttackFatigue(Pawn pawn, float factor = 1f) => AddEventFatigue(pawn, "Fatigue.MeleeAttackBase", 2f, factor);
        public void AddReceivedHitFatigue(Pawn pawn, float factor = 1f) => AddEventFatigue(pawn, "Fatigue.ReceivedMeleeHitBase", 1.5f, factor);

        public void RecoverMasterEventFatigue(Pawn pawn, bool killEvent)
        {
            PawnMeleeState state = GetState(pawn);
            if (state == null) return;
            string key = killEvent ? "Fatigue.Master.KillRecoveryPercent" : "Fatigue.Master.DownedRecoveryPercent";
            CombatStamina.Restore(pawn, CombatStamina.Maximum * Setting(key, 10f) / 100f);
        }

        private void AddEventFatigue(Pawn pawn, string baseKey, float defaultCost, float factor)
        {
            PawnMeleeState state = GetState(pawn);
            CombatStamina.SpendCombatEvent(pawn, Setting(baseKey, defaultCost) * factor);
            if (state != null && state.stance != MeleeStance.None && CannotMaintainStance(pawn))
            {
                state.stance = MeleeStance.None;
                NotifyStateChanged(state);
            }
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            StanceHealthMarker.Flush();
            if (activeStates == null || activeStates.Count == 0) return;
            for (int i = activeStates.Count - 1; i >= 0; i--)
            {
                PawnMeleeState state = activeStates[i];
                if (state == null || state.pawn == null || state.pawn.Destroyed)
                {
                    RemoveState(state, i);
                    continue;
                }
                Pawn pawn = state.pawn;
                if (pawn.Dead)
                {
                    state.stance = MeleeStance.None;
                    StanceHealthMarker.Sync(pawn);
                    RemoveActiveAt(i);
                    continue;
                }
                if (state.stance != MeleeStance.None &&
                    (CannotMaintainStance(pawn) ||
                     !MeleeStanceController.IsUnlocked(pawn, state.stance) ||
                     (pawn.Faction != Faction.OfPlayer && !MeleeNpcStanceAI.IsInCombat(pawn))))
                {
                    state.stance = MeleeStance.None;
                    CombatStamina.StanceChanged(pawn);
                }
                if (state.stance == MeleeStance.None) RemoveActiveAt(i);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref pawnStates, "mscMeleePawnStates", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) RebuildIndex();
        }

        private void RebuildIndex()
        {
            pawnStates ??= new List<PawnMeleeState>();
            statesByPawnId ??= new Dictionary<int, PawnMeleeState>();
            activeStates ??= new List<PawnMeleeState>();
            activePawnIds ??= new HashSet<int>();
            statesByPawnId.Clear();
            activeStates.Clear();
            activePawnIds.Clear();
            for (int i = pawnStates.Count - 1; i >= 0; i--)
            {
                PawnMeleeState state = pawnStates[i];
                if (state == null || state.pawn == null || state.pawn.Destroyed ||
                    state.pawn.RaceProps == null || !state.pawn.RaceProps.Humanlike)
                {
                    pawnStates.RemoveAt(i);
                    continue;
                }
                statesByPawnId[state.pawn.thingIDNumber] = state;
                if (state.stance != MeleeStance.None)
                {
                    activeStates.Add(state);
                    activePawnIds.Add(state.pawn.thingIDNumber);
                }
            }
        }

        private void RemoveActiveAt(int index)
        {
            PawnMeleeState state = activeStates[index];
            if (state?.pawn != null) activePawnIds.Remove(state.pawn.thingIDNumber);
            activeStates.RemoveAt(index);
        }

        private void RemoveState(PawnMeleeState state, int activeIndex)
        {
            if (state?.pawn != null) statesByPawnId.Remove(state.pawn.thingIDNumber);
            RemoveActiveAt(activeIndex);
            pawnStates.Remove(state);
        }

        private static bool CannotMaintainStance(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || pawn.health == null || pawn.health.capacities == null)
                return true;
            if (pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness) < PawnCapacityDefOf.Consciousness.minForCapable)
                return true;
            return pawn.Faction == Faction.OfPlayer && !pawn.Drafted;
        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
