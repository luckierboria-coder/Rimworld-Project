using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    /// <summary>
    /// Owns coordinate-only patrol routes and per-Pawn route assignments.
    /// Route edits and job selection are event-driven; this component does not
    /// scan map Things or perform route work from MapComponentTick.
    /// </summary>
    public sealed class MSFPatrolMapComponent : MapComponent
    {
        private List<MSFPatrolRoute> routes = new List<MSFPatrolRoute>();
        private List<MSFPatrolAssignment> assignments = new List<MSFPatrolAssignment>();
        private int nextRouteId = 1;

        // Transient lookup/scratch structures; rebuilt after load.
        private readonly Dictionary<int, MSFPatrolAssignment> assignmentByPawn =
            new Dictionary<int, MSFPatrolAssignment>();
        private readonly List<PatrolRouteSelectionCandidate> candidateScratch =
            new List<PatrolRouteSelectionCandidate>();
        private readonly HashSet<int> focusRouteIds = new HashSet<int>();
        private static readonly Dictionary<int, Material> RouteLineMaterials = new Dictionary<int, Material>();

        public MSFPatrolMapComponent(Map map) : base(map) { }

        internal static MSFPatrolMapComponent Get(Map map) =>
            map?.GetComponent<MSFPatrolMapComponent>();

        internal IReadOnlyList<MSFPatrolRoute> Routes => routes;

        internal MSFPatrolRoute GetRoute(int routeId)
        {
            if (routeId < 0 || routes == null) return null;
            for (int i = 0; i < routes.Count; i++)
                if (routes[i] != null && routes[i].id == routeId) return routes[i];
            return null;
        }

        internal MSFPatrolRoute CreateRoute(string name = null)
        {
            routes ??= new List<MSFPatrolRoute>();
            var route = new MSFPatrolRoute(nextRouteId++) { name = name };
            routes.Add(route);
            return route;
        }

        internal bool DeleteRoute(int routeId)
        {
            var route = GetRoute(routeId);
            if (route == null) return false;
            routes.Remove(route);
            for (int i = assignments.Count - 1; i >= 0; i--)
            {
                var assignment = assignments[i];
                if (assignment == null) continue;
                assignment.routeIds.Remove(routeId);
                if (assignment.activeRouteId == routeId)
                {
                    assignment.activeRouteId = -1;
                    ResetCursor(assignment);
                }
                if (assignment.routeIds.Count == 0)
                {
                    NotifyPawn(assignment.pawn);
                    if (assignment.pawn != null)
                        assignmentByPawn.Remove(assignment.pawn.thingIDNumber);
                    assignments.RemoveAt(i);
                }
                else if (assignment.pawn != null)
                    NotifyPawn(assignment.pawn);
            }
            return true;
        }

        internal bool AssignRoute(Pawn pawn, int routeId)
        {
            if (!ManageablePawn(pawn) || GetRoute(routeId) == null) return false;
            var assignment = AssignmentFor(pawn, true);
            if (assignment.routeIds.Contains(routeId)) return false;
            assignment.routeIds.Add(routeId);
            // Do not preselect the first assigned route. Until a Pawn has
            // actually entered a route, equal-priority choices use nearest
            // reachable-node distance as the initial selection rule.
            NotifyPawn(pawn);
            return true;
        }

        internal bool UnassignRoute(Pawn pawn, int routeId)
        {
            var assignment = AssignmentFor(pawn, false);
            if (assignment == null || !assignment.routeIds.Remove(routeId)) return false;
            if (assignment.activeRouteId == routeId)
            {
                assignment.activeRouteId = -1;
                ResetCursor(assignment);
            }
            if (assignment.routeIds.Count == 0)
            {
                assignments.Remove(assignment);
                assignmentByPawn.Remove(pawn.thingIDNumber);
            }
            NotifyPawn(pawn);
            return true;
        }

        internal bool HasAssignedRoutes(Pawn pawn)
        {
            var assignment = AssignmentFor(pawn, false);
            return assignment != null && assignment.routeIds.Count > 0;
        }

        internal bool IsDraftedPatrolling(Pawn pawn)
        {
            return AssignmentFor(pawn, false)?.draftedMode == true;
        }

        internal bool StartDraftedPatrol(Pawn pawn)
        {
            if (!MedievalStealthMod.Config.Enabled || !MedievalStealthMod.Config.WorkPatrolEnabled ||
                !ManageablePawn(pawn) || !pawn.Drafted || pawn.jobs == null) return false;
            var assignment = AssignmentFor(pawn, false);
            if (assignment == null || assignment.routeIds.Count == 0) return false;
            if (assignment.draftedMode && pawn.CurJob != null &&
                pawn.CurJob.def == MSFDefOf.MFSF_Patrol) return true;

            bool wasDraftedMode = assignment.draftedMode;
            assignment.draftedMode = true;
            if (!wasDraftedMode)
            {
                ResetCursor(assignment);
                // Replace an existing Work-patrol Job so its Work-expiry policy
                // cannot leak into the explicit drafted order.
                if (pawn.CurJob != null && pawn.CurJob.def == MSFDefOf.MFSF_Patrol)
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
            if (!TrySelectPatrolNode(pawn, out int routeId, out IntVec3 cell))
            {
                assignment.draftedMode = false;
                ResetCursor(assignment);
                return false;
            }

            Job job = JobMaker.MakeJob(MSFDefOf.MFSF_Patrol, cell);
            job.count = routeId;
            // This is an explicit drafted order, not a Work job; do not let
            // Work priority expiry replace it while the Pawn remains drafted.
            job.expiryInterval = -1;
            job.checkOverrideOnExpire = false;
            job.locomotionUrgency = LocomotionUrgency.Walk;
            if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc)) return true;

            assignment.draftedMode = false;
            ResetCursor(assignment);
            return false;
        }

        internal bool StopDraftedPatrol(Pawn pawn)
        {
            var assignment = AssignmentFor(pawn, false);
            if (assignment == null || !assignment.draftedMode) return false;
            assignment.draftedMode = false;
            ResetCursor(assignment);
            if (pawn != null && pawn.jobs != null && pawn.CurJob != null &&
                pawn.CurJob.def == MSFDefOf.MFSF_Patrol)
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            return true;
        }

        internal bool IsAssignedToRoute(Pawn pawn, int routeId)
        {
            return AssignmentFor(pawn, false)?.routeIds.Contains(routeId) == true;
        }

        internal IReadOnlyList<int> AssignedRouteIds(Pawn pawn)
        {
            return AssignmentFor(pawn, false)?.routeIds;
        }

        internal MSFPatrolRoute SplitRouteAt(int routeId, int splitAfterIndex)
        {
            var source = GetRoute(routeId);
            if (source == null || splitAfterIndex < 1 ||
                splitAfterIndex > source.NodeCount - 3) return null;

            var oldNodes = new List<IntVec3>(source.nodes);
            var created = CreateRoute(source.Label + " B");
            created.priority = source.priority;
            created.loopMode = source.loopMode;
            created.colorIndex = (source.colorIndex + 1) % 8;
            created.defaultDwellTicks = source.defaultDwellTicks;

            for (int i = splitAfterIndex + 1; i < source.NodeCount; i++)
            {
                created.AddNode(source.nodes[i]);
                created.SetNodeDwellTicks(created.NodeCount - 1,
                    source.NodeDwellOverrideAt(i));
            }
            for (int i = source.NodeCount - 1; i > splitAfterIndex; i--)
                source.RemoveNodeAt(i);

            RouteNodesEdited(routeId, oldNodes);
            return created;
        }

        internal void DrawPreviewLine(int routeId, IntVec3 cursorCell, int insertIndex = -1)
        {
            var route = GetRoute(routeId);
            if (route == null || route.NodeCount == 0 || !cursorCell.InBounds(map)) return;
            Material material = RouteLineMaterial(route);
            if (insertIndex >= 0)
            {
                if (insertIndex > 0 && insertIndex - 1 < route.NodeCount)
                {
                    IntVec3 previous = route.nodes[insertIndex - 1];
                    if (previous.InBounds(map))
                        GenDraw.DrawLineBetween(previous.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                            cursorCell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays), material, 0.14f);
                }
                if (insertIndex < route.NodeCount)
                {
                    IntVec3 next = route.nodes[insertIndex];
                    if (next.InBounds(map))
                        GenDraw.DrawLineBetween(cursorCell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                            next.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays), material, 0.14f);
                }
                return;
            }

            IntVec3 last = route.nodes[route.NodeCount - 1];
            if (!last.InBounds(map)) return;
            GenDraw.DrawLineBetween(
                last.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                cursorCell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                material, 0.14f);
        }

        internal bool AddNode(int routeId, IntVec3 cell)
        {
            var route = GetRoute(routeId);
            if (route == null || !cell.InBounds(map) || !cell.Standable(map) ||
                route.nodes.Contains(cell)) return false;
            var oldNodes = new List<IntVec3>(route.nodes);
            if (!route.AddNode(cell)) return false;
            RouteNodesEdited(routeId, oldNodes);
            return true;
        }

        internal bool InsertNode(int routeId, int index, IntVec3 cell)
        {
            var route = GetRoute(routeId);
            if (route == null || !cell.InBounds(map) || !cell.Standable(map) ||
                route.nodes.Contains(cell)) return false;
            var oldNodes = new List<IntVec3>(route.nodes);
            if (!route.InsertNode(index, cell)) return false;
            RouteNodesEdited(routeId, oldNodes);
            return true;
        }

        internal bool RemoveNode(int routeId, int index)
        {
            var route = GetRoute(routeId);
            if (route == null || index < 0 || index >= route.NodeCount) return false;
            var oldNodes = new List<IntVec3>(route.nodes);
            if (!route.RemoveNodeAt(index)) return false;
            RouteNodesEdited(routeId, oldNodes);
            return true;
        }

        internal bool MoveNode(int routeId, int index, int delta)
        {
            var route = GetRoute(routeId);
            if (route == null || index < 0 || index >= route.NodeCount) return false;
            var oldNodes = new List<IntVec3>(route.nodes);
            if (!route.MoveNode(index, delta)) return false;
            RouteNodesEdited(routeId, oldNodes);
            return true;
        }

        internal bool SetNodeDwell(int routeId, int index, int ticks)
        {
            var route = GetRoute(routeId);
            if (route == null || !route.SetNodeDwellTicks(index, ticks)) return false;
            NotifyRouteAssignments(routeId, false);
            return true;
        }

        internal bool SetRoutePriority(int routeId, int priority)
        {
            var route = GetRoute(routeId);
            if (route == null) return false;
            priority = Mathf.Clamp(priority, 0, 4);
            if (route.priority == priority) return false;
            route.priority = priority;
            NotifyRouteAssignments(routeId, false);
            return true;
        }

        internal bool SetRouteMode(int routeId, MSFPatrolLoopMode mode)
        {
            var route = GetRoute(routeId);
            if (route == null || (mode != MSFPatrolLoopMode.Loop &&
                mode != MSFPatrolLoopMode.PingPong) || route.loopMode == mode) return false;
            route.loopMode = mode;
            // Keep the current node; the new traversal mode controls the next step.
            NotifyRouteAssignments(routeId, false);
            return true;
        }

        internal bool SetRouteName(int routeId, string name)
        {
            var route = GetRoute(routeId);
            if (route == null) return false;
            route.name = name?.Trim();
            return true;
        }

        internal bool SetRouteColor(int routeId, int colorIndex)
        {
            var route = GetRoute(routeId);
            if (route == null) return false;
            route.colorIndex = Mathf.Clamp(colorIndex, 0, 7);
            return true;
        }

        internal bool SetRouteDefaultDwell(int routeId, int ticks)
        {
            var route = GetRoute(routeId);
            if (route == null) return false;
            route.defaultDwellTicks = Mathf.Clamp(ticks, -1, 3600);
            NotifyRouteAssignments(routeId, false);
            return true;
        }

        internal bool TrySelectPatrolNode(Pawn pawn, out int routeId, out IntVec3 cell)
        {
            routeId = -1;
            cell = IntVec3.Invalid;
            if (!MedievalStealthMod.Config.Enabled || !MedievalStealthMod.Config.WorkPatrolEnabled ||
                !ManageablePawn(pawn)) return false;
            var assignment = AssignmentFor(pawn, false);
            if (assignment == null || assignment.routeIds.Count == 0) return false;
            if (assignment.draftedMode && !pawn.Drafted)
            {
                assignment.draftedMode = false;
                ResetCursor(assignment);
            }
            if (assignment.draftedMode != pawn.Drafted) return false;

            PatrolRouteSelectionCandidate selected = default;
            bool found = false;
            // Priorities are bounded to 0..4. Search high to low and stop at
            // the first tier with a reachable candidate, avoiding path checks
            // for lower-priority routes that cannot win this selection.
            for (int priority = 4; priority >= 0; priority--)
            {
                candidateScratch.Clear();
                for (int i = 0; i < assignment.routeIds.Count; i++)
                {
                    var route = GetRoute(assignment.routeIds[i]);
                    if (route == null || route.NodeCount < 2 || route.priority != priority)
                        continue;
                    bool current = route.id == assignment.activeRouteId;
                    if (!TryCandidateForRoute(pawn, route, assignment, current,
                        out int nodeIndex, out int direction, out IntVec3 target)) continue;
                    candidateScratch.Add(new PatrolRouteSelectionCandidate(
                        route.id, route.priority, current,
                        pawn.Position.DistanceToSquared(target), nodeIndex, direction,
                        target.x, target.z));
                }
                if (PatrolRouteSelectionPolicy.TrySelect(candidateScratch, out selected))
                {
                    found = true;
                    break;
                }
            }
            if (!found) return false;

            if (assignment.activeRouteId != selected.RouteId)
            {
                assignment.activeRouteId = selected.RouteId;
                ResetCursor(assignment);
            }
            assignment.pendingNodeIndex = selected.NodeIndex;
            assignment.pendingDirection = selected.Direction;
            routeId = selected.RouteId;
            cell = new IntVec3(selected.CellX, 0, selected.CellZ);
            return true;
        }

        internal bool IsAssignmentActive(Pawn pawn, int routeId, IntVec3 targetCell)
        {
            var assignment = AssignmentFor(pawn, false);
            var route = GetRoute(routeId);
            if (assignment == null || assignment.activeRouteId != routeId ||
                !assignment.routeIds.Contains(routeId) || route == null || route.NodeCount < 2)
                return false;
            if (!MedievalStealthMod.Config.Enabled || !MedievalStealthMod.Config.WorkPatrolEnabled)
            {
                if (assignment.draftedMode)
                {
                    assignment.draftedMode = false;
                    ResetCursor(assignment);
                }
                return false;
            }
            if (assignment.draftedMode && !pawn.Drafted)
            {
                assignment.draftedMode = false;
                ResetCursor(assignment);
                return false;
            }
            if (assignment.draftedMode != pawn.Drafted) return false;
            // Before arrival the target is pending; after arrival it is the
            // last visited node while the Pawn is dwelling there.
            int targetIndex = assignment.pendingNodeIndex >= 0
                ? assignment.pendingNodeIndex : assignment.lastVisitedNodeIndex;
            return targetIndex >= 0 && targetIndex < route.NodeCount &&
                route.nodes[targetIndex] == targetCell &&
                targetCell.InBounds(map) && targetCell.Standable(map);
        }

        internal void MarkVisited(Pawn pawn, int routeId, IntVec3 cell)
        {
            var assignment = AssignmentFor(pawn, false);
            var route = GetRoute(routeId);
            if (assignment == null || route == null || assignment.activeRouteId != routeId)
                return;

            int index = assignment.pendingNodeIndex;
            if (index < 0 || index >= route.NodeCount || route.nodes[index] != cell)
                index = route.IndexOf(cell);
            if (index < 0) return;

            assignment.lastVisitedNodeIndex = index;
            if (assignment.pendingNodeIndex == index)
                assignment.direction = assignment.pendingDirection;
            assignment.pendingNodeIndex = -1;
            assignment.pendingDirection = assignment.direction;
        }

        internal bool TryPrepareNextNode(Pawn pawn, int routeId, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            var assignment = AssignmentFor(pawn, false);
            var route = GetRoute(routeId);
            if (assignment == null || route == null || assignment.activeRouteId != routeId ||
                route.NodeCount < 2) return false;

            if (TryNextReachable(pawn, route, assignment.lastVisitedNodeIndex,
                assignment.direction, out int nodeIndex, out int direction))
            {
                assignment.pendingNodeIndex = nodeIndex;
                assignment.pendingDirection = direction;
                cell = route.nodes[nodeIndex];
                return true;
            }
            assignment.pendingNodeIndex = -1;
            if (assignment.draftedMode)
                assignment.draftedMode = false;
            return false;
        }

        internal int DwellTicksForNode(int routeId, IntVec3 cell, int globalDefault)
        {
            var route = GetRoute(routeId);
            return route == null ? Mathf.Clamp(globalDefault, 0, 3600) :
                route.DwellTicksForNode(route.IndexOf(cell), globalDefault);
        }

        private bool TryCandidateForRoute(Pawn pawn, MSFPatrolRoute route,
            MSFPatrolAssignment assignment, bool current, out int nodeIndex,
            out int direction, out IntVec3 target)
        {
            nodeIndex = -1;
            direction = 1;
            target = IntVec3.Invalid;

            if (current && assignment.pendingNodeIndex >= 0 &&
                assignment.pendingNodeIndex < route.NodeCount)
            {
                var pending = route.nodes[assignment.pendingNodeIndex];
                if (ReachableNode(pawn, pending))
                {
                    nodeIndex = assignment.pendingNodeIndex;
                    direction = assignment.pendingDirection;
                    target = pending;
                    return true;
                }
                assignment.pendingNodeIndex = -1;
            }

            if (current && assignment.lastVisitedNodeIndex >= 0 &&
                assignment.lastVisitedNodeIndex < route.NodeCount)
            {
                if (TryNextReachable(pawn, route, assignment.lastVisitedNodeIndex,
                    assignment.direction, out nodeIndex, out direction))
                {
                    target = route.nodes[nodeIndex];
                    return true;
                }
                return false;
            }

            return TryNearestReachable(pawn, route, out nodeIndex, out direction, out target);
        }

        private bool TryNearestReachable(Pawn pawn, MSFPatrolRoute route,
            out int nodeIndex, out int direction, out IntVec3 target)
        {
            nodeIndex = -1;
            direction = 1;
            target = IntVec3.Invalid;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < route.NodeCount; i++)
            {
                var candidate = route.nodes[i];
                if (!ReachableNode(pawn, candidate)) continue;
                int distance = pawn.Position.DistanceToSquared(candidate);
                if (distance < bestDistance || (distance == bestDistance && i < nodeIndex))
                {
                    bestDistance = distance;
                    nodeIndex = i;
                    target = candidate;
                }
            }
            return nodeIndex >= 0;
        }

        private bool TryNextReachable(Pawn pawn, MSFPatrolRoute route, int lastIndex,
            int currentDirection, out int nodeIndex, out int direction)
        {
            return PatrolRouteTraversalPolicy.TryNextReachableIndex(
                route.NodeCount, lastIndex, currentDirection, route.loopMode,
                index => ReachableNode(pawn, route.nodes[index]),
                out nodeIndex, out direction);
        }

        private bool ReachableNode(Pawn pawn, IntVec3 cell)
        {
            return cell.InBounds(map) && cell.Standable(map) &&
                pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some);
        }

        private void RouteNodesEdited(int routeId, List<IntVec3> oldNodes)
        {
            var route = GetRoute(routeId);
            if (route == null || oldNodes == null) return;

            for (int i = 0; i < assignments.Count; i++)
            {
                var assignment = assignments[i];
                if (assignment == null || !assignment.routeIds.Contains(routeId)) continue;

                if (assignment.activeRouteId == routeId)
                {
                    if (PatrolRouteCursorPolicy.TryRemapLastVisited(oldNodes, route.nodes,
                        assignment.lastVisitedNodeIndex, assignment.direction, route.loopMode,
                        out int remappedIndex, out int remappedDirection))
                    {
                        assignment.lastVisitedNodeIndex = remappedIndex;
                        assignment.direction = remappedDirection;
                        assignment.pendingNodeIndex = -1;
                        assignment.pendingDirection = remappedDirection;
                    }
                    else
                        ResetCursor(assignment);
                }

                // Structural edits invalidate the current Job target. The
                // preserved cursor makes the WorkGiver/drafted order resume
                // at the next node in the edited route rather than restarting.
                NotifyPawn(assignment.pawn);
            }
        }

        private void NotifyRouteAssignments(int routeId, bool resetProgress)
        {
            for (int i = 0; i < assignments.Count; i++)
            {
                var assignment = assignments[i];
                if (assignment == null || !assignment.routeIds.Contains(routeId)) continue;
                if (resetProgress) ResetCursor(assignment);
                NotifyPawn(assignment.pawn);
            }
        }

        private static void ResetCursor(MSFPatrolAssignment assignment)
        {
            assignment.lastVisitedNodeIndex = -1;
            assignment.direction = 1;
            assignment.pendingNodeIndex = -1;
            assignment.pendingDirection = 1;
        }

        private void NotifyPawn(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || !pawn.Spawned || pawn.Map != map ||
                pawn.jobs == null) return;
            var assignment = AssignmentFor(pawn, false);
            bool resumeDrafted = assignment != null && assignment.draftedMode &&
                pawn.Drafted && assignment.routeIds.Count > 0;
            if (pawn.CurJob != null && pawn.CurJob.def == MSFDefOf.MFSF_Patrol)
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            else
                pawn.jobs.CheckForJobOverride();
            if (resumeDrafted) StartDraftedPatrol(pawn);
        }

        private bool ManageablePawn(Pawn pawn)
        {
            return pawn != null && pawn.Spawned && !pawn.Dead && !pawn.Downed &&
                pawn.IsColonistPlayerControlled && pawn.Map == map;
        }

        private MSFPatrolAssignment AssignmentFor(Pawn pawn, bool create)
        {
            if (pawn == null) return null;
            int id = pawn.thingIDNumber;
            if (assignmentByPawn.TryGetValue(id, out var cached) && cached.pawn == pawn)
                return cached;

            for (int i = 0; i < assignments.Count; i++)
            {
                var assignment = assignments[i];
                if (assignment == null || assignment.pawn != pawn) continue;
                assignmentByPawn[id] = assignment;
                return assignment;
            }
            if (!create) return null;

            var created = new MSFPatrolAssignment { pawn = pawn };
            assignments.Add(created);
            assignmentByPawn[id] = created;
            return created;
        }

        public override void MapComponentUpdate()
        {
            if (!MedievalStealthMod.Config.Enabled || !MedievalStealthMod.Config.WorkPatrolEnabled ||
                Find.CurrentMap != map || routes == null || routes.Count == 0)
            {
                focusRouteIds.Clear();
                return;
            }
            focusRouteIds.Clear();

            var designator = Find.DesignatorManager?.SelectedDesignator as Designator_MSFPatrolNode;
            if (designator != null) focusRouteIds.Add(designator.RouteId);

            var selected = Find.Selector?.SelectedObjects;
            if (selected != null)
            {
                foreach (object item in selected)
                {
                    if (!(item is Pawn pawn) || pawn.Map != map) continue;
                    var assigned = AssignedRouteIds(pawn);
                    if (assigned == null) continue;
                    for (int i = 0; i < assigned.Count; i++)
                        focusRouteIds.Add(assigned[i]);
                }
            }

            if (focusRouteIds.Count == 0) return;
            for (int i = 0; i < routes.Count; i++)
            {
                var route = routes[i];
                if (route == null || !focusRouteIds.Contains(route.id) || route.NodeCount == 0)
                    continue;
                DrawRoute(route);
            }
        }

        public override void MapComponentOnGUI()
        {
            base.MapComponentOnGUI();
            if (!MedievalStealthMod.Config.Enabled || !MedievalStealthMod.Config.WorkPatrolEnabled ||
                Find.CurrentMap != map || Event.current == null ||
                Event.current.type != EventType.Repaint || focusRouteIds.Count == 0)
                return;

            for (int i = 0; i < routes.Count; i++)
            {
                var route = routes[i];
                if (route == null || !focusRouteIds.Contains(route.id)) continue;
                for (int node = 0; node < route.NodeCount; node++)
                {
                    IntVec3 cell = route.nodes[node];
                    if (!cell.InBounds(map)) continue;
                    GenMapUI.DrawText(new Vector2(cell.x + 0.5f, cell.z + 0.5f),
                        (node + 1).ToString(), route.Color);
                }
            }
        }

        private void DrawRoute(MSFPatrolRoute route)
        {
            Material material = RouteLineMaterial(route);
            for (int i = 0; i < route.NodeCount; i++)
            {
                IntVec3 cell = route.nodes[i];
                if (!cell.InBounds(map)) continue;
                Vector3 center = cell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays);
                const float half = 0.22f;
                GenDraw.DrawLineBetween(center + new Vector3(-half, 0f, -half),
                    center + new Vector3(half, 0f, half), material, 0.12f);
                GenDraw.DrawLineBetween(center + new Vector3(-half, 0f, half),
                    center + new Vector3(half, 0f, -half), material, 0.12f);

                if (i + 1 < route.NodeCount && route.nodes[i + 1].InBounds(map))
                {
                    Vector3 next = route.nodes[i + 1].ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays);
                    GenDraw.DrawLineBetween(center, next, material, 0.18f);
                }
            }
            if (route.loopMode == MSFPatrolLoopMode.Loop && route.NodeCount > 2)
            {
                IntVec3 first = route.nodes[0];
                IntVec3 last = route.nodes[route.NodeCount - 1];
                if (first.InBounds(map) && last.InBounds(map))
                    GenDraw.DrawLineBetween(last.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                        first.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays), material, 0.18f);
            }
        }

        private static Material RouteLineMaterial(MSFPatrolRoute route)
        {
            int key = route.colorIndex;
            if (!RouteLineMaterials.TryGetValue(key, out var material))
            {
                Color color = route.Color;
                material = SolidColorMaterials.SimpleSolidColorMaterial(
                    new Color(color.r, color.g, color.b, 0.72f));
                RouteLineMaterials.Add(key, material);
            }
            return material;
        }

        internal void ClearForRemoval()
        {
            routes.Clear();
            assignments.Clear();
            assignmentByPawn.Clear();
            candidateScratch.Clear();
            focusRouteIds.Clear();
            nextRouteId = 1;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref routes, "MFSF_PatrolRoutes", LookMode.Deep);
            Scribe_Collections.Look(ref assignments, "MFSF_PatrolAssignments", LookMode.Deep);
            Scribe_Values.Look(ref nextRouteId, "MFSF_NextPatrolRouteId", 1);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                routes ??= new List<MSFPatrolRoute>();
                assignments ??= new List<MSFPatrolAssignment>();
                var routeIds = new HashSet<int>();
                routes.RemoveAll(route => route == null || route.id < 0 || !routeIds.Add(route.id));
                var originalNodesByRoute = new Dictionary<int, List<IntVec3>>();
                var duplicateRoutes = new HashSet<int>();
                int highestId = 0;
                for (int i = 0; i < routes.Count; i++)
                {
                    var route = routes[i];
                    highestId = Mathf.Max(highestId, route.id);
                    var originalNodes = new List<IntVec3>(route.nodes);
                    var seenCells = new HashSet<IntVec3>();
                    bool changed = false;
                    bool hadDuplicate = false;
                    for (int node = route.NodeCount - 1; node >= 0; node--)
                    {
                        IntVec3 cell = route.nodes[node];
                        if (!cell.InBounds(map) || !cell.Standable(map))
                        {
                            changed = true;
                            route.RemoveNodeAt(node);
                        }
                        else if (!seenCells.Add(cell))
                        {
                            changed = true;
                            hadDuplicate = true;
                            route.RemoveNodeAt(node);
                        }
                    }
                    if (changed)
                    {
                        originalNodesByRoute[route.id] = originalNodes;
                        if (hadDuplicate) duplicateRoutes.Add(route.id);
                    }
                }
                nextRouteId = Mathf.Max(nextRouteId, highestId + 1);

                assignmentByPawn.Clear();
                assignments.RemoveAll(assignment => assignment == null ||
                    assignment.pawn == null || assignment.pawn.Destroyed);
                for (int i = 0; i < assignments.Count; i++)
                {
                    var assignment = assignments[i];
                    assignment.routeIds.RemoveAll(id => !routeIds.Contains(id));
                    if (!assignment.routeIds.Contains(assignment.activeRouteId))
                    {
                        assignment.activeRouteId = -1;
                        ResetCursor(assignment);
                    }
                    if (assignment.routeIds.Count == 0) continue;
                    var activeRoute = GetRoute(assignment.activeRouteId);
                    if (activeRoute == null || activeRoute.NodeCount < 2)
                        ResetCursor(assignment);
                    else if (originalNodesByRoute.TryGetValue(activeRoute.id, out var originalNodes))
                    {
                        if (duplicateRoutes.Contains(activeRoute.id) ||
                            !PatrolRouteCursorPolicy.TryRemapLastVisited(originalNodes,
                                activeRoute.nodes, assignment.lastVisitedNodeIndex,
                                assignment.direction, activeRoute.loopMode,
                                out int remappedIndex, out int remappedDirection))
                            ResetCursor(assignment);
                        else
                        {
                            assignment.lastVisitedNodeIndex = remappedIndex;
                            assignment.direction = remappedDirection;
                            assignment.pendingNodeIndex = -1;
                            assignment.pendingDirection = remappedDirection;
                        }
                    }
                    else if (assignment.lastVisitedNodeIndex < -1 ||
                        assignment.lastVisitedNodeIndex >= activeRoute.NodeCount ||
                        assignment.pendingNodeIndex < -1 ||
                        assignment.pendingNodeIndex >= activeRoute.NodeCount)
                        ResetCursor(assignment);
                    assignmentByPawn[assignment.pawn.thingIDNumber] = assignment;
                }
                assignments.RemoveAll(assignment => assignment.routeIds.Count == 0);
            }
        }
    }
}
