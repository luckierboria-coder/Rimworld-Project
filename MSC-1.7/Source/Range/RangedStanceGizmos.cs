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
            foreach (var def in DefDatabase<RangedStanceDef>.AllDefsListForReading)
            {
                if (!registry.IsUnlocked(pawn, def)) continue;
                var captured = def;
                bool on = active == def;
                yield return new Command_Action
                {
                    defaultLabel = def.LabelCap + (on ? " [ON]" : ""),
                    defaultDesc = "MSC: Range / 远程姿态\nCombat stamina / 战斗耐力: " +
                        CombatStamina.Read(pawn).ToString("0.0") + " / " + CombatStamina.Maximum.ToString("0.0"),
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/Attack", false),
                    action = () => {
                        if (registry.GetActiveStance(pawn) == captured) registry.ClearStance(pawn);
                        else if (!registry.TrySetStance(pawn, captured, out string reason))
                            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    }
                };
            }
        }
    }
}
