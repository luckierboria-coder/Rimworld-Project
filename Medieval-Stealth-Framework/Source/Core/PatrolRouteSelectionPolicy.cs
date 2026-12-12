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
