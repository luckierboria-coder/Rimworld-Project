# Hauler's Dream – Spike Optimizer 0.1.0 (experimental)

Target: official HD v1.25.0 release binaries, SHA-256 and module-version-ID allowlist generated from release ZIP by CI. For assemblies loaded from bytes with no Location, only MVID is available; this is a build identity check, not cryptographic verification. 1.6 and 1.7 build targets; upstream HD declares 1.6 only. 1.7 runtime compatibility is NOT established. Recompiled or modified HD binaries intentionally receive no patches.

## Scope
- StorageProgressWork.Begin/NewAccount: substitute constant read-only templates at the reviewed call sites, reducing temporary vector allocations. HD StorageWorkAccount copies and validates each input before using it. Original limits, lanes, charging, reservation and exception logic remain intact. Operation.CompatibilityLimit is untouched. Skip if target/consumer methods already have Harmony patches at initialization. Other mods patching them later are outside the guarantee.
- RouteOrderPolicy.ExactOrder: same ascending masks/indices, strict comparisons, floating addition order and tie breaks; use flat thread-local scratch arrays and set-bit enumeration. No result caching. 2–14 stops, finite nonnegative matrices, otherwise original. This is mainly a planned-route feature, not evidence of the automatic-hauling hotspot.
- Optional diagnostic: launch game with environment variable HDSO_PROFILE=1. Inclusive method duration >=8ms, rate-limited log per method. Disable for A/B performance measurements. No external writes.

## Install
Disable previous HD optimization patch. Extract zip into Mods; enable after Harmony and HD. Check startup log for [HDSO] lines. If fingerprint mismatch, no patch is active. Back up save first.

## Validation
CI compares exact route output with tagged upstream source and exercises upstream reservation/account behavior on shared templates. This is not a live-game regression or performance claim. Compare identical save, settings and game speed; record P95/P99/max tick/frame times, pawn idle count, jobs completed, haul destination and reservation failures. Test MO recipes, DBH, SeedPlease, storage changes, forced jobs, reload and multiple pawns. Remove if any new idle or errors. No persistent save data.

No changes to WorkGiver, JobGiver, task admission, priority, candidates, search budgets, Tick frequency, RNG or reservation policy. No artificial delay or null-result throttling. Actual peak improvement is unknown until game sampling.