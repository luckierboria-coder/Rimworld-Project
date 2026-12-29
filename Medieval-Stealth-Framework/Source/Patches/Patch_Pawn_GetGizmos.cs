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
                !MedievalStealthMod.Config.Enabled)
                yield break;

            if (MSFGameComponent.CanSetPlayerSneak(pawn))
            {
                // Explicit state-setting commands are idempotent when vanilla groups
                // multiple selected Pawn Gizmos; mixed selections never invert twice.
                yield return new Command_Action
                {
                    defaultLabel = "MFSF_SneakEnter".Translate(),
                    defaultDesc = "MFSF_SneakEnterDesc".Translate(),
                    icon = TexCommand.GatherSpotActive,
                    action = () => SetSelectedSneak(pawn, true)
                };
                yield return new Command_Action
                {
                    defaultLabel = "MFSF_SneakExit".Translate(),
                    defaultDesc = "MFSF_SneakExitDesc".Translate(),
                    icon = TexCommand.GatherSpotActive,
                    action = () => SetSelectedSneak(pawn, false)
                };
            }

            if (MSFDefOf.MFSF_Telescope != null && TelescopeUtility.HasTelescope(pawn))
            {
                if (TelescopeUtility.IsObserving(pawn))
                {
                    yield return new Command_Action
                    {
                        defaultLabel = "MFSF_TelescopeStop".Translate(),
                        defaultDesc = "MFSF_TelescopeStopDesc".Translate(),
                        icon = TexCommand.CannotShoot,
                        action = () => TelescopeUtility.TryStopObserving(pawn)
                    };
                }
                else if (TelescopeUtility.CanUseTelescope(pawn, MedievalStealthMod.Config))
                {
                    var sight = MSFSightMapComponent.Get(pawn.Map);
                    bool onCooldown = sight != null && sight.TelescopeOnCooldown(pawn, out _);
                    yield return new Command_Action
                    {
                        defaultLabel = "MFSF_TelescopeObserve".Translate(),
                        defaultDesc = "MFSF_TelescopeObserveDesc".Translate(),
                        icon = TexCommand.GatherSpotActive,
                        Disabled = onCooldown,
                        disabledReason = onCooldown ? (string)"MFSF_TelescopeCooldown".Translate() : null,
                        action = () =>
                        {
                            if (Find.Targeter == null) return;
                            Find.Targeter.BeginTargeting(
                                new TelescopeTargetingSource(pawn, MedievalStealthMod.Config),
                                actionWhenFinished: null, requiresAvailableVerb: false);
                        }
                    };
                }
            }

            if (!MedievalStealthMod.Config.WorkPatrolEnabled) yield break;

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

        private static void SetSelectedSneak(Pawn source, bool sneaking)
        {
            if (!MSFGameComponent.CanSetPlayerSneak(source)) return;
            MSFGameComponent.SetSneaking(source, sneaking);
            var selected = Find.Selector?.SelectedObjectsListForReading;
            if (selected == null) return;
            for (int i = 0; i < selected.Count; i++)
                if (selected[i] is Pawn pawn && pawn.Map == source.Map &&
                    MSFGameComponent.CanSetPlayerSneak(pawn))
                    MSFGameComponent.SetSneaking(pawn, sneaking);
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
