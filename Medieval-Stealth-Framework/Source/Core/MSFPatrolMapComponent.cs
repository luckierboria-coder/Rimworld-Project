using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    // Low-cost work patrol route cursor. Waypoints are ordinary small buildings;
    // route order follows stable Thing IDs (creation order), no per-tick route scan.
    public sealed class MSFPatrolMapComponent : MapComponent
    {
        private Dictionary<int, int> lastVisitedByPawn = new Dictionary<int, int>();

        public MSFPatrolMapComponent(Map map) : base(map) { }

        internal static MSFPatrolMapComponent Get(Map map) => map?.GetComponent<MSFPatrolMapComponent>();

        internal Thing NextWaypoint(Pawn pawn)
        {
            if (pawn == null || pawn.Map != map || !pawn.Spawned || MSFDefOf.MFSF_PatrolMarker == null)
                return null;
            List<Thing> markers = map.listerThings.ThingsOfDef(MSFDefOf.MFSF_PatrolMarker);
            if (markers == null || markers.Count == 0) return null;
            int last = lastVisitedByPawn.TryGetValue(pawn.thingIDNumber, out int id) ? id : int.MinValue;
            Thing next = null, first = null;
            int nextId = int.MaxValue, firstId = int.MaxValue;
            for (int i = 0; i < markers.Count; i++)
            {
                Thing marker = markers[i];
                if (marker == null || !marker.Spawned || marker.Map != map ||
                    marker.IsForbidden(pawn) || !pawn.CanReach(marker, PathEndMode.Touch, Danger.Some)) continue;
                int markerId = marker.thingIDNumber;
                if (markerId < firstId) { firstId = markerId; first = marker; }
                if (markerId > last && markerId < nextId) { nextId = markerId; next = marker; }
            }
            return next ?? first;
        }

        internal void MarkVisited(Pawn pawn, Thing marker)
        {
            if (pawn == null || marker == null || pawn.Map != map || marker.Map != map ||
                !marker.Spawned || marker.def != MSFDefOf.MFSF_PatrolMarker) return;
            lastVisitedByPawn[pawn.thingIDNumber] = marker.thingIDNumber;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref lastVisitedByPawn, "MFSF_PatrolLastWaypoint",
                LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                lastVisitedByPawn ??= new Dictionary<int, int>();
        }
    }
}
