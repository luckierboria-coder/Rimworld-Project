using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;

namespace MSC.Melee
{
    public sealed class MeleeGameComponent : GameComponent
    {
        private List<PawnMeleeState> pawnStates = new List<PawnMeleeState>();
        private Dictionary<int, PawnMeleeState> statesByPawnId = new Dictionary<int, PawnMeleeState>();

        public static MeleeGameComponent Instance => Current.Game?.GetComponent<MeleeGameComponent>();

        // GameComponentUtility constructs GameComponents with the owning Game argument.
        // GameComponent itself has no matching base(Game) constructor.
        public MeleeGameComponent(Game game)
        {
        }

        public PawnMeleeState GetState(Pawn pawn, bool createIfMissing = false)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                return null;

            int pawnId = pawn.thingIDNumber;
            if (statesByPawnId.TryGetValue(pawnId, out PawnMeleeState existing))
                return existing;

            if (!createIfMissing)
                return null;

            PawnMeleeState created = new PawnMeleeState(pawn);
            pawnStates.Add(created);
            statesByPawnId[pawnId] = created;
            return created;
        }

        public MeleeStance GetStance(Pawn pawn)
        {
            return GetState(pawn)?.stance ?? MeleeStance.None;
        }

        public float GetRiposteDamageFactor(Pawn riposter)
        {
            MeleeStance stance = GetStance(riposter);
            switch (stance)
            {
                case MeleeStance.Counter:
                    return 1f + (Setting("Stance.Counter.RiposteDamageFactor", 1.15f) - 1f) * MeleeWeaponMastery.GetWeaponFitCoefficient(riposter, stance);
                case MeleeStance.Skirmish:
                    return 1f + (Setting("Stance.Skirmish.CounterFactor", 0.80f) - 1f) * MeleeWeaponMastery.GetWeaponFitCoefficient(riposter, stance);
                default:
                    return 1f;
            }
        }

        public void GrantPermanentUnlock(Pawn pawn, MeleeStance stance)
        {
            GetState(pawn, true)?.GrantPermanentUnlock(stance);
        }

        public void AddAttackFatigue(Pawn pawn)
        {
            AddEventFatigue(pawn, "Fatigue.MeleeAttackBase");
        }

        public void AddReceivedHitFatigue(Pawn pawn)
        {
            AddEventFatigue(pawn, "Fatigue.ReceivedMeleeHitBase");
        }

        // Caller must snapshot that the source Pawn was in Master when the melee action began.
        // This intentionally does not require the stance to remain active after the attack's fatigue event.
        public void RecoverMasterEventFatigue(Pawn pawn, bool killEvent)
        {
            PawnMeleeState state = GetState(pawn);
            if (state == null)
                return;

            string key = killEvent ? "Fatigue.Master.KillRecoveryPercent" : "Fatigue.Master.DownedRecoveryPercent";
            float maximum = Setting("Fatigue.Maximum", 100f);
            float percent = Setting(key, 10f);
            state.fatigue = Mathf.Max(0f, state.fatigue - maximum * percent / 100f);
        }

        private void AddEventFatigue(Pawn pawn, string baseSettingKey)
        {
            PawnMeleeState state = GetState(pawn);
            if (state == null || state.stance == MeleeStance.None)
                return;

            float maximum = Mathf.Max(1f, Setting("Fatigue.Maximum", 100f));
            float baseAmount = Setting(baseSettingKey, 1f);
            float multiplier = Setting("Fatigue.Multiplier." + state.stance, 1f);
            state.fatigue = Mathf.Clamp(state.fatigue + baseAmount * multiplier, 0f, maximum);

            if (state.fatigue >= maximum || CannotMaintainStance(pawn))
                state.stance = MeleeStance.None;
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();

            if (pawnStates == null || pawnStates.Count == 0)
                return;

            float maximum = Mathf.Max(1f, Setting("Fatigue.Maximum", 100f));
            float recoveryPerTick = Mathf.Max(0f, Setting("Fatigue.RecoveryPerSecond", 0.5f)) / 60f;

            // Only MSC-registered state records are visited; no map-wide or all-Pawn scan occurs.
            for (int i = pawnStates.Count - 1; i >= 0; i--)
            {
                PawnMeleeState state = pawnStates[i];
                if (state == null || state.pawn == null)
                {
                    RemoveAt(i);
                    continue;
                }

                Pawn pawn = state.pawn;
                if (state.stance != MeleeStance.None && CannotMaintainStance(pawn))
                    state.stance = MeleeStance.None;

                if (state.fatigue > 0f && recoveryPerTick > 0f)
                    state.fatigue = Mathf.Max(0f, state.fatigue - recoveryPerTick);

                if (state.fatigue >= maximum)
                    state.stance = MeleeStance.None;

                if (!state.HasPersistentData)
                    RemoveAt(i);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref pawnStates, "mscMeleePawnStates", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                RebuildIndex();
        }

        private void RebuildIndex()
        {
            if (pawnStates == null)
                pawnStates = new List<PawnMeleeState>();

            statesByPawnId.Clear();
            for (int i = pawnStates.Count - 1; i >= 0; i--)
            {
                PawnMeleeState state = pawnStates[i];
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
            PawnMeleeState state = pawnStates[index];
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

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
