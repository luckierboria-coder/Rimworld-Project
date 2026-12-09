# CSM Development Progress

## Current branch

feature/csm-m1-save-analyzer

## Current checkpoint

- Latest commit: 188acb3afd1ab074cb1b9264d3f9533f7b0e1548
- Latest GitHub Actions run: 48244352847
- CI: build, synthetic self-tests, publish and artifact upload all passed.
- Artifact: CSM-SaveAnalyzer-net10 (about 87 KB)
- No real RimWorld A/B save has been analyzed.
- No save file has been modified.
- No migration engine has been started.

## Completed

### M0 — Requirements and architecture baseline

- Frozen Mode A full-map migration.
- Frozen Mode B relocation of A's artificial colony content onto B's natural map/environment.
- Destination layout must be previewed and manually adjustable before application.
- B remains authoritative for world time, quests, history, diplomacy, factions and world data.
- A supplies colony pawns, buildings, items, inventories and supported colony-local data.
- Research completion must be unioned; unfinished progress requires a verified conflict policy.
- Unknown Mod data must be reported; critical unresolved dependencies block migration output.
- Version support must be capability-based, not pinned to a single RimWorld patch.

### M1.0 — Read-only structural analyzer

- Reads A/B .rws as XML without modifying either input.
- Computes SHA-256 and inventories structural sections, XML elements, Class attributes, version candidates and ID-like fields.
- Optional ModsConfig PackageId, expansion and load-order comparison.
- Emits JSON and Markdown reports.
- Synthetic tests and GitHub Actions CI.

### M1.1 — Scribe/object/payload inventory

- Streaming Scribe Class-node indexing and coarse object-kind classification.
- Structural path-aware recognition for maps, world objects, factions, Things, zones and areas.
- Candidate LoadID reconstruction for Thing/Pawn, Map, WorldObject, Faction, Zone, selected Area subclasses, Bill, Lord, Quest, Hediff, Gene, Ability, Tale, Battle, GameCondition and Plan.
- LoadID-shaped reference candidate indexing, resolved/unresolved candidate reporting and duplicate definition detection.
- Base64 + Deflate probing for Deflate payload fields.
- Native compressedThingMapDeflate and compressedThingMap handling.
- Decodes the compressed Thing-map payload as a candidate little-endian ushort-per-cell grid.
- Validates decoded cell count against MapInfo.Size.x × Size.y × Size.z when map size is available.
- Reports shortHash frequencies; does not map them to ThingDef names without runtime DefDatabase/back-compat data.
- Preserves non-core Class-typed XML subtrees in sidecar files with structural path, UTF-8 length and SHA-256.
- Sidecars are XML re-serializations, not byte-for-byte slices. The original save remains untouched.
- Synthetic tests cover zlib, raw Deflate fallback, raw Base64 grid, duplicate IDs, unresolved references, unknown Mod sidecars and input immutability.

## Evidence boundaries

- User-supplied Colony Relocation 1.7 IL/metadata was reopened and inspected for its Deflate helper and compressedThingMapDeflate handling.
- Public decompiled reference source from IlyaChichkov/RimworldDecompiled was inspected at revision d2d70e57a8042c08c3f7ac41659b4988d63e2491.
- The public decompiled source revision is not established as the user's exact RimWorld 1.7.4985 runtime.
- Exact current runtime behavior still requires Assembly-CSharp identity/capability probing and real saves.
- The standalone analyzer does not reference Assembly-CSharp and is not hard-coded to 1.7.4985.

## Next

### M1.2 — Dependency graph and semantic inventory

1. Associate each reference candidate with its nearest serialized owner object.
2. Build candidate object-to-object dependency edges.
3. Add explicit dependency groups for Pawn trackers, ThingOwner/container contents, bills, zones/areas, storage groups, map components and world references.
4. Add dependency severity and migration-scope classification.
5. Keep static candidate findings distinct from runtime-confirmed references.

### M1.3 — Migration preflight

- Compare Def/PackageId availability between A and B.
- Identify missing assemblies/Defs and unsupported serialized classes.
- Report ID collisions, unresolved critical references and unsupported component state.
- Produce a risk matrix; do not write or migrate saves.

### Later

- Runtime Bridge for exact game-version and API capability detection.
- Runtime Def/shortHash resolution and Scribe cross-reference validation.
- Only after preflight is reliable: migration engine and Mode A/Mode B preview.
