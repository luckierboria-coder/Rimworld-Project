# RimPacts Geopolitical Warfare M0

Development package for the exact audited RimWorld 1.7.9790 + RimPacts binary pair. The in-game integration checkbox defaults OFF. Enable it only in a disposable test save after backing up the save.

## Build
Run the GitHub Actions workflow on branch `rimpacts-gwp-m0-dev`. The integration project stages the three required assemblies under `Mod/Assemblies`; CI creates a ZIP artifact.

## Safety
- The installer verifies exact SHA-256 hashes for the target RimWorld and RimPacts assemblies and method IL fingerprints before applying any patch.
- A mismatch aborts installation. A Harmony patch exception removes all GWP-owned patches.
- The package does not include RimWorld, RimPacts, or Harmony binaries.
- The package is not release-validated. Runtime transpiler behavior, save compatibility, TPS overhead, world-war regression and external mod interactions still require in-game testing.


See [RUNTIME_SMOKE_TEST.md](RUNTIME_SMOKE_TEST.md) for the disposable-save validation sequence. The integration setting defaults OFF.
