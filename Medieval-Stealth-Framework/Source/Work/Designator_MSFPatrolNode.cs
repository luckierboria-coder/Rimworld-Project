using RimWorld;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Adds ordered coordinate nodes to a route. A click creates no map Thing,
    /// Building or Designation; the selected designator can append several nodes.
    /// </summary>
    public sealed class Designator_MSFPatrolNode : Designator
    {
        public int RouteId { get; }
        private int insertIndex;

        public Designator_MSFPatrolNode(int routeId, int insertAt = -1)
        {
            RouteId = routeId;
            insertIndex = insertAt;
            defaultLabel = "MFSF_PatrolRouteAddNode".Translate();
            defaultDesc = "MFSF_PatrolRouteAddNodeDesc".Translate();
            icon = TexCommand.GatherSpotActive;
            useMouseIcon = true;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 cell)
        {
            var component = MSFPatrolMapComponent.Get(Map);
            var route = component?.GetRoute(RouteId);
            if (route == null || !cell.InBounds(Map)) return false;
            if (!cell.Standable(Map)) return "MFSF_PatrolCellNotStandable".Translate();
            if (route.IndexOf(cell) >= 0) return "MFSF_PatrolNodeDuplicate".Translate();
            return true;
        }

        public override void DesignateSingleCell(IntVec3 cell)
        {
            var component = MSFPatrolMapComponent.Get(Map);
            if (component == null) return;
            bool added;
            if (insertIndex >= 0)
            {
                added = component.InsertNode(RouteId, insertIndex, cell);
                if (added) insertIndex++;
            }
            else
                added = component.AddNode(RouteId, cell);
            if (!added)
                Messages.Message("MFSF_PatrolNodeAddFailed".Translate(),
                    MessageTypeDefOf.RejectInput, false);
            else if (component.GetRoute(RouteId)?.NodeCount == 1)
                Messages.Message("MFSF_PatrolNeedSecondNode".Translate(),
                    MessageTypeDefOf.NeutralEvent, false);
        }

        public override void SelectedUpdate()
        {
            GenUI.RenderMouseoverBracket();
            var component = MSFPatrolMapComponent.Get(Map);
            if (component != null)
                component.DrawPreviewLine(RouteId, UI.MouseCell(), insertIndex);
        }

        public override bool CanRemainSelected()
        {
            return MedievalStealthMod.Config.Enabled && MedievalStealthMod.Config.WorkPatrolEnabled &&
                Find.CurrentMap != null &&
                MSFPatrolMapComponent.Get(Find.CurrentMap)?.GetRoute(RouteId) != null;
        }
    }
}
