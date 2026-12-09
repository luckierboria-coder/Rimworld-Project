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

The report inventories file metadata, XML root/depth, element-name counts, Class attribute values, candidate section paths, version tokens, ID-like fields, reference-shaped tokens, large/compressed-looking text nodes and optional Mod package differences.

## Analysis stages

1. File validation and SHA-256.
2. Secure XML scan with DTD prohibited and external resolver disabled.
3. Generic structural inventory without assuming a fixed patch schema.
4. Candidate save-version extraction with evidence path.
5. Candidate object/reference inventory.
6. Optional ModsConfig active package and expansion comparison.
7. A/B section-presence comparison.
8. Explicit warnings and limitations.

## Version adaptability

The analyzer has no RimWorld assembly reference and does not compile against a specific game patch. It records version tokens as evidence but does not decide runtime compatibility.

The future Runtime Bridge must:
- Record the runtime game version where available.
- Record Assembly-CSharp file/product version, module MVID and SHA-256.
- Probe required runtime types/members using reflection and capability checks.
- Produce a capability profile for map decompression, Scribe loading, cross-reference resolution, ID manager inspection, research manager access and placement validation.
- Allow read-only diagnostics on unknown profiles; disable migration and fail closed when required capabilities are unsupported.

## Current alpha limitations

- Does not decompress or semantically parse compressed map payloads.
- Does not resolve Scribe cross-references.
- Does not certify ID uniqueness.
- Does not validate Def availability or instantiate Mod components.
- Does not merge ResearchManager state.
- Does not validate Mode B building placement.
- Does not produce migration-ready certification.

## Acceptance criteria

1. Both input saves are opened read-only and remain unchanged.
2. SHA-256 and file sizes are recorded.
3. Malformed XML fails safely with a clear error.
4. DTD/external entity resolution is prohibited.
5. Candidate version fields include source paths; no patch version is hard-coded.
6. XML sections and Class attributes are inventoried without assuming one fixed schema.
7. Optional ModsConfig files produce active PackageId and expansion lists and A/B differences.
8. JSON and Markdown reports are generated.
9. Synthetic self-tests pass in CI.
10. Report explicitly states it does not certify migration safety.