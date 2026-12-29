using System.Collections.Generic;
using MedievalStealth;

internal static class PatrolRouteSelectionTests
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        var candidates = new List<PatrolRouteSelectionCandidate>
        {
            new PatrolRouteSelectionCandidate(10, 2, true, 100, 3, 1, 4, 4),
            new PatrolRouteSelectionCandidate(11, 3, false, 400, 1, 1, 8, 8),
            new PatrolRouteSelectionCandidate(12, 1, false, 1, 0, 1, 0, 0)
        };
        Require(PatrolRouteSelectionPolicy.TrySelect(candidates, out var selected) &&
            selected.RouteId == 11, "Higher route priority must beat the current route.");

        candidates.Clear();
        candidates.Add(new PatrolRouteSelectionCandidate(10, 2, true, 900, 3, 1, 9, 9));
        candidates.Add(new PatrolRouteSelectionCandidate(11, 2, false, 1, 0, 1, 1, 1));
        Require(PatrolRouteSelectionPolicy.TrySelect(candidates, out selected) &&
            selected.RouteId == 10, "Current route must win a same-priority tie.");

        candidates.Clear();
        candidates.Add(new PatrolRouteSelectionCandidate(10, 2, false, 100, 3, 1, 4, 4));
        candidates.Add(new PatrolRouteSelectionCandidate(11, 2, false, 25, 1, 1, 3, 3));
        Require(PatrolRouteSelectionPolicy.TrySelect(candidates, out selected) &&
            selected.RouteId == 11, "Initial selection must choose the nearest reachable node.");

        candidates.Clear();
        candidates.Add(new PatrolRouteSelectionCandidate(12, 2, false, 25, 1, 1, 3, 3));
        candidates.Add(new PatrolRouteSelectionCandidate(10, 2, false, 25, 0, 1, 3, 3));
        Require(PatrolRouteSelectionPolicy.TrySelect(candidates, out selected) &&
            selected.RouteId == 10, "Exact ties must resolve deterministically by route ID.");

        candidates.Clear();
        candidates.Add(new PatrolRouteSelectionCandidate(10, 2, false, 25, -1, 1, 3, 3));
        Require(!PatrolRouteSelectionPolicy.TrySelect(candidates, out _),
            "Candidates without a reachable node must be ignored.");

        Require(PatrolRouteTraversalPolicy.TryNextIndex(3, 0, 1,
            MSFPatrolLoopMode.Loop, out int next, out int direction) &&
            next == 1 && direction == 1, "Loop forward.");
        Require(PatrolRouteTraversalPolicy.TryNextIndex(3, 2, 1,
            MSFPatrolLoopMode.Loop, out next, out direction) &&
            next == 0 && direction == 1, "Loop wraps to first node.");
        Require(PatrolRouteTraversalPolicy.TryNextIndex(3, 2, 1,
            MSFPatrolLoopMode.PingPong, out next, out direction) &&
            next == 1 && direction == -1, "Ping-pong reverses at the end.");
        Require(PatrolRouteTraversalPolicy.TryNextIndex(3, 0, -1,
            MSFPatrolLoopMode.PingPong, out next, out direction) &&
            next == 1 && direction == 1, "Ping-pong reverses at the beginning.");

        var oldNodes = new List<int> { 10, 20, 30 };
        var insertedBeforeCurrent = new List<int> { 10, 15, 20, 30 };
        Require(PatrolRouteCursorPolicy.TryRemapLastVisited(oldNodes, insertedBeforeCurrent,
            1, 1, MSFPatrolLoopMode.Loop, out int remapped, out int remappedDirection) &&
            remapped == 2 && remappedDirection == 1,
            "Insertion before the current node must preserve its identity.");
        Require(PatrolRouteTraversalPolicy.TryNextIndex(insertedBeforeCurrent.Count,
            remapped, remappedDirection, MSFPatrolLoopMode.Loop,
            out next, out direction) && next == 3,
            "The next node after insertion-before-current must retain route order.");

        var insertedAfterCurrent = new List<int> { 10, 20, 25, 30 };
        Require(PatrolRouteCursorPolicy.TryRemapLastVisited(oldNodes, insertedAfterCurrent,
            1, 1, MSFPatrolLoopMode.Loop, out remapped, out remappedDirection) &&
            remapped == 1 && PatrolRouteTraversalPolicy.TryNextIndex(insertedAfterCurrent.Count,
                remapped, remappedDirection, MSFPatrolLoopMode.Loop,
                out next, out direction) && next == 2,
            "A newly inserted node after the current node must be the next patrol target.");

        var removedCurrentLoop = new List<int> { 10, 30, 40 };
        var oldLoop = new List<int> { 10, 20, 30, 40 };
        Require(PatrolRouteCursorPolicy.TryRemapLastVisited(oldLoop, removedCurrentLoop,
            1, 1, MSFPatrolLoopMode.Loop, out remapped, out remappedDirection) &&
            PatrolRouteTraversalPolicy.TryNextIndex(removedCurrentLoop.Count,
                remapped, remappedDirection, MSFPatrolLoopMode.Loop,
                out next, out direction) && next == 1 && removedCurrentLoop[next] == 30,
            "Removing the current node must resume at the next surviving route node.");

        var removedPingPongEnd = new List<int> { 10, 20 };
        Require(PatrolRouteCursorPolicy.TryRemapLastVisited(oldNodes, removedPingPongEnd,
            2, 1, MSFPatrolLoopMode.PingPong, out remapped, out remappedDirection) &&
            PatrolRouteTraversalPolicy.TryNextIndex(removedPingPongEnd.Count,
                remapped, remappedDirection, MSFPatrolLoopMode.PingPong,
                out next, out direction) && next == 1 && removedPingPongEnd[next] == 20,
            "Removing the PingPong endpoint must resume at the next surviving node.");

        Require(PatrolRouteCursorPolicy.TryRemapLastVisited(oldNodes,
            new List<int> { 40, 50 }, 1, 1, MSFPatrolLoopMode.Loop,
            out remapped, out remappedDirection) == false,
            "A route with no surviving old nodes must request a safe nearest-node restart.");
        Require(PatrolRouteCursorPolicy.TryRemapLastVisited(oldNodes, insertedAfterCurrent,
            -1, 1, MSFPatrolLoopMode.Loop, out remapped, out remappedDirection) &&
            remapped == -1,
            "A route with no previously visited node must remain in initial-entry mode.");

        for (int count = 3; count <= 8; count++)
        {
            var oldSequence = new List<int>();
            for (int node = 0; node < count; node++) oldSequence.Add(node);
            foreach (MSFPatrolLoopMode mode in new[] { MSFPatrolLoopMode.Loop, MSFPatrolLoopMode.PingPong })
            {
                for (int removed = 0; removed < count; removed++)
                {
                    var newSequence = new List<int>(oldSequence);
                    newSequence.RemoveAt(removed);
                    foreach (int initialDirection in new[] { -1, 1 })
                    {
                        int cursor = removed;
                        int cursorDirection = initialDirection;
                        int expected = -1;
                        int maxSteps = mode == MSFPatrolLoopMode.PingPong
                            ? 2 * (count - 1) : count;
                        for (int step = 0; step < maxSteps; step++)
                        {
                            if (!PatrolRouteTraversalPolicy.TryNextIndex(count, cursor,
                                cursorDirection, mode, out cursor, out cursorDirection) ||
                                cursor == removed) break;
                            if (newSequence.Contains(oldSequence[cursor]))
                            {
                                expected = oldSequence[cursor];
                                break;
                            }
                        }
                        Require(expected >= 0, "A surviving route node must exist after removal.");
                        Require(PatrolRouteCursorPolicy.TryRemapLastVisited(oldSequence,
                            newSequence, removed, initialDirection, mode,
                            out remapped, out remappedDirection),
                            "Cursor remap must succeed for every single-node deletion with at least two survivors.");
                        Require(PatrolRouteTraversalPolicy.TryNextIndex(newSequence.Count,
                            remapped, remappedDirection, mode, out next, out direction) &&
                            newSequence[next] == expected,
                            "Cursor remap must preserve the first surviving node in the old traversal order.");
                    }
                }
            }
        }

        bool[] pingPongReachable = { true, false, false, false };
        Require(PatrolRouteTraversalPolicy.TryNextReachableIndex(4, 1, 1,
            MSFPatrolLoopMode.PingPong, index => pingPongReachable[index],
            out next, out direction) && next == 0 && direction == -1,
            "Ping-pong must traverse the full out-and-back route when skipping blocked nodes.");

        bool[] loopReachable = { false, false, true };
        Require(PatrolRouteTraversalPolicy.TryNextReachableIndex(3, 0, 1,
            MSFPatrolLoopMode.Loop, index => loopReachable[index],
            out next, out direction) && next == 2 && direction == 1,
            "Loop must skip blocked nodes and reach a later node.");

        bool[] onlyCurrentReachable = { false, true, false };
        Require(!PatrolRouteTraversalPolicy.TryNextReachableIndex(3, 1, 1,
            MSFPatrolLoopMode.PingPong, index => onlyCurrentReachable[index],
            out next, out direction),
            "Traversal must stop rather than idle-loop on the current node when all other nodes are blocked.");

        Console.WriteLine("MFSF patrol policies: priority, current-route retention, nearest-node entry, deterministic ties, blocked-node skipping, Loop/PingPong and exhaustive cursor remapping across edits passed.");
    }
}
