using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace MedievalStealth
{
    // Map-owned policy state, advanced only by the existing sight Pawn budget.
    internal sealed class NpcSneakController
    {
        private const int Normal = 1, Sneak = 2, Engaged = 3;
        private readonly Map map;
        private Dictionary<int, int> groupChoices = new Dictionary<int, int>();
        private readonly Dictionary<int, PawnDecision> decisions = new Dictionary<int, PawnDecision>();

        private struct PawnDecision
        {
            internal int LordId, NextTick;
            internal bool Active;
        }

        internal NpcSneakController(Map map) { this.map = map; }

        private static bool Enabled(MedievalStealthSettings config) =>
            config.Enabled && config.ExperimentalSneak && config.ExperimentalNpcSneak;

        private Lord AssaultLord(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map != map || pawn.Dead || pawn.Downed ||
                pawn.InMentalState || pawn.IsPrisoner || !pawn.RaceProps.Humanlike ||
                pawn.Faction == null || Faction.OfPlayer == null || pawn.Faction == Faction.OfPlayer ||
                !pawn.Faction.HostileTo(Faction.OfPlayer))
                return null;
            Lord lord = pawn.GetLord();
            // Unknown, siege, defence, retreat and custom phases retain normal behavior.
            return lord != null && lord.LordJob is LordJob_AssaultColony &&
                lord.CurLordToil is LordToil_AssaultColony ? lord : null;
        }

        private static bool OwnCombat(Pawn pawn) => pawn.stances?.curStance is Stance_Busy;

        internal void UpdatePawn(Pawn pawn, MedievalStealthSettings config, int now)
        {
            if (!Enabled(config) || pawn == null) return;
            int id = pawn.thingIDNumber;
            Lord lord = AssaultLord(pawn);
            if (lord == null)
            {
                decisions.Remove(id);
                return;
            }
            int lordId = lord.loadID;
            if (!groupChoices.TryGetValue(lordId, out int choice))
            {
                choice = NpcSneakGroupChoice.Choose(map.uniqueID, lordId, config.NpcSneakRaidProbability)
                    ? Sneak : Normal;
                groupChoices.Add(lordId, choice);
            }
            bool sameGroup = decisions.TryGetValue(id, out var state) && state.LordId == lordId;
            if (sameGroup && now < state.NextTick && !OwnCombat(pawn) &&
                !(choice == Engaged && state.Active && NpcSneakPolicies.Active is GroupNpcSneakPolicy))
                return;
            bool previous = sameGroup && state.Active;
            bool ownCombat = OwnCombat(pawn);
            var context = new NpcSneakContext(NpcSneakPhase.AssaultApproach,
                choice != Normal, choice == Engaged, ownCombat, previous);
            var decision = ownCombat ? NpcSneakDecision.Exit : NpcSneakPolicies.Active.Decide(in context);
            int interval = Math.Clamp(config.NpcSneakDecisionTicks, 1, 6000);
            decisions[id] = new PawnDecision
            {
                LordId = lordId,
                NextTick = (int)Math.Min(int.MaxValue, (long)now + interval),
                Active = NpcSneakGroupChoice.Apply(decision, previous)
            };
        }

        internal bool IsSneaking(Pawn pawn, MedievalStealthSettings config)
        {
            if (!Enabled(config) || pawn == null ||
                !decisions.TryGetValue(pawn.thingIDNumber, out var state) || !state.Active)
                return false;
            Lord lord = AssaultLord(pawn);
            if (lord == null || lord.loadID != state.LordId || OwnCombat(pawn)) return false;
            return !(NpcSneakPolicies.Active is GroupNpcSneakPolicy &&
                groupChoices.TryGetValue(state.LordId, out int choice) && choice == Engaged);
        }

        // Called only for the current observer's verified hostile contact; no second scan.
        internal bool WantsContact(Pawn observer, MedievalStealthSettings config)
        {
            if (!Enabled(config)) return false;
            Lord lord = AssaultLord(observer);
            return lord != null && groupChoices.TryGetValue(lord.loadID, out int choice) && choice == Sneak;
        }

        internal void MarkContact(Pawn observer)
        {
            Lord lord = AssaultLord(observer);
            if (lord != null && groupChoices.TryGetValue(lord.loadID, out int choice) && choice == Sneak)
                groupChoices[lord.loadID] = Engaged;
        }

        internal void RemovePawn(Pawn pawn)
        {
            if (pawn != null) decisions.Remove(pawn.thingIDNumber);
        }

        internal void ClearRuntime() => decisions.Clear();

        internal void ClearForRemoval()
        {
            decisions.Clear();
            groupChoices.Clear();
        }

        internal void ExposeData()
        {
            Scribe_Collections.Look(ref groupChoices, "MFSF_npcSneakGroups_v1", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                groupChoices ??= new Dictionary<int, int>();
                decisions.Clear();
            }
        }
    }
}
