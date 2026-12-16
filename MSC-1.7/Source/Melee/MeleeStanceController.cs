using RimWorld;
using Verse;
using MSC.Core;

namespace MSC.Melee
{
    public static class MeleeStanceController
    {
        public static bool IsUnlocked(Pawn pawn, MeleeStance stance)
            => PermanentStanceUnlocks.MeleeUnlocked(pawn, stance);

        public static bool TryToggle(Pawn pawn, MeleeStance requested, out string failureReason)
        {
            failureReason = null;
            if (pawn == null || requested == MeleeStance.None || !pawn.RaceProps.Humanlike)
            {
                failureReason = "MSC_Err_MeleeInvalid".Translate();
                return false;
            }

            MeleeGameComponent component = MeleeGameComponent.Instance;
            if (component == null)
            {
                failureReason = "MSC_Err_GameState".Translate();
                return false;
            }

            PawnMeleeState state = component.GetState(pawn, true);
            if (state.stance == requested)
            {
                state.stance = MeleeStance.None;
                component.NotifyStateChanged(state);
                StanceHealthMarker.Sync(pawn);
                return true;
            }

            if (pawn.Dead || pawn.Downed || pawn.health == null || pawn.health.capacities == null ||
                pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness) <
                PawnCapacityDefOf.Consciousness.minForCapable)
            {
                failureReason = "MSC_Err_Downed".Translate();
                return false;
            }

            if (pawn.Faction == Faction.OfPlayer && !pawn.Drafted)
            {
                failureReason = "MSC_Err_Draft".Translate();
                return false;
            }

            if (!IsUnlocked(pawn, requested))
            {
                failureReason = "MSC_Err_MeleeUnlock".Translate();
                return false;
            }

            if (!CombatStamina.CanActivate(pawn))
            {
                failureReason = "MSC_UI_StaminaLow".Translate();
                return false;
            }

            // No cooldown and no fatigue cost for switching.
            global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?.ClearStance(pawn);
            state.stance = requested;
            component.NotifyStateChanged(state);
            StanceHealthMarker.Sync(pawn);
            return true;
        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
