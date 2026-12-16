using System.Collections.Generic;
using UnityEngine;
using Verse;
using MSC.Core;
using RimWorld;

namespace MSC.Melee
{
    internal static class MeleeGizmoUtility
    {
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
            Texture2D placeholderIcon = ContentFinder<Texture2D>.Get("UI/Commands/Attack", false);

            MeleeStance[] stances =
            {
                MeleeStance.Guard, MeleeStance.Offense, MeleeStance.Skirmish,
                MeleeStance.Counter, MeleeStance.Master
            };

            foreach (MeleeStance stance in stances)
            {
                if (!MeleeStanceController.IsUnlocked(pawn, stance))
                    continue;

                bool isActive = active == stance;
                string label = stance + (isActive ? " [ON]" : "");
                string description = Description(stance) +
                    "\n\nCombat stamina / 战斗耐力: " + stamina.ToString("0.0") + " / " + maximum.ToString("0.0") +
                    "\nWeapon Mastery: " + MeleeWeaponMastery.GetCurrentCategory(pawn) + " Lv." + MeleeWeaponMastery.GetCurrentLevel(pawn) +
                    "\nClick to " + (isActive ? "deactivate" : "activate or switch to") + " this stance.";

                MeleeStance capturedStance = stance;
                yield return new Command_Action
                {
                    defaultLabel = label,
                    defaultDesc = description,
                    icon = placeholderIcon,
                    action = delegate
                    {
                        if (!MeleeStanceController.TryToggle(pawn, capturedStance, out string reason))
                            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    }
                };
            }
        }

        private static string Description(MeleeStance stance)
        {
            switch (stance)
            {
                case MeleeStance.Guard: return "Defensive melee stance.";
                case MeleeStance.Offense: return "Offensive melee stance.";
                case MeleeStance.Skirmish: return "Mobile melee stance focused on evasion and proactive attacks.";
                case MeleeStance.Counter: return "Counter-focused melee stance centered on parries and ripostes.";
                case MeleeStance.Master: return "Master melee stance focused on accuracy, critical hits, and parrying.";
                default: return "Melee stance.";
            }
        }
    }
}
