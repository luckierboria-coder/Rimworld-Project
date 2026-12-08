# GWP Military Audit Logging

## Where logs are written
GWP writes its own audit files under the RimWorld Config folder:

`<RimWorld Config Folder>/RimPactsGWP/Logs/`

Files are named `gwp-audit-YYYYMMDD.log`. If a daily file reaches 5 MiB, numbered parts are created. Retention is limited to the newest 14 files and 100 MiB total. The ordinary RimWorld `Player.log` remains separate.

## Levels
- **0 — Off:** no GWP audit file records.
- **1 — Basic events:** integration install/uninstall, assembly discovery failures, fingerprint/Harmony failures and route-check exceptions.
- **2 — Military decision audit (default):** each GWP route eligibility check, including source hook when available, action/check type, attacker, effective defender, target tile, allowed/rejected result, rejection reason, minimum route cost, budget, origin count and world-war context.
- **3 — Detailed search trace:** Level 2 plus tile political context, uncached edge evaluations and adjusted costs, settled tiles, batch target/depth-block results, and native-search cache/flood counters.

The existing **Log rejected route details (debug)** setting continues to echo rejected routes to Player.log; it is independent of the dedicated audit level.

## Performance and limits
Audit records are enqueued in memory and written in batches by a background worker. The queue is bounded at 16,384 records. When full, new records are dropped rather than blocking the game thread; the next written batch reports the dropped count. Level 3 can produce substantial output and should be enabled only while investigating a specific issue.

The detailed trace records the native pathfinder's bounded search frontier and edge evaluations. It does **not** reconstruct the exact final route polyline or predecessor chain because the native `FloodPathsWithCost` callback does not expose predecessor links. Level 2 remains the recommended routine mode.

## Reading logs
Open the GWP audit folder shown in Mod Settings and inspect the newest `gwp-audit-*.log` file. Records are tab-separated, one event per line, with a stable schema:
`utc, tick, level, event, entryPoint, action, attacker, defender, targetTile, allowed, reason, minimumCost, budget, originCount, worldWar, detail`.

No log level changes GWP route rules. Changing the audit level affects observability only.
