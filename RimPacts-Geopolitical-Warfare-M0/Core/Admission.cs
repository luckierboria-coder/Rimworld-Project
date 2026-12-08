namespace GeopoliticalWarfare;
public readonly record struct TileContext(bool NativePassable, bool Ocean, bool Unowned, bool Own, bool AtWar, bool AllyOfTarget, bool AllyOfAttacker, bool SameWorldWarBloc, bool FriendlyTreaty);
public static class Policy
{
    public const decimal DefaultLimit = 60m;
    public static decimal Limit(decimal configured, bool worldWar)
    {
        if (configured <= 0) throw new ArgumentOutOfRangeException(nameof(configured));
        return worldWar ? checked(configured * 2m) : configured;
    }
    public static decimal? EdgeCost(decimal nativeCost, TileContext tile, decimal currentLimit)
    {
        if (currentLimit <= 0) throw new ArgumentOutOfRangeException(nameof(currentLimit));
        if (!tile.NativePassable) return null;
        if (nativeCost <= 0) throw new ArgumentOutOfRangeException(nameof(nativeCost));
        decimal political;
        if (tile.Unowned || tile.Own || tile.AtWar) political = 1m;
        else if (tile.AllyOfTarget) return null;
        else if (tile.AllyOfAttacker || tile.SameWorldWarBloc) political = 1m;
        else if (tile.FriendlyTreaty) political = 1.5m;
        else return currentLimit;
        return checked(nativeCost * political * (tile.Ocean ? 1.5m : 1m));
    }
}
public interface IScopedNativeSearch
{
    decimal? MinimumCost(IReadOnlyCollection<int> sourceTiles, int targetTile, decimal ceiling, bool excludeEnemySettlementIntermediates);
}
public enum AdmissionReason { Allowed, NoSource, NoRouteWithinLimit, EnemyDepthBlocked }
public readonly record struct AdmissionResult(bool Allowed, AdmissionReason Reason, decimal? MinimumCost);
public static class Admission
{
    public static AdmissionResult Evaluate(IScopedNativeSearch search, IReadOnlyCollection<int> sources, int target, decimal limit)
    {
        ArgumentNullException.ThrowIfNull(search); ArgumentNullException.ThrowIfNull(sources);
        if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
        if (sources.Count == 0) return new(false, AdmissionReason.NoSource, null);
        decimal? best = search.MinimumCost(sources, target, limit, false);
        if (best is null || best.Value > limit) return new(false, AdmissionReason.NoRouteWithinLimit, best);
        if (best.Value < 0) throw new InvalidOperationException("Invalid native path cost.");
        decimal? unblocked = search.MinimumCost(sources, target, best.Value, true);
        return FromCosts(best, unblocked, limit);
    }
    // The same decision rule is used by single-target and batched native queries.
    public static AdmissionResult FromCosts(decimal? best, decimal? unblocked, decimal limit)
    {
        if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
        if (best is null || best.Value > limit) return new(false, AdmissionReason.NoRouteWithinLimit, best);
        if (best.Value < 0 || (unblocked is not null && unblocked.Value < best.Value))
            throw new InvalidOperationException("Inconsistent native searches or snapshot.");
        return unblocked == best ? new(true, AdmissionReason.Allowed, best) : new(false, AdmissionReason.EnemyDepthBlocked, best);
    }
}
