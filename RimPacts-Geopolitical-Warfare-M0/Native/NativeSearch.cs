using GeopoliticalWarfare;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace GeopoliticalWarfare.Native;

// Development adapter only. No patches installed and no live game tests yet.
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
    private readonly Func<int, TileContext> politics;
    private readonly Func<PlanetTile, float> oceanDifficulty;
    private readonly HashSet<int> enemySettlements;
    private readonly Dictionary<int, TileContext> tileCache = new();
    private readonly Dictionary<int, float> difficultyCache = new();
    private readonly Dictionary<(int, int), int> edgeCache = new();
    private bool active;

    public NativeSearch(PlanetLayer layer, decimal currentLimit, Func<int, TileContext> politics,
        IEnumerable<int> enemySettlements, Func<PlanetTile, float> oceanDifficulty)
    {
        this.layer = layer ?? throw new ArgumentNullException(nameof(layer));
        this.currentLimit = currentLimit;
        this.politics = politics ?? throw new ArgumentNullException(nameof(politics));
        this.oceanDifficulty = oceanDifficulty ?? throw new ArgumentNullException(nameof(oceanDifficulty));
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

    private float Difficulty(PlanetTile tile, bool ocean)
    {
        if (difficultyCache.TryGetValue(tile.tileId, out float v)) return v;
        // Exactly the cached tile movement difficulty used by vanilla FindPath on land.
        // The game's 1000 impassability sentinel for ocean must never be mistaken for a sea cost.
        v = ocean ? oceanDifficulty(tile) : Find.WorldPathGrid.PerceivedMovementDifficultyAt(tile);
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
        // The cap-valued G19 replacement is independent of the underlying land/sea cost.
        bool fixedCost = !context.Unowned && !context.Own && !context.AtWar
            && !context.AllyOfTarget && !context.AllyOfAttacker && !context.SameWorldWarBloc
            && !context.FriendlyTreaty;
        if (fixedCost)
        {
            int value = decimal.ToInt32(decimal.Ceiling(currentLimit * UnitsPerCost));
            edgeCache[key] = value; return value;
        }
        float road = Find.WorldGrid.GetRoadMovementDifficultyMultiplier(from, to, null);
        float rawTicks = VanillaTicks * Difficulty(to, context.Ocean) * road;
        if (!float.IsFinite(rawTicks) || rawTicks < 1 || rawTicks >= int.MaxValue)
            throw new InvalidOperationException("Invalid native edge cost.");
        int baseTicks = (int)rawTicks; // vanilla FindPath truncates after road multiplier
        decimal? cost = Policy.EdgeCost(baseTicks / (decimal)VanillaTicks, context, currentLimit);
        if (cost is null) throw new InvalidOperationException("Native search called cost for a blocked tile.");
        int encoded = (int)decimal.Min(MaxBound + 1m,
            decimal.Round(cost.Value * UnitsPerCost, 0, MidpointRounding.AwayFromZero));
        edgeCache.Add(key, encoded); return encoded;
    }

    public decimal? MinimumCost(IReadOnlyCollection<int> sourceTiles, int targetTile,
        decimal ceiling, bool excludeEnemySettlementIntermediates)
    {
        if (active) throw new InvalidOperationException("Reentrant native world search.");
        if (!ValidId(targetTile)) return null;
        int cap = Bound(ceiling);
        bool Blocked(PlanetTile tile) =>
            (excludeEnemySettlementIntermediates && tile.tileId != targetTile && enemySettlements.Contains(tile.tileId))
            || Policy.EdgeCost(1m, Context(tile), currentLimit) is null;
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
