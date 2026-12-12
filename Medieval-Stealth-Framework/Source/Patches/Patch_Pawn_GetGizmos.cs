using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    internal static class Patch_Pawn_GetGizmos
    {
        private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Pawn __instance)
        {
            foreach (Gizmo gizmo in values)
                yield return gizmo;

            Pawn pawn = __instance;
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Downed ||
                !pawn.IsColonistPlayerControlled || pawn.Map == null ||
                !MedievalStealthMod.Config.Enabled ||
                !MedievalStealthMod.Config.WorkPatrolEnabled)
                yield break;

            yield return new Command_Action
            {
                defaultLabel = "MFSF_PatrolManage".Translate(),
                defaultDesc = "MFSF_PatrolManageDesc".Translate(),
                icon = TexCommand.GatherSpotActive,
                action = () => OpenRouteMenu(pawn)
            };

            if (pawn.Drafted)
            {
                var component = MSFPatrolMapComponent.Get(pawn.Map);
                if (component != null && component.HasAssignedRoutes(pawn))
                {
                    yield return new Command_Toggle
                    {
                        defaultLabel = "MFSF_DraftedPatrol".Translate(),
                        defaultDesc = "MFSF_DraftedPatrolDesc".Translate(),
                        icon = TexCommand.GatherSpotActive,
                        isActive = () => component.IsDraftedPatrolling(pawn),
                        toggleAction = () =>
                        {
                            if (component.IsDraftedPatrolling(pawn))
                                component.StopDraftedPatrol(pawn);
                            else if (!component.StartDraftedPatrol(pawn))
                                Messages.Message("MFSF_DraftedPatrolStartFailed".Translate(),
                                    MessageTypeDefOf.RejectInput, false);
                        }
                    };
                }
            }
        }

        private static void OpenRouteMenu(Pawn pawn)
        {
            var component = MSFPatrolMapComponent.Get(pawn.Map);
            if (component == null) return;
            var options = new List<FloatMenuOption>();

            for (int i = 0; i < component.Routes.Count; i++)
            {
                int routeId = component.Routes[i].id;
                options.Add(new FloatMenuOption(component.Routes[i].Label,
                    () => OpenRouteActions(pawn, routeId)));
            }

            options.Add(new FloatMenuOption("MFSF_PatrolRouteCreate".Translate(), () =>
            {
                var route = component.CreateRoute();
                component.AssignRoute(pawn, route.id);
                Find.DesignatorManager.Select(new Designator_MSFPatrolNode(route.id));
            }));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void OpenRouteActions(Pawn pawn, int routeId)
        {
            var component = MSFPatrolMapComponent.Get(pawn.Map);
            var route = component?.GetRoute(routeId);
            if (route == null) return;
            bool assigned = component.IsAssignedToRoute(pawn, routeId);
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption(
                    assigned ? "MFSF_PatrolUnassign".Translate() : "MFSF_PatrolAssign".Translate(),
                    () =>
                    {
                        if (assigned) component.UnassignRoute(pawn, routeId);
                        else component.AssignRoute(pawn, routeId);
                    }),
                new FloatMenuOption("MFSF_PatrolRouteEdit".Translate(),
                    () => Find.WindowStack.Add(new Dialog_MSFPatrolRouteEditor(component, routeId)))
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
