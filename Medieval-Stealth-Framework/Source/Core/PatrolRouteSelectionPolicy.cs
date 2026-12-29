using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    public enum MSFPatrolLoopMode : byte
    {
        Loop,
        PingPong
    }

    // Pure route traversal shared by the game adapter and deterministic tests.
    internal static class PatrolRouteTraversalPolicy
    {
        internal static bool TryNextIndex(int count, int currentIndex, int currentDirection,
            MSFPatrolLoopMode mode, out int nextIndex, out int nextDirection)
        {
            nextIndex = -1;
            nextDirection = currentDirection < 0 ? -1 : 1;
            if (count < 2 || currentIndex < 0 || currentIndex >= count) return false;
            if (mode == MSFPatrolLoopMode.Loop)
            {
                nextDirection = 1;
                nextIndex = (currentIndex + 1) % count;
                return true;
            }

            int candidate = currentIndex + nextDirection;
            if (candidate < 0 || candidate >= count)
            {
                nextDirection = -nextDirection;
                candidate = currentIndex + nextDirection;
            }
            if (candidate < 0 || candidate >= count) return false;
            nextIndex = candidate;
            return true;
        }

        internal static bool TryNextReachableIndex(int count, int currentIndex,
            int currentDirection, MSFPatrolLoopMode mode, Func<int, bool> isReachable,
            out int nextIndex, out int nextDirection)
        {
            nextIndex = -1;
            nextDirection = currentDirection < 0 ? -1 : 1;
            if (isReachable == null || count < 2 || currentIndex < 0 || currentIndex >= count)
                return false;

            // PingPong needs a full out-and-back traversal to examine every node.
            int maxSteps = mode == MSFPatrolLoopMode.PingPong
                ? 2 * (count - 1) : count;
            int cursor = currentIndex;
            int direction = nextDirection;
            for (int step = 0; step < maxSteps; step++)
            {
                if (!TryNextIndex(count, cursor, direction, mode,
                    out int candidate, out int candidateDirection)) return false;
                cursor = candidate;
                direction = candidateDirection;
                if (cursor == currentIndex || !isReachable(cursor)) continue;
                nextIndex = cursor;
                nextDirection = direction;
                return true;
            }
            return false;
        }
    }

    // Remap a Pawn's last-visited cursor by node identity after route edits.
    // If that node was removed, anchor immediately before the next surviving
    // node in the old traversal order so the next selection continues forward.
    internal static class PatrolRouteCursorPolicy
    {
        internal static bool TryRemapLastVisited<T>(IReadOnlyList<T> oldNodes,
            IReadOnlyList<T> newNodes, int lastVisitedIndex, int currentDirection,
            MSFPatrolLoopMode mode, out int remappedIndex, out int remappedDirection)
        {
            remappedIndex = -1;
            remappedDirection = currentDirection < 0 ? -1 : 1;
            if (oldNodes == null || newNodes == null || newNodes.Count < 2 ||
                lastVisitedIndex < -1 || lastVisitedIndex >= (oldNodes?.Count ?? 0))
                return false;
            if (lastVisitedIndex < 0) return true;

            int preserved = IndexOf(newNodes, oldNodes[lastVisitedIndex]);
            if (preserved >= 0)
            {
                remappedIndex = preserved;
                return true;
            }
            if (oldNodes.Count < 2) return false;

            int maxSteps = mode == MSFPatrolLoopMode.PingPong
                ? 2 * (oldNodes.Count - 1) : oldNodes.Count;
            int cursor = lastVisitedIndex;
            int direction = remappedDirection;
            for (int step = 0; step < maxSteps; step++)
            {
                if (!PatrolRouteTraversalPolicy.TryNextIndex(oldNodes.Count, cursor,
                    direction, mode, out cursor, out direction))
                    return false;
                if (cursor == lastVisitedIndex) break;

                int nextSurvivor = IndexOf(newNodes, oldNodes[cursor]);
                if (nextSurvivor < 0) continue;
                if (TryFindPredecessor(newNodes.Count, nextSurvivor, mode,
                    direction, out remappedIndex, out remappedDirection))
                    return true;
            }
            return false;
        }

        private static int IndexOf<T>(IReadOnlyList<T> values, T value)
        {
            var comparer = EqualityComparer<T>.Default;
            for (int i = 0; i < values.Count; i++)
                if (comparer.Equals(values[i], value)) return i;
            return -1;
        }

        private static bool TryFindPredecessor(int count, int nextIndex,
            MSFPatrolLoopMode mode, int expectedDirection,
            out int previousIndex, out int previousDirection)
        {
            previousIndex = -1;
            previousDirection = 1;
            int preferred = expectedDirection < 0 ? -1 : 1;
            int fallbackIndex = -1;
            int fallbackDirection = 1;

            for (int pass = 0; pass < 2; pass++)
            {
                int testDirection = pass == 0 ? preferred : -preferred;
                for (int previous = 0; previous < count; previous++)
                {
                    if (!PatrolRouteTraversalPolicy.TryNextIndex(count, previous,
                        testDirection, mode, out int candidate, out int resultDirection) ||
                        candidate != nextIndex)
                        continue;

                    if (resultDirection == preferred)
                    {
                        previousIndex = previous;
                        previousDirection = testDirection;
                        return true;
                    }
                    if (fallbackIndex < 0)
                    {
                        fallbackIndex = previous;
                        fallbackDirection = testDirection;
                    }
                }
            }

            if (fallbackIndex < 0) return false;
            previousIndex = fallbackIndex;
            previousDirection = fallbackDirection;
            return true;
        }
    }

    // Pure selection policy shared by the game adapter and deterministic tests.
    // Route priority is independent of RimWorld Work tab priority.
    internal readonly struct PatrolRouteSelectionCandidate
    {
        internal readonly int RouteId;
        internal readonly int Priority;
        internal readonly bool IsCurrent;
        internal readonly int DistanceSquared;
        internal readonly int NodeIndex;
        internal readonly int Direction;
        internal readonly int CellX;
        internal readonly int CellZ;

        internal PatrolRouteSelectionCandidate(int routeId, int priority, bool isCurrent,
            int distanceSquared, int nodeIndex, int direction, int cellX, int cellZ)
        {
            RouteId = routeId;
            Priority = priority;
            IsCurrent = isCurrent;
            DistanceSquared = distanceSquared;
            NodeIndex = nodeIndex;
            Direction = direction;
            CellX = cellX;
            CellZ = cellZ;
        }
    }

    internal static class PatrolRouteSelectionPolicy
    {
        internal static bool TrySelect(IReadOnlyList<PatrolRouteSelectionCandidate> candidates,
            out PatrolRouteSelectionCandidate selected)
        {
            selected = default;
            if (candidates == null || candidates.Count == 0) return false;

            bool found = false;
            for (int i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate.RouteId < 0 || candidate.NodeIndex < 0 ||
                    candidate.DistanceSquared < 0) continue;
                if (!found || Better(candidate, selected))
                {
                    selected = candidate;
                    found = true;
                }
            }
            return found;
        }

        private static bool Better(PatrolRouteSelectionCandidate candidate,
            PatrolRouteSelectionCandidate current)
        {
            if (candidate.Priority != current.Priority)
                return candidate.Priority > current.Priority;
            if (candidate.IsCurrent != current.IsCurrent)
                return candidate.IsCurrent;
            if (candidate.DistanceSquared != current.DistanceSquared)
                return candidate.DistanceSquared < current.DistanceSquared;
            return candidate.RouteId < current.RouteId;
        }
    }
}
