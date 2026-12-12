using System.Collections.Generic;
using Verse;

namespace MedievalStealth
{
    /// <summary>Saved per-Pawn route membership and traversal cursor for one map.</summary>
    internal sealed class MSFPatrolAssignment : IExposable
    {
        internal Pawn pawn;
        internal List<int> routeIds = new List<int>();
        internal int activeRouteId = -1;
        internal int lastVisitedNodeIndex = -1;
        internal int direction = 1;
        internal int pendingNodeIndex = -1;
        internal int pendingDirection = 1;
        internal bool draftedMode;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Collections.Look(ref routeIds, "routeIds", LookMode.Value);
            Scribe_Values.Look(ref activeRouteId, "activeRouteId", -1);
            Scribe_Values.Look(ref lastVisitedNodeIndex, "lastVisitedNodeIndex", -1);
            Scribe_Values.Look(ref direction, "direction", 1);
            Scribe_Values.Look(ref pendingNodeIndex, "pendingNodeIndex", -1);
            Scribe_Values.Look(ref pendingDirection, "pendingDirection", 1);
            Scribe_Values.Look(ref draftedMode, "draftedMode", false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                routeIds ??= new List<int>();
                var seen = new HashSet<int>();
                routeIds.RemoveAll(id => id < 0 || !seen.Add(id));
                direction = direction < 0 ? -1 : 1;
                pendingDirection = pendingDirection < 0 ? -1 : 1;
                if (!routeIds.Contains(activeRouteId)) activeRouteId = -1;
                if (pendingNodeIndex < 0) pendingDirection = direction;
            }
        }
    }
}
