using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using MSC.Core;

namespace MSC.Range
{
    internal static class RangedStanceGizmos
    {
        public static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> original, Pawn pawn)
        {
            if (original != null) foreach (var gizmo in original) yield return gizmo;
            if (pawn == null || !pawn.IsColonistPlayerControlled || !pawn.Drafted || pawn.Dead ||
                pawn.Downed || !pawn.RaceProps.Humanlike) yield break;
            var registry = GameComponent_RangedStanceRegistry.Instance;
            if (registry == null) yield break;
            var active = registry.GetActiveStance(pawn);
            float stamina = CombatStamina.Read(pawn), maximum = CombatStamina.Maximum;
            foreach (var def in DefDatabase<RangedStanceDef>.AllDefsListForReading)
            {
                if (!registry.IsUnlocked(pawn, def)) continue;
                var captured = def;
                bool on = active == def;
                var command = new Command_Action
                {
                    defaultLabel = "MSC_UI_Range".Translate() + ": " + def.LabelCap + (on ? (string)"MSC_UI_On".Translate() : ""),
                    defaultDesc = StanceUI.Description(def.defName, stamina, maximum, on),
                    icon = StanceUI.IconFor(def.defName),
                    action = () => {
                        if (registry.GetActiveStance(pawn) == captured) registry.ClearStance(pawn);
                        else if (!registry.TrySetStance(pawn, captured, out string reason))
                            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                        StanceHealthMarker.Sync(pawn);
                    }
                };
                if (!on && !CombatStamina.CanActivate(pawn)) command.Disable("MSC_UI_StaminaLow".Translate());
                yield return command;
            }
        }
    }
}
