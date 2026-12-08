namespace GeopoliticalWarfare;

// Half-step multipliers keep native integer costs exact (two stacked half-step
// factors need at most quarter-tick precision). Immutable per selection scope.
public sealed record RuleOptions
{
    public static RuleOptions Default { get; } = new();
    public int AllyHalf { get; init; } = 2;
    public int FriendlyHalf { get; init; } = 3;
    public int OceanHalf { get; init; } = 3;
    public int WorldWarHalf { get; init; } = 4;
    public int ThirdPartyHalf { get; init; } = 2;
    public bool EnemyDepthBlock { get; init; } = true;
    public bool TargetAllyBlock { get; init; } = true;
    public decimal Ally => AllyHalf / 2m;
    public decimal Friendly => FriendlyHalf / 2m;
    public decimal Ocean => OceanHalf / 2m;
    public decimal WorldWar => WorldWarHalf / 2m;
    public decimal ThirdParty => ThirdPartyHalf / 2m;
    // Keep doubled/configured world-war budget <= 600 within native exact integer range.
    public int MaxNormalLimit => Math.Min(300,1200/Math.Clamp(WorldWarHalf,1,8));
    public RuleOptions Validated()
    {
        if (new[]{AllyHalf,FriendlyHalf,OceanHalf,WorldWarHalf,ThirdPartyHalf}.Any(v=>v<1||v>8))
            throw new ArgumentOutOfRangeException(nameof(RuleOptions));
        return this;
    }
}
