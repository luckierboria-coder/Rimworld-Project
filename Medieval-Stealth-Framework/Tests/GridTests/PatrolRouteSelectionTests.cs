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

        Console.WriteLine("MFSF patrol selection/traversal: priority, current-route retention, nearest-node entry, deterministic ties, unreachable filtering, Loop, PingPong and bounded blocked-node skipping passed.");
    }
}
