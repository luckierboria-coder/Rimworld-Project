# RimPacts Geopolitical Warfare M0 — development only

Target: RimWorld 1.7.9790 / .NET 10. This is the independent admission policy and tests, not an installable game mod. No game or third-party binaries are stored here.

Verified through the supplied assemblies' CLI metadata and IL call tokens: the 1.7 world search class is WorldPathing. FloodPathsWithCost accepts multiple PlanetTile start nodes, an integer edge cost callback, impassability predicate and termination callback. Native road multiplier is separate from WorldPathGrid.CalculatedMovementDifficultyAt. Ordinary and quarterly world-war offensives use RunOffensiveDirection -> PickTarget; PickTarget calls CanTarget before weighting. BuildAssaultTargets is map combat, not strategic targets. The CanTarget second parameter is defender/owner, not attacker; additional caller audit is required. Ocean native impassability and exact integer cost normalization, NPC treaty coverage, other player/strategy entry points and runtime integration remain unverified.

Build policy tests with dotnet run --project Tests/Geopolitical.Tests.csproj -c Release. The tests use an adapter double, not live game behavior.
