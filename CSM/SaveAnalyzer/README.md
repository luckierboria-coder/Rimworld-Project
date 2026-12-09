# CSM Save Analyzer

Read-only first-stage analyzer for RimWorld Colony Save Migration.

## Build

Requires the .NET 10 SDK. This project intentionally has no RimWorld assembly reference and does not import the repository's RimWorld reference props. It is not pinned to a specific RimWorld patch version.

    dotnet build CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release
    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- --self-test

## Analyze two saves

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- analyze --source A.rws --target B.rws --source-mods-config A-ModsConfig.xml --target-mods-config B-ModsConfig.xml --out CSM-Report

Both ModsConfig arguments are optional. If either is missing, the report marks Mod/Def compatibility as incomplete.

## Alpha scope

- Opens two .rws files read-only.
- Computes SHA-256 fingerprints.
- Inventories XML element names, structural section paths, Class attributes, candidate version tokens, ID-like fields, reference-shaped tokens and large/compressed-looking text nodes.
- Optionally compares active PackageIds, known expansions and load order from two ModsConfig.xml files.
- Writes JSON and Markdown reports.
- Includes synthetic self-tests.

## Limitations

This is an inventory tool, not a migration engine. It does not decode compressed map payloads, resolve Scribe cross-references, certify ID uniqueness, validate Def availability, instantiate Mod components, merge research, validate Mode B placement or write saves. It must not be used to infer that a save is safe to migrate.

The analyzer records version tokens found in the save; it does not hard-code the current game patch. The future in-game Runtime Bridge will inspect the running game's version and assembly identity, then probe required types and members by capability. Unknown capability profiles remain read-only and cannot perform migration.