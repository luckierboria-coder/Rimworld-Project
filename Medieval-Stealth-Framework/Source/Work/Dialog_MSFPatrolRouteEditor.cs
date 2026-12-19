using System;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>Lightweight editor for coordinate route order and route-level settings.</summary>
    public sealed class Dialog_MSFPatrolRouteEditor : Window
    {
        private readonly MSFPatrolMapComponent component;
        private readonly int routeId;
        private readonly MSFScrollPane scrollPane = new MSFScrollPane();
        private string nameBuffer;

        private static readonly int[] DwellOptions = { -1, 0, 60, 180, 300, 600 };

        public Dialog_MSFPatrolRouteEditor(MSFPatrolMapComponent mapComponent, int id)
        {
            component = mapComponent;
            routeId = id;
            nameBuffer = component?.GetRoute(routeId)?.name ?? string.Empty;
            doCloseButton = true;
            doCloseX = true;
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
        }

        public override Vector2 InitialSize => new Vector2(720f, 620f);

        public override void DoWindowContents(Rect inRect)
        {
            var route = component?.GetRoute(routeId);
            if (route == null)
            {
                Close();
                return;
            }

            float y = 0f;
            Widgets.Label(new Rect(0f, y, inRect.width, 30f),
                "MFSF_PatrolEditorTitle".Translate(route.Label));
            y += 34f;

            Widgets.Label(new Rect(0f, y, 90f, 28f), "MFSF_PatrolRouteName".Translate());
            nameBuffer = Widgets.TextField(new Rect(94f, y, 300f, 28f), nameBuffer ?? string.Empty);
            if (Widgets.ButtonText(new Rect(402f, y, 92f, 28f), "MFSF_PatrolSaveName".Translate()))
                component.SetRouteName(routeId, nameBuffer);
            y += 34f;

            if (route.NodeCount < 2)
            {
                Widgets.Label(new Rect(0f, y, inRect.width, 28f),
                    "MFSF_PatrolRouteNeedTwoNodes".Translate(route.NodeCount));
                y += 30f;
            }

            float buttonWidth = 112f;
            float gap = 6f;
            if (Widgets.ButtonText(new Rect(0f, y, buttonWidth, 28f),
                "MFSF_PatrolRouteAddNode".Translate()))
            {
                Find.DesignatorManager.Select(new Designator_MSFPatrolNode(routeId));
                Close();
                return;
            }
            if (Widgets.ButtonText(new Rect(buttonWidth + gap, y, buttonWidth, 28f),
                "MFSF_PatrolUndoNode".Translate()) && route.NodeCount > 0)
                component.RemoveNode(routeId, route.NodeCount - 1);
            if (Widgets.ButtonText(new Rect((buttonWidth + gap) * 2f, y, buttonWidth, 28f),
                "MFSF_PatrolRouteMode".Translate(route.loopMode == MSFPatrolLoopMode.Loop
                    ? "MFSF_PatrolModeLoop".Translate() : "MFSF_PatrolModePingPong".Translate())))
                component.SetRouteMode(routeId, route.loopMode == MSFPatrolLoopMode.Loop
                    ? MSFPatrolLoopMode.PingPong : MSFPatrolLoopMode.Loop);
            if (Widgets.ButtonText(new Rect((buttonWidth + gap) * 3f, y, buttonWidth, 28f),
                "MFSF_PatrolRoutePriority".Translate(route.priority)))
                component.SetRoutePriority(routeId, (route.priority + 1) % 5);
            if (Widgets.ButtonText(new Rect((buttonWidth + gap) * 4f, y, buttonWidth, 28f),
                "MFSF_PatrolRouteColor".Translate(route.colorIndex + 1)))
                component.SetRouteColor(routeId, (route.colorIndex + 1) % 8);
            y += 34f;

            int dwellIndex = Array.IndexOf(DwellOptions, route.defaultDwellTicks);
            if (dwellIndex < 0) dwellIndex = 0;
            if (Widgets.ButtonText(new Rect(0f, y, 230f, 28f),
                "MFSF_PatrolRouteDefaultDwell".Translate(
                    route.defaultDwellTicks < 0 ? "MFSF_PatrolInheritGlobal".Translate() :
                    route.defaultDwellTicks.ToString())))
                component.SetRouteDefaultDwell(routeId, DwellOptions[(dwellIndex + 1) % DwellOptions.Length]);
            if (Widgets.ButtonText(new Rect(240f, y, 150f, 28f),
                "MFSF_PatrolDeleteRoute".Translate()))
            {
                component.DeleteRoute(routeId);
                Close();
                return;
            }
            y += 38f;

            Rect outRect = new Rect(0f, y, inRect.width, inRect.height - y - 8f);
            float rowHeight = 38f;
            float viewHeight = Mathf.Max(outRect.height, route.NodeCount * rowHeight);
            Rect viewRect = new Rect(0f, 0f, outRect.width - MSFScrollPane.WidthReserve, viewHeight);
            scrollPane.SetContentHeight(viewHeight);
            scrollPane.Begin(outRect, viewRect);
            for (int i = 0; i < route.NodeCount; i++)
            {
                float rowY = i * rowHeight;
                IntVec3 cell = route.nodes[i];
                Widgets.Label(new Rect(0f, rowY, 190f, 30f),
                    "MFSF_PatrolNodeRow".Translate(i + 1, cell.x, cell.z));

                int nodeIndex = i;
                if (Widgets.ButtonText(new Rect(154f, rowY, 40f, 28f), "↑"))
                    component.MoveNode(routeId, nodeIndex, -1);
                if (Widgets.ButtonText(new Rect(198f, rowY, 40f, 28f), "↓"))
                    component.MoveNode(routeId, nodeIndex, 1);
                if (Widgets.ButtonText(new Rect(242f, rowY, 74f, 28f),
                    "MFSF_PatrolInsertAfter".Translate()))
                {
                    Find.DesignatorManager.Select(new Designator_MSFPatrolNode(routeId, nodeIndex + 1));
                    scrollPane.End(outRect);
                    Close();
                    return;
                }
                if (nodeIndex >= 1 && nodeIndex <= route.NodeCount - 3 &&
                    Widgets.ButtonText(new Rect(320f, rowY, 70f, 28f),
                        "MFSF_PatrolSplitAfter".Translate()))
                {
                    var split = component.SplitRouteAt(routeId, nodeIndex);
                    scrollPane.End(outRect);
                    Close();
                    if (split != null)
                        Find.WindowStack.Add(new Dialog_MSFPatrolRouteEditor(component, split.id));
                    return;
                }
                int overrideTicks = route.NodeDwellOverrideAt(nodeIndex);
                int nodeDwellIndex = Array.IndexOf(DwellOptions, overrideTicks);
                if (nodeDwellIndex < 0) nodeDwellIndex = 0;
                string dwellLabel = overrideTicks < 0 ? "MFSF_PatrolInherit".Translate() :
                    overrideTicks.ToString();
                if (Widgets.ButtonText(new Rect(394f, rowY, 108f, 28f),
                    "MFSF_PatrolNodeDwell".Translate(dwellLabel)))
                    component.SetNodeDwell(routeId, nodeIndex,
                        DwellOptions[(nodeDwellIndex + 1) % DwellOptions.Length]);
                if (Widgets.ButtonText(new Rect(506f, rowY, 78f, 28f),
                    "MFSF_PatrolRemoveNode".Translate()))
                {
                    component.RemoveNode(routeId, nodeIndex);
                    scrollPane.End(outRect);
                    return;
                }
            }
            scrollPane.End(outRect);
        }
    }
}
