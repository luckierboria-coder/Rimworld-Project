using RimWorld;
using Verse;

namespace MSC.Melee
{
    public static class MeleeStanceController
    {
        public static bool IsUnlocked(Pawn pawn, MeleeStance stance)
        {
            if (pawn == null || stance == MeleeStance.None || !pawn.RaceProps.Humanlike)
                return false;

            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(pawn);
            if (state != null && state.IsPermanentlyUnlocked(stance))
                return true;

            int meleeLevel = pawn.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0;
            switch (stance)
            {
                case MeleeStance.Guard:
                case MeleeStance.Offense:
                    return meleeLevel >= Setting("Unlock.GuardOffense", 6f);
                case MeleeStance.Skirmish:
                case MeleeStance.Counter:
                    return meleeLevel >= Setting("Unlock.SkirmishCounter", 12f);
                case MeleeStance.Master:
                    return meleeLevel >= Setting("Unlock.Master", 18f);
                default:
                    return false;
            }
        }

        public static bool TryToggle(Pawn pawn, MeleeStance requested, out string failureReason)
        {
            failureReason = null;
            if (pawn == null || requested == MeleeStance.None || !pawn.RaceProps.Humanlike)
            {
                failureReason = "MSC: Melee — invalid Pawn or stance.";
                return false;
            }

            MeleeGameComponent component = MeleeGameComponent.Instance;
            if (component == null)
            {
                failureReason = "MSC: Melee — game state is not ready.";
                return false;
            }

            PawnMeleeState state = component.GetState(pawn, true);
            if (state.stance == requested)
            {
                state.stance = MeleeStance.None;
                component.NotifyStateChanged(state);
                return true;
            }

            if (pawn.Dead || pawn.Downed || pawn.health == null || pawn.health.capacities == null ||
                pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness) <
                PawnCapacityDefOf.Consciousness.minForCapable)
            {
                failureReason = "MSC: Melee — a downed or unconscious Pawn cannot enter a stance.";
                return false;
            }

            if (pawn.Faction == Faction.OfPlayer && !pawn.Drafted)
            {
                failureReason = "MSC: Melee — draft the Pawn before activating a stance.";
                return false;
            }

            if (!IsUnlocked(pawn, requested))
            {
                failureReason = "MSC: Melee — this stance is not unlocked by Melee skill or training.";
                return false;
            }

            if (state.fatigue > Setting("Fatigue.ActivationThreshold", 75f))
            {
                failureReason = "MSC: Melee — fatigue is above the stance activation threshold.";
                return false;
            }

            // No cooldown and no fatigue cost for switching.
            state.stance = requested;
            component.NotifyStateChanged(state);
            return true;
        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
