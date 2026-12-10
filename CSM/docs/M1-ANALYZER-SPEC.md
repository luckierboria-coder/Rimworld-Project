# CSM M1 — Save Analyzer Specification

## Objective

Compare source save A and target save B before any migration code is allowed to run.

## Inputs

Required:
- Source .rws file A.
- Target .rws file B.

Optional:
- Source ModsConfig.xml.
- Target ModsConfig.xml.

No input is modified. Each input receives a SHA-256 fingerprint before parsing.

## Outputs

- JSON machine-readable report.
- Markdown human-readable report.
- Optional .opaque sidecar directory containing non-core Class-typed XML subtrees, each with a SHA-256 and source path in the report.

## Analysis stages

1. File validation and SHA-256.
2. Secure XML scan with DTD prohibited and external resolver disabled.
3. Generic structural inventory without assuming a fixed patch schema.
4. Candidate save-version extraction with evidence path.
5. Candidate object/reference inventory.
6. Optional ModsConfig active package and expansion comparison.
7. A/B section-presence comparison.
8. Scribe Class node inventory and coarse object-kind classification.
9. Candidate LoadID definition reconstruction for known core identity patterns.
10. LoadID-shaped reference candidate indexing, duplicate candidates and unresolved candidates.
11. Base64/Deflate payload probing for compressedThingMapDeflate, compressedThingMap, and other *Deflate fields.
12. For recognized compressed Thing-map fields, little-endian ushort per-cell grid analysis and map-size consistency checks.
13. Preservation of non-core Class-typed XML subtrees to sidecar files.
14. Explicit warnings and limitations.

## Migration preflight risk matrix

The A/B report includes a structured, evidence-linked preflight matrix in JSON and Markdown. Each finding records a stable code, severity, scope, count, evidence summary and required follow-up action.

- **Blocker candidate**: duplicate LoadID definitions, ambiguous cross-save duplicate collisions, unclassified serialized objects, or missing map/research roots.
- **Manual review**: Mod metadata/load-order differences, unresolved or ambiguous reference candidates, incomplete map-rooted closure, opaque or ambiguous Mod data, unverified colony-content classification, research/WorldPawns/ideology/shared-state adapters, DefDatabase checks, undecoded payloads, version uncertainty and Source Override preview requirements.

These severities are static evidence priorities, not runtime diagnoses. The analyzer must always set `MigrationCertified=false` and `MigrationOutputAllowed=false`; an empty risk matrix does not authorize migration. Runtime capability validation and semantic adapters remain mandatory.

## Version adaptability

The analyzer has no RimWorld assembly reference and does not compile against a specific game patch. It records version tokens as evidence but does not decide runtime compatibility.

The future Runtime Bridge must:
- Record the runtime game version where available.
- Record Assembly-CSharp file/product version, module MVID and SHA-256.
- Probe required runtime types/members using reflection and capability checks.
- Produce a capability profile for map decompression, Scribe loading, cross-reference resolution, ID manager inspection, research manager access and placement validation.
- Allow read-only diagnostics on unknown profiles; disable migration and fail closed when required capabilities are unsupported.

## Current alpha limitations

- Does not execute game Scribe ExposeData or PostLoadInit.
- Does not resolve references through the runtime CrossRefHandler or LoadedObjectDirectory.
- Does not map ThingDef short hashes to DefNames; this requires runtime DefDatabase and back-compat lookup.
- Does not certify ID uniqueness for types whose identity pattern is not yet known.
- Does not validate Def availability or instantiate Mod components.
- Does not merge ResearchManager state.
- Does not validate Mode B building placement.
- Non-core Class subtree preservation does not capture arbitrary unknown fields embedded inside core Class nodes.
- Does not produce migration-ready certification.

## Acceptance criteria

1. Both input saves are opened read-only and remain unchanged.
2. SHA-256 and file sizes are recorded.
3. Malformed XML fails safely with a clear error.
4. DTD/external entity resolution is prohibited.
5. Candidate version fields include source paths; no patch version is hard-coded.
6. XML sections and Class attributes are inventoried without assuming one fixed schema.
7. Optional ModsConfig files produce active PackageId and expansion lists and A/B differences.
8. Scribe object, LoadID, reference-candidate and compressed-payload inventory is emitted.
9. Unknown non-core Class subtrees are preserved in sidecars and hashed.
10. JSON and Markdown reports are generated.
11. Synthetic self-tests pass in CI.
12. Report explicitly states it does not certify migration safety.


### Mode B natural-environment gate

A map-local A/B LoadID collision must not be treated as an immediate Source Override candidate. Static `maps` path classification cannot distinguish natural terrain/rock/wild plants/natural roofs from player-created colony content. The report must require exact runtime natural-vs-player-created classification first; only then may a future user-selected Source Override preview be offered. B's natural environment remains authoritative.
