using System.Collections.Generic;
using UnityEngine;
using Verse;
using MSC.Core;
using RimWorld;

namespace MSC.Melee
{
    internal static class MeleeGizmoUtility
    {
        private static readonly MeleeStance[] stances =
        {
            MeleeStance.Guard, MeleeStance.Offense, MeleeStance.Skirmish,
            MeleeStance.Counter, MeleeStance.Master
        };

        public static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> original, Pawn pawn)
        {
            if (original != null)
                foreach (Gizmo gizmo in original)
                    yield return gizmo;

            foreach (Gizmo gizmo in GetStanceGizmos(pawn))
                yield return gizmo;
        }

        private static IEnumerable<Gizmo> GetStanceGizmos(Pawn pawn)
        {
            if (pawn == null || !pawn.IsColonistPlayerControlled || !pawn.Drafted ||
                pawn.Dead || pawn.Downed || !pawn.RaceProps.Humanlike)
                yield break;

            MeleeGameComponent component = MeleeGameComponent.Instance;
            if (component == null)
                yield break;

            PawnMeleeState state = component.GetState(pawn);
            MeleeStance active = state?.stance ?? MeleeStance.None;
            float stamina = CombatStamina.Read(pawn);
            float maximum = CombatStamina.Maximum;

            foreach (MeleeStance stance in stances)
            {
                if (!MeleeStanceController.IsUnlocked(pawn, stance))
                    continue;

                bool isActive = active == stance;
                string key = "MSC_Melee_" + stance;
                string label = "MSC_UI_Melee".Translate() + ": " + key.Translate() +
                    (isActive ? (string)"MSC_UI_On".Translate() : "");
                string description = StanceUI.Description(key, stamina, maximum, isActive);

                MeleeStance capturedStance = stance;
                var command = new Command_Action
                {
                    defaultLabel = label,
                    defaultDesc = description,
                    icon = StanceUI.IconFor(key),
                    action = delegate
                    {
                        if (!MeleeStanceController.TryToggle(pawn, capturedStance, out string reason))
                            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    }
                };
                if (!isActive && !CombatStamina.CanActivate(pawn)) command.Disable("MSC_UI_StaminaLow".Translate());
                yield return command;
            }
        }

    }
}
