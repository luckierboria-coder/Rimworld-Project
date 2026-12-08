using GeopoliticalWarfare;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace GeopoliticalWarfare.Native;

// Runtime adapter for the opt-in build; live game path and performance tests remain outstanding.
// Use the actual native flood search; the caller supplies a scoped political snapshot.
// Search calls must be synchronous on the world thread, not nested inside another native search.
public sealed class NativeSearch : IScopedNativeSearch
{
    public const int VanillaTicks = 3300;
    public const int UnitsPerCost = VanillaTicks * 4;
    // Native termination reports integer accumulated costs as float. Stay in its exact integer range,
    // including edges saturated above the search ceiling. Never silently clamp a configured limit.
    private const int MaxBound = (1 << 23) - 2;
    private readonly PlanetLayer layer;
    private readonly decimal currentLimit;
    private readonly RuleOptions rules;
    private readonly Func<int, TileContext> politics;
    private readonly HashSet<int> enemySettlements;
    private readonly Dictionary<int, TileContext> tileCache = new();
    private readonly Dictionary<int, float> difficultyCache = new();
    private readonly Dictionary<(int, int), int> edgeCache = new();
    private bool active;

    public NativeSearch(PlanetLayer layer, decimal currentLimit, Func<int, TileContext> politics,
        IEnumerable<int> enemySettlements, RuleOptions? rules=null)
    {
        this.layer = layer ?? throw new ArgumentNullException(nameof(layer));
        this.currentLimit = currentLimit;
        this.rules = (rules??RuleOptions.Default).Validated();
        this.politics = politics ?? throw new ArgumentNullException(nameof(politics));
        this.enemySettlements = new HashSet<int>(enemySettlements);
        if (currentLimit <= 0 || currentLimit * UnitsPerCost > MaxBound)
            throw new ArgumentOutOfRangeException(nameof(currentLimit));
    }

    // Preserve exact comparisons for native scaled integer distances, including repeating
    // decimal fractions returned by the first search and used as the second ceiling.
    private static int Bound(decimal limit)
    {
        decimal units = limit * UnitsPerCost;
        decimal nearest = decimal.Round(units);
        if (decimal.Abs(units - nearest) < 0.000000000000000001m) units = nearest;
        if (units < 0 || units > MaxBound) throw new ArgumentOutOfRangeException(nameof(limit));
        return decimal.ToInt32(decimal.Floor(units));
    }

    private bool ValidId(int id) => id >= 0 && id < layer.TilesCount;

    private TileContext Context(PlanetTile tile)
    {
        if (tileCache.TryGetValue(tile.tileId, out var c)) return c;
        bool ocean = Find.WorldGrid[tile].PrimaryBiome == BiomeDefOf.Ocean;
        c = politics(tile.tileId) with { NativePassable = !Find.World.Impassable(tile), Ocean = ocean };
        tileCache.Add(tile.tileId, c);
        return c;
    }

    private float Difficulty(PlanetTile tile)
    {
        if (difficultyCache.TryGetValue(tile.tileId, out float v)) return v;
        // Exactly the cached tile movement difficulty used by vanilla FindPath on land.
        // No sea override: native impassable tiles must have been excluded before this call.
        v = Find.WorldPathGrid.PerceivedMovementDifficultyAt(tile);
        if (!float.IsFinite(v) || v <= 0 || v >= 1000)
            throw new InvalidOperationException("Invalid native movement difficulty: " + tile.tileId);
        difficultyCache.Add(tile.tileId, v);
        return v;
    }

    private int Edge(PlanetTile from, PlanetTile to)
    {
        var key = (from.tileId, to.tileId);
        if (edgeCache.TryGetValue(key, out int cached)) return cached;
        TileContext context = Context(to);
        if (Policy.EdgeCost(1m, context, currentLimit,rules) is null)
        {
            edgeCache[key] = MaxBound + 1;
            return MaxBound + 1;
        }
        // The cap-valued G19 replacement is independent of the underlying land/sea cost.
        bool fixedCost = Policy.UsesFixedCost(context,rules);
        if (fixedCost)
        {
            int value = decimal.ToInt32(decimal.Min(MaxBound+1m,decimal.Ceiling(currentLimit * rules.ThirdParty * UnitsPerCost)));
            edgeCache[key] = value; return value;
        }
        float road = Find.WorldGrid.GetRoadMovementDifficultyMultiplier(from, to, null);
        float rawTicks = VanillaTicks * Difficulty(to) * road;
        if (!float.IsFinite(rawTicks) || rawTicks < 1 || rawTicks >= int.MaxValue)
            throw new InvalidOperationException("Invalid native edge cost.");
        int baseTicks = (int)rawTicks; // vanilla FindPath truncates after road multiplier
        decimal? cost = Policy.EdgeCost(baseTicks / (decimal)VanillaTicks, context, currentLimit,rules);
        if (cost is null)
        {
            // FloodPathsWithCost's callback ordering is an engine detail; keep blocked edges
            // safely above the active search ceiling even if the cost callback is reached first.
            edgeCache[key] = MaxBound + 1;
            return MaxBound + 1;
        }
        int encoded = (int)decimal.Min(MaxBound + 1m,
            decimal.Round(cost.Value * UnitsPerCost, 0, MidpointRounding.AwayFromZero));
        edgeCache.Add(key, encoded); return encoded;
    }

    // Batch only after repeated requests for the same pair within one selection scope.
    // Enemy settlement tiles remain reachable as endpoints, but leaving one is over budget.
    // This is equivalent to excluding all other enemy settlements per target, with positive edges.
    public IReadOnlyDictionary<int, AdmissionResult> EvaluateTargets(
        IReadOnlyCollection<int> sourceTiles, IReadOnlyCollection<int> targetTiles)
    {
        if (active) throw new InvalidOperationException("Reentrant native world search.");
        var wanted = targetTiles.Distinct().Where(ValidId).ToHashSet();
        var result = new Dictionary<int, AdmissionResult>();
        if (wanted.Count == 0) return result;
        if (sourceTiles.Count == 0)
        {
            foreach (int id in wanted) result.Add(id, new(false, AdmissionReason.NoSource, null));
            return result;
        }
        // A contradictory source/blocker set is not suitable for terminal-only batching.
        // Preserve the exact per-target semantics instead.
        if (rules.EnemyDepthBlock && sourceTiles.Any(enemySettlements.Contains))
        {
            foreach (int id in wanted) result.Add(id, Admission.Evaluate(this, sourceTiles, id, currentLimit,rules.EnemyDepthBlock));
            return result;
        }
        int cap = Bound(currentLimit);
        bool Blocked(PlanetTile t) => Policy.EdgeCost(1m, Context(t), currentLimit,rules) is null;
        var starts = sourceTiles.Distinct().Where(ValidId)
            .Select(id => new PlanetTile(id, layer)).Where(t => !Blocked(t)).ToList();

        Dictionary<int,int> Flood(HashSet<int> destinations, int bound, bool terminalEnemies)
        {
            var costs = new Dictionary<int,int>();
            if (starts.Count == 0 || destinations.Count == 0) return costs;
            var pending = destinations.Where(id => !Blocked(new PlanetTile(id, layer))).ToHashSet();
            if (pending.Count == 0) return costs;
            active = true;
            try
            {
                layer.Pather.FloodPathsWithCost(starts,
                    (from,to) => terminalEnemies && enemySettlements.Contains(from.tileId)
                        ? bound + 1 : Math.Min(Edge(from,to),bound + 1),
                    Blocked,
                    (tile,cost) =>
                    {
                        if (cost > bound) return true;
                        if (pending.Remove(tile.tileId)) costs.Add(tile.tileId,(int)cost);
                        return pending.Count == 0;
                    });
            }
            finally { active = false; }
            return costs;
        }

        var ordinary = Flood(wanted, cap, false);
        var clear = ordinary.Count == 0 ? new Dictionary<int,int>() :
            (!rules.EnemyDepthBlock || enemySettlements.Count == 0) ? ordinary :
            Flood(ordinary.Keys.ToHashSet(), ordinary.Values.Max(), true);
        foreach (int id in wanted)
        {
            decimal? best = ordinary.TryGetValue(id,out int a) ? a/(decimal)UnitsPerCost : null;
            decimal? clean = clear.TryGetValue(id,out int c) ? c/(decimal)UnitsPerCost : null;
            result.Add(id,Admission.FromCosts(best,clean,currentLimit));
        }
        return result;
    }

    public decimal? MinimumCost(IReadOnlyCollection<int> sourceTiles, int targetTile,
        decimal ceiling, bool excludeEnemySettlementIntermediates)
    {
        if (active) throw new InvalidOperationException("Reentrant native world search.");
        if (!ValidId(targetTile)) return null;
        int cap = Bound(ceiling);
        bool Blocked(PlanetTile tile) =>
            (excludeEnemySettlementIntermediates && tile.tileId != targetTile && enemySettlements.Contains(tile.tileId))
            || Policy.EdgeCost(1m, Context(tile), currentLimit,rules) is null;
        var starts = sourceTiles.Distinct().Where(ValidId)
            .Select(id => new PlanetTile(id, layer)).Where(t => !Blocked(t)).ToList();
        if (starts.Count == 0) return null;
        var target = new PlanetTile(targetTile, layer);
        if (Blocked(target)) return null;
        int? best = null;
        active = true;
        try
        {
            layer.Pather.FloodPathsWithCost(starts,
                (from, to) => Math.Min(Edge(from, to), cap + 1),
                Blocked,
                (tile, cost) =>
                {
                    if (cost > cap) return true;
                    if (tile.tileId != targetTile) return false;
                    best = (int)cost;
                    return true;
                });
        }
        finally { active = false; }
        return best.HasValue ? best.Value / (decimal)UnitsPerCost : null;
    }
}
