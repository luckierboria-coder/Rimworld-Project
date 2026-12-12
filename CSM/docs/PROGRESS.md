> **Agent instruction:** This file is a historical progress log, not the source of truth for project direction. Before any CSM work, read [`CSM/DEVELOPMENT-ROADMAP.md`](../DEVELOPMENT-ROADMAP.md); it overrides stale, superseded or unapproved notes in this log.

---

# CSM Development Progress

## Current branch

feature/csm-m1-save-analyzer

## Current checkpoint

- Current branch: `feature/csm-m1-save-analyzer`.
- M1.1 Scribe/XML inventory and M1.2.1–M1.2.6 static reference/dependency analysis are implemented, including namespace-aware LoadID candidates, subsystem and relationship candidates, Def-name inventory, embedded/ModsConfig comparisons, map-rooted dependency closure, cross-save collision preflight and PE metadata inspection.
- M1.3 static migration preflight is implemented. It always fails closed (`MigrationCertified=false`, `MigrationOutputAllowed=false`). Mode B map-local conflicts still require exact runtime natural-vs-player-created classification before Source Override can be considered.
- Analyzer version remains `0.4.0-alpha`; the analyzer is read-only and patch-version independent.
- M1.4 streams high-cardinality records to temporary JSONL files during parsing/resolution: objects, LoadID definitions, structural containment, Def-reference candidates, raw/resolved LoadID references, dependency edges, unresolved-reference records and opaque-node metadata. Complete JSONL files are copied into the verified index ZIP; JSON/Markdown retain at most 500 samples per large collection.
- LoadID identity handling uses unique/duplicate dictionaries during per-save reference resolution, then writes an externally sorted LoadID definition stream into each verified index ZIP. In A/B mode, A's identity dictionaries are released before B is scanned; B's dictionaries are released before collision comparison, which merge-joins the two sorted archive streams. Map closure reads structural-containment and dependency-edge JSONL records on demand through compact parent/source-path-to-byte-offset indexes.
- Latest code commit: `60c9efcf2bf097433b4e8ebc5dd12c29be617085`. GitHub Actions run `48917435685` passed .NET build, synthetic self-tests, Linux portable publish/self-test, Windows portable publish/self-test, and all three artifact uploads.
- Synthetic coverage includes 5,001 object records, 5,001 LoadID definitions, 5,001 Def-reference candidates, 15,003 LoadID reference/dependency-edge records, 5,001 unresolved-reference records and a separate 501-node Mod-class opaque fixture. Report samples remain bounded while complete records are archived.
- Temporary JSONL spool cleanup is tested. Index ZIP entries are re-opened and verified by record count, uncompressed byte count and SHA-256; the embedded manifest and whole-archive hash are also verified/reported.
- Important remaining limitation: the analyzer is not yet bounded-memory. Each individual save still uses unique/duplicate LoadID dictionaries during reference resolution and an object-path-to-definition-offset dictionary. Compact parent/source-path-to-offset indexes, A/B collision/source-only/target-only report lists, and compressed-payload/dependency-closure/truncated-text metadata still scale with save size. Preliminary resource telemetry is available, but representative real-save memory profiling and acceptance remain outstanding.
- A private source save and matching ModsConfig.xml were inspected locally in an earlier workflow. Neither file, its hashes, colony identifiers nor its Mod list are committed to this public repository.
- The C# analyzer has not yet completed the user's private real-save functional acceptance test. That test must compare embedded save Mod metadata with the matching ModsConfig and validate parser/report behavior; it is not intended to extract migration data. No target B save has been supplied.
- Original saves remain read-only. No migration engine or save-writing code has been started; this analyzer remains the foundation for the future migration Mod.
## Frozen M0 requirements

- Mode A: transfer the selected source map as a full map unit while retaining target B's world.
- Mode B: preserve B's destination natural environment and move A's artificial colony content.
- Mode B placement must be previewed and manually adjustable before application; multi-cell objects remain atomic and are revalidated after adjustment.
- B remains authoritative for world time, quests, history, diplomacy, factions and world data.
- A supplies colony pawns, buildings, items, inventories and supported colony-local data.
- Research completion must be unioned; unfinished progress requires a verified conflict policy.
- Unknown Mod data must be reported; critical unresolved dependencies block migration output.
- Version support must be capability-based, not pinned to a single RimWorld patch.

## Completed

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
- Base64 + raw Deflate/zlib probing for Deflate payload fields.
- Map dimensions are inherited by nested payloads; generic grid payloads report conservative 1/2/4/8-byte-per-cell or packed-bit size candidates where lengths match.
- Native compressedThingMapDeflate and compressedThingMap handling.
- Decodes compressed Thing-map payloads as candidate little-endian ushort-per-cell grids and validates cell count against MapInfo.Size where available.
- Reports shortHash frequencies; does not map them to ThingDef names without runtime DefDatabase/back-compat data.
- Preserves fully qualified non-core Class-typed XML subtrees as entries in one compressed ZIP archive, with structural path, UTF-8 length and SHA-256.
- Unqualified Class names are now treated as ambiguous rather than automatically classified as Mod classes. This avoids mistaking common vanilla serialized types such as Pawn, Plant, Building and ThingWithComps for Mod types.
- Sidecars are XML re-serializations, not byte-for-byte slices. The original save remains untouched.
- Synthetic tests cover zlib, raw Deflate fallback, raw Base64 grid, duplicate IDs, unresolved references, unknown Mod sidecars, unqualified-Class ambiguity and input immutability.

### M1.2 — Static dependency graph (initial)

- Each stored LoadID-shaped text candidate is associated with its nearest serialized Class node.
- Candidate edges record source Class/path/kind, source LoadID when indexed, field name, target LoadID/prefix/kind, target definition count, static resolution status, potential-impact tier and migration scope.
- Direct identity fields on their owning Class object are excluded from outgoing edges; this prevents an object's own ID from becoming a false self-dependency.
- Edge confidence is explicitly labeled as a static LoadID-shaped text candidate, not a runtime-confirmed Scribe_References edge.
- All detected owner-associated candidates are retained as in-memory dependency edges; no fixed 10,000-edge sample cap remains. This is complete for a successful run but not yet bounded-memory.
- Candidate edges are grouped into Pawn trackers/state, ThingOwner/container contents, bills/work orders, zones/areas, storage groups, map/game components, world objects, faction/research state, map Things/buildings and global state.
- Unqualified Class names are reported separately as ambiguous and are not emitted as Mod archive entries.
- Added analyze-source so an A save can be inventoried before target B exists; it also compares embedded meta/modIds with the supplied ModsConfig activeMods list and order.
- Bundled unknown Mod XML snapshots into a single compressed archive rather than creating thousands of loose files.

## Evidence boundaries

- User-supplied Colony Relocation 1.7 IL/metadata was inspected for its Deflate helper and compressedThingMapDeflate handling.
- Public decompiled reference source from IlyaChichkov/RimworldDecompiled was inspected at revision d2d70e57a8042c08c3f7ac41659b4988d63e2491.
- The public decompiled source revision is not established as the user's exact current game runtime.
- A private real source save was inspected locally for XML structure, Mod metadata agreement, map dimensions, map payload decoding and research-manager shape. The save and its identifying metadata were not committed.
- The independent local scan confirms the source save uses Base64 + raw Deflate payloads for its map grids; the native compressed Thing map decodes to a 16-bit-per-cell grid whose cell count matches the map dimensions.
- The current C# analyzer has passed synthetic CI tests. The private source save has not yet been processed by the C# executable in this environment.
- Exact runtime behavior still requires Assembly-CSharp identity/capability probing and a game-runtime load test.
- The standalone analyzer does not reference Assembly-CSharp and is not hard-coded to a specific 1.7 patch.

## Next

### M1.4.11 — Remove the remaining owner-path dictionary

- Replace the object-path-to-definition-offset dictionary with an external sorted path index and streaming merge join, or a scan-time owner-resolution strategy.
- Reduce parent/source-path-to-offset dictionaries further if profiling shows they remain dominant.
- Stream collision, source-only and target-only report outputs or retain bounded report samples with complete counts and archive entries.

### M1.4.12 — Real-save profiling and acceptance

- Run the analyzer against the user's private real source save and matching ModsConfig only after the synthetic suite remains green; keep all private save data, identifiers, hashes and Mod lists out of the public repository.
- Capture per-stage peak working set, sampled managed heap, elapsed time, temporary disk usage and output archive size.
- Include representative large maps, dense references, many Mod classes and large compressed payloads.
- Define a memory/disk/time budget and do not claim bounded memory until measurements support it.

### M1.5 — Canonical object model

- Consolidate Pawn, Thing, Map, WorldObject, Faction, ResearchManager, Zone/Area and component candidates into explicit model records.
- Separate serialized object identity, direct ownership, structural containment, cross-reference candidates and scalar Def references.
- Record unknown fields and Mod component payloads without claiming they are understood.
- Keep all classifications evidence-linked and explicitly static until runtime validation exists.

### M2 — ModsConfig and runtime compatibility analysis

- Finish embedded save `meta/modIds` versus the exact supplied `ModsConfig.xml` comparison.
- Compare PackageId presence and load order without treating a package-list match as proof that all Defs or assemblies are available.
- Prepare exact-build runtime capability checks as a separate layer; do not let static analysis authorize migration.

### Later

- Runtime Bridge for exact game-version and API capability detection.
- Runtime Def/shortHash resolution and Scribe cross-reference validation.
- Only after parser and preflight acceptance: migration engine and Mode A/Mode B preview.
## M1.2.1 incremental checkpoint — 2026-12-10

- Approved Mode B Source Override recorded in M0 baseline (776a402); implementation remains M2.
- Static Class containment records added independently from reference candidate edges; opaque subtree scanning retains enclosing Class and inherited map context (97bdad5).
- Reference evidence labels distinguish likely incidental scalar text, identity-like fields, collection entries, reference-like field names and generic LoadID-shaped text. Def/recipe scalar fields excluded. Duplicate target matches now explicitly labeled ambiguous rather than unique. The `Resolved` boolean now means exactly one indexed target candidate; duplicates are ambiguous and have no selected target path. This is still static XML evidence, not runtime certification.
- Markdown reports include evidence and resolution labels (e110e24).
- Synthetic regression assertions cover nested opaque containment, incidental text and duplicate-target ambiguity; the earlier CI run for that increment passed.
- Remaining: bounded-memory/disk-backed indexing, classless nodes and exact ownership adapters, runtime Def/ShortHash mapping, and game-runtime validation. Real-save C# execution is intentionally deferred until CSM's parser and synthetic validation work is complete. No private data committed. No migration code implemented.

## M1.2.2 initial implementation checkpoint — 2026-12-10

- Removed the fixed 5,000 serialized-object storage cap. Every indexed Scribe Class object is retained in the current in-memory result.
- Removed the fixed 10,000 reference-candidate storage cap. Every candidate and associated dependency edge is retained in the current in-memory result.
- Added path-based `MigrationDomain` candidates to serialized objects and dependency edges: map container, colony map content, world-pawn, world authority, research merge, shared ideology, shared/global dependency, and unclassified.
- Added synthetic tests with 5,001 serialized objects and 10,002 references/edges, plus a domain-classification fixture.
- Updated report output to show complete stored record counts and domain summaries.
- Important limitation: the index is now uncapped but still fully materialized in memory. This removes silent truncation; it is not yet a bounded-memory/disk-backed index. Large-save memory profiling and external-memory indexing remain required before declaring M1 complete.
- Migration-domain labels are structural heuristics only, not runtime-confirmed ownership or final A/B migration decisions.
- Next: semantic adapters for Pawn/Thing/Map/World and manager ownership; Def/ShortHash resolution design; then disk-backed index/streaming report and large-save stress tests.
- No migration engine or save-writing code added. Source and target saves remain read-only.

### M1.2.2 follow-up — documentation and CLI consistency

- Analyzer version advanced to 0.3.0-alpha.
- CLI help and warnings now reflect that supported map payloads are decoded for structural inspection; grid semantics and shortHash-to-Def resolution remain unverified without the exact game runtime.
- README now states that Save Analyzer is the read-only analysis foundation for the migration engine, not an unrelated standalone end product.
- README documents uncapped in-memory indexing and the current memory-scaling limitation.

### M1.2.2 object relationship model — 2026-12-10

- Indexed objects now retain their nearest enclosing serialized Class path and Class name.
- Added static relationship candidates for container children, components, map residents, WorldPawns registry members, world-object registry members, faction registry members, nested serialized objects and top-level serialized objects.
- Added synthetic coverage for a ThingOwner-nested Thing and a ThingComp nested under a Thing-like parent.
- Relationship labels remain XML structure heuristics, not proof of actual ThingOwner ownership, component lifecycle or runtime registry membership.
- Markdown reports now include object relationship candidate counts.

### M1.2.2 ModConfig comparison refinement — 2026-12-10

- ModsConfig activeMods and knownExpansions lists now preserve original order and duplicate entries instead of de-duplicating during parsing.
- Single-source and A/B reports expose duplicate PackageIds separately from missing/extra PackageIds and load-order differences.
- Added synthetic regression coverage for duplicate PackageIds and their appearance in the single-source comparison result.
- Analyzer version is 0.3.0-alpha.

## M1.2.2 — Namespace-aware graph and subsystem candidates (in progress)

- LoadID definitions and reference candidates now retain a canonical namespace independently of coarse object kind.
- Dependency edges retain source and target namespaces. Exact full LoadID matching is used; equal numeric suffixes in `Thing_`, `Map_` and `WorldObject_` namespaces remain distinct.
- Resolution is strict: only exactly one indexed target definition is considered uniquely resolved. Duplicate targets are ambiguous, and no arbitrary target path is assigned. The `Resolved` and `TargetResolved` booleans mean unique resolution only.
- Unique dependency edges expose the exact target object's structural path. Ambiguous duplicate reports retain all candidate definition paths.
- Added separate unique/ambiguous/unresolved candidate counts and deterministic edge ordering.
- Added subsystem candidates for Map containers/residents, WorldPawns, world objects, factions, research, BillStack, zones, areas, storage groups, map/game components, Pawn tracker/state and ThingOwner containers. Edge records include the source subsystem candidate.
- Synthetic fixtures cover parent-object context, component/container relationships, namespace isolation, unique target-node linking, ambiguous target non-linking, and BillStack/zone/area/storage/component/Pawn tracker subsystem candidates.
- All labels remain static structural candidates, not runtime ownership, Scribe reference or migration-authority proof.
- Current code changes are undergoing CI. Do not process the user's real save yet; use it only after the CSM parser and synthetic validation work is complete.

## M1.2.3 — Serialized Def-name candidate inventory (initial, in progress)

- Added a complete in-memory index of scalar `def`, `defName`, `recipe` and `*Def` field candidates.
- Each candidate records the exact serialized value, source field, path, nearest Class owner, owner kind/path and owner LoadID when reconstructable.
- Added conservative type hints from field names only (`RecipeDef` for `recipe`, `ThingDef` for `thingDef`, unspecified for `def`/`defName`). These hints are not runtime type validation.
- DefName frequency aggregation now preserves exact case using ordinal comparison; case variants are not silently merged.
- Markdown output includes Def candidate counts, field-name hint counts, frequent values and a small owner-associated sample.
- Synthetic tests cover `def`, `thingDef`, `recipe`, owner LoadID linkage and case-variant preservation.
- No DefDatabase, active assembly or BackCompatibility lookup is performed. These values must not be treated as proof that a Def is loaded or missing.
- Current Def-name indexing code is undergoing CI. Real user saves remain deferred until the parser and synthetic regression suite are complete.

### M1.2.3 follow-up — A/B Def usage comparison

- The A/B report compares exact-case sets of serialized Def-name candidates and exposes A-only, B-only and shared values.
- Complete sorted sets are retained in JSON; Markdown displays counts and a limited sample.
- The report explicitly warns that A-only/B-only serialized values do not prove DefDatabase availability or absence. This requires a runtime probe against the active game and Mod environment.
- Synthetic A/B fixtures verify source-only, target-only and shared Def-name candidates.

### M1.2.3 follow-up — embedded Mod metadata cross-check

- A/B reports now compare embedded `meta/modIds` independently from external A/B ModsConfig activeMods lists.
- The embedded comparison preserves list order and duplicate PackageIds, reports A-only/B-only values and duplicate IDs.
- When ModsConfig files are supplied, each save's embedded Mod list is also compared against its own ModsConfig, reporting load-order mismatch, missing/extra IDs and duplicates.
- Synthetic A/B fixtures include an embedded duplicate and verify that a matching set does not hide a list-order/duplicate mismatch.
- This is still metadata consistency checking; it does not prove that every Mod assembly or Def is actually loaded.
- The latest code commits are undergoing CI; wait for Linux and Windows jobs before marking this increment validated.

### M1.2.3 follow-up — reference-field provenance

- Expanded field-name evidence classification for parent/holder/container, pawn/faction/map, quest/lord/bill/job, caravan/transport, zone/area/storage, ideology and related relationship-shaped fields.
- Expanded high-potential-impact scoring for ownership, parent-holder, container and map/world dependencies.
- Added a synthetic `parentHolder` edge from a building to a ThingOwner-contained Thing; test verifies field provenance, high impact tier and unique target object path.
- This remains a static name-based heuristic, not runtime Scribe_References proof.

### M1.2.3 follow-up — ideology/precept subsystem

- Added `IdeologyAndPrecepts` object subsystem candidate for ideo/ideology manager, precept and ritual-obligation paths/types.
- Dependency edges owned by these objects receive the `Ideology/precept state` group; their migration domain remains a shared-ideology dependency candidate.
- Synthetic fixture verifies a Precept-to-Thing candidate edge and source subsystem/domain attribution.
- This does not authorize importing A's ideology or overriding B's ideology; actual ownership and conflict policy remain future semantic-adapter work.

## M1.2.4 — Map-rooted candidate dependency closure (initial, in progress)

- Added deterministic per-Map closure summaries rooted at each serialized Map Class node.
- Traversal follows structural Class containment and uniquely resolved reference edges only.
- Ambiguous and unresolved edges are counted but never traversed; likely incidental scalar-text edges are excluded and counted.
- Summary reports reachable object nodes, structural edges, unique references, ambiguous references, unresolved references, incidental references excluded and repeated node links.
- Repeated links are not labelled as cycles; they may be cross-links or cycles and require runtime/graph interpretation.
- Synthetic test fixture verifies structural children, a unique revisit, ambiguous faction references, unresolved target and incidental label candidate.
- This graph is a review aid, not a safe migration closure or copy list. Runtime ownership and migration policy remain unverified.

## M1.2.5 — Cross-save LoadID collision preflight (initial, in progress)

- LoadID definitions now retain serialized Class name and DefName in addition to exact LoadID namespace, coarse kind, path and identity basis.
- A/B analysis groups definitions by exact full LoadID, compares shared IDs, and reports A-only/B-only IDs plus duplicates within each save.
- Unique A/B pairs compare Class name, coarse kind and DefName. If either save has duplicate definitions, the cross-save collision remains ambiguous and no object is selected.
- Unique pairs receive a domain-aware Mode B disposition: Source Override is only a candidate when both objects are colony map content; B world authority and destination Map containers are preserved; research requires merging; ideology/WorldPawns/shared dependencies require adapters; unknown domains block output. No overwrite is performed.
- Synthetic A/B fixture verifies a Pawn in A colliding by LoadID with a Building in B and detects Class/kind/DefName mismatch.
- This is static preflight only. Runtime ownership, semantic compatibility, and write-time conflict policy remain unimplemented.

### M1.2.5 follow-up — ambiguous cross-save conflicts

- Added a second synthetic A/B collision: one source definition versus two target definitions sharing the same LoadID.
- The report must classify this as ambiguous, retain the target duplicate ID and refuse to select a target object or present it as a safe overwrite candidate.
- This complements the unique Pawn-vs-Building collision test and covers both unique and ambiguous Mode B preflight cases.

## M1.2.6 — Exact game assembly metadata audit (initial, in progress)

- Added `inspect-assembly --assembly <path>` to the read-only analyzer.
- Uses .NET PE metadata APIs; it does not load or execute the target assembly.
- Reports assembly identity/version/culture, MVID, SHA-256, assembly references, relevant type/base-type/interface/nested-type metadata, generic arity, decoded method signatures with parameter names and implementation attributes, and field signatures/attributes for Scribe, CrossRefHandler, LoadedObjectDirectory, DefDatabase, ThingOwner, Thing/Pawn/Map/World, components, research, ideology and related systems.
- Added a synthetic self-test that inspects the analyzer's own managed assembly and verifies the ScribeInventoryAnalyzer type/method metadata.
- This prepares exact-build verification of LoadID reconstruction and Scribe APIs once the matching Assembly-CSharp.dll is available; it does not certify runtime behavior.

### M1.2.6 CI correction

- The first PE metadata audit build and normal self-tests passed, but single-file Linux publish failed because `Assembly.Location` triggers IL3000 under warnings-as-errors.
- Replaced the location lookup with `AppContext.BaseDirectory` plus the expected DLL path; the PE self-test now runs when the normal assembly file exists and skips cleanly for single-file hosts.
- Re-run the full Linux and Windows portable CI before considering the assembly-audit increment validated.

### M1.2.5 policy correction — enforce M0 data ownership matrix

- LoadID definition records now retain candidate migration domain and subsystem, not only class/kind/DefName.
- Cross-save collision disposition is domain-aware. Source Override is only a candidate when both A and B objects are classified as colony map content.
- B world-authoritative objects and B destination Map containers are explicitly preserved; research collisions require a merge adapter; shared ideology and WorldPawns dependencies require explicit adapters; unclassified domains block output.
- Added synthetic `Faction_99` collision to verify that a world-authoritative faction in B is preserved, alongside the map-local Pawn-vs-Building conflict and ambiguous duplicate target case.
- This corrects the earlier generic overwrite-candidate label to match the frozen M0 ownership matrix and Source Override's future M2 scope. No overwrite is implemented.

### M1.2.6 follow-up — exact method/field signature decoding

- The PE metadata audit now decodes method signatures (return type, parameter types, attributes) and field signatures/attributes for the selected migration-critical types.
- This enables exact overload/signature inspection for Scribe, cross-reference, object-directory and DefDatabase APIs without executing the assembly.
- Analyzer version 0.4.0-alpha passed full Linux and Windows CI in run 48473932276. The API audit remains metadata-only, not runtime proof.

### M1.2.5 follow-up — report the frozen Mode B authority matrix

- A/B reports now include the full M0 Mode B data-domain policy: B Map/world authority, A colony-content candidate, A+B research merge, explicit adapters for ideology/WorldPawns/shared state, and hard blocking for unclassified data.
- This policy table is serialized in JSON and rendered in Markdown; synthetic tests verify key B-authority, research-merge and unknown-domain entries.
- This prevents LoadID collisions from being interpreted as generic A-wins conflicts. Source Override remains a future M2 user-selected operation, not an analyzer action.

### M1.2.5 follow-up — preserve unknown Mod payloads

- Corrected `SharedOrGlobalDependencyCandidate` to match M0's unknown Mod component/reference rule: preserve source raw payload where possible, classify/report it, and block output if loss may corrupt the save.
- Cross-save conflicts in this domain now receive a raw-payload preservation/blocking disposition instead of being treated as B-authoritative or overwriteable.
- Added a synthetic shared GameComponent-like LoadID collision to verify the policy disposition.


### M1.2.6 follow-up — nested type identity and richer member signatures

- Assembly type names are now built through recursive metadata-handle formatting. Nested TypeDefinitions and nested TypeReferences use `Outer+Inner` names rather than losing their declaring type.
- TypeSpecification base types are decoded through the signature provider rather than reported only as a metadata handle kind.
- Assembly audit records implemented interfaces, nested type names, type generic-parameter counts, method generic-parameter counts, method implementation attributes and field signatures.
- Method signatures now include parameter names when the PE metadata contains them; absent parameter names remain omitted rather than guessed.
- Synthetic self-test verifies `ScribeInventoryAnalyzer+NodeFrame`, `Program+MetadataSignatureProvider`, its `ISignatureTypeProvider` interface and named `GetGenericInstantiation` parameters.
- Analyzer version advanced to 0.4.0-alpha; full Linux and Windows CI passed in run 48473932276.


## M1.3 — Static migration preflight risk matrix (initial, in progress)

- Added a structured A/B preflight summary to JSON and Markdown: status, blocker-candidate count, manual-review count, migration-certified flag, output-allowed flag and individual evidence/action findings.
- Static blocker candidates include duplicate LoadIDs within either save, ambiguous cross-save duplicate collisions, unclassified migration-domain objects and missing map/research roots.
- Manual-review findings include missing/mismatched ModsConfig metadata, Mod-set/load-order differences, unresolved/ambiguous reference candidates, map-closure gaps, opaque/ambiguous Mod data, unverified colony-content classification, research/WorldPawns/ideology/shared-global adapters, DefDatabase runtime checks, undecoded payloads, version uncertainty and Source Override preview requirements.
- The analyzer always emits `MigrationCertified=false` and `MigrationOutputAllowed=false`, even when no static findings are present. This matrix prioritizes evidence; it is not a runtime diagnosis or migration authorization.
- Added synthetic coverage for duplicate target LoadIDs, ambiguous cross-save collisions and an unclassified fully-qualified serialized object. CI is running for this increment.
- Real source save remains unprocessed by the C# analyzer until the synthetic parser/preflight suite is complete; no target B save or migration engine is available.


### M1.3 follow-up — Mode B natural-environment protection

- Tightened cross-save map-local collision disposition. A static path under `maps` is no longer described as an immediate Source Override candidate.
- The analyzer now reports a map-local collision candidate and explicitly requires runtime natural-vs-player-created classification before Source Override can even be considered.
- The preflight matrix checks the research merge adapter whenever both saves contain a ResearchManager section, and counts all serialized Def candidates requiring runtime DefDatabase validation (not only A/B differences).
- This preserves M0's rule that B's natural terrain, rock, natural roofs and wild plants remain authoritative. The analyzer still does not write or override save data.


## M1.4 — Memory and large-save safety groundwork (initial, in progress)

- Parent `NodeFrame.DirectValues` now retains only fields needed for identity reconstruction (`id`, `loadID`, `uniqueID`, `thingIDNumber`, `def`, `defName`, `recipe`, `label`) plus `mapInfo/size`, rather than copying every child scalar into every parent dictionary.
- XML text capture is bounded: ordinary scalar nodes to 4 KiB and recognized compressed map payload text to 16 MiB; decoded payload cap is 64 MiB.
- Oversize nodes are not silently parsed as complete. The analyzer records the exact element/path, capture limit and whether the node was a payload; compressed payloads use explicit `skipped-input-limit` status. Preflight reports these as manual-review findings.
- LoadID-shaped regex matching is skipped for text values longer than 256 characters; Def candidate extraction is bounded to scalar-sized values.
- Synthetic tests verify identity fields remain available, unrelated large scalar text is not retained in parent dictionaries, oversized payloads are marked, and exact truncation paths are reported.
- Important remaining limitation: object, LoadID definition, reference, containment and dependency-edge record collections are still materialized in memory. This reduces per-node text retention and prevents unbounded individual scalar strings, but it is not yet a disk-backed full index or a guarantee of bounded total memory. Disk-backed record storage and large-save stress tests remain next.


### M1.4 — Complete index archive and report sample trimming

- Each analysis now writes a ZIP sidecar containing JSONL records for all serialized objects, LoadID definitions, structural containment, Def candidates, LoadID references, dependency edges, unresolved references, duplicate IDs, opaque node metadata, compressed payloads, map-rooted dependency closures and truncation evidence.
- JSON/Markdown reports retain up to 500 records per large record list and carry full record counts plus the index archive filename/count map. No fixed-size sample is presented as a complete index.
- A/B processing archives and trims source A's transient record lists before scanning target B; source LoadID definitions remain available until cross-save collision comparison. Final report trimming occurs only after comparison and preflight construction.
- Synthetic stress test verifies 5,001 objects and 10,002 references/edges are fully present in the JSONL archive while the report keeps 500-record samples and correct total counts.
- Linux build, synthetic tests, portable publish and Linux self-tests passed in run `48477346780`; Windows job remains in progress.
- This reduces retained memory across A/B analysis but does not yet bound peak memory while scanning one save. A streaming/disk-backed index during parsing is still required before large-save acceptance.

## M1.4.1 — Verify completed index archive integrity (complete)

- Index archive creation now closes the ZIP before verification, then reopens it from disk.
- Every manifest-listed JSONL entry is streamed through SHA-256 verification while independently counting LF-delimited records and uncompressed bytes.
- Missing entries, count/size/hash mismatches and a missing or altered embedded manifest fail the analysis instead of producing a report that implies a complete archive.
- The analyzer computes the finished ZIP's SHA-256 and exposes both the hash and `IndexArchiveVerified` in the structured result; Markdown reports display both.
- Synthetic tests require the archive to pass on-disk verification. Linux and Windows CI passed in run `48481444118`; portable artifacts were uploaded.
- This is archive-integrity hardening, not the disk-backed indexing milestone. Per-save peak memory is still unbounded and remains the next M1.4.2 task.

## M1.4.2 — Incremental JSONL spooling and compact LoadID indexes (implemented; CI passed)

- During the XML scan, all serialized object records, structural-containment records, LoadID definitions and Def-reference candidates are written to temporary JSONL spools. The analyzer keeps at most 500 samples of each in the report model.
- LoadID reference candidates are written to a raw spool, then resolved by streaming into a second JSONL spool. Dependency edges are streamed into their own spool; only bounded samples remain in the report model.
- LoadID definitions use a unique-ID dictionary plus a duplicate-only dictionary instead of retaining a full definition list and then building a second full grouping structure. A separate object-path-to-LoadID map supports owner resolution.
- Map dependency closure uses an object-path set and parent-to-child path index. It reads the dependency-edge spool to construct its temporary source-path adjacency; that adjacency is still in memory and remains a major memory-boundary task.
- The index ZIP is built from the spooled files, preserving full records and per-entry hashes. The post-write archive verifier checks the full record count, byte count and SHA-256 for every entry.
- Synthetic stress fixture covers 5,001 objects, 5,001 LoadID definitions, 5,001 Def references and 10,002 reference candidates/dependency edges. Tests verify bounded report samples and temporary spool cleanup.
- Latest code commit `abccd509b0ec7e7efcd1571a08153b170a1d428b`; GitHub Actions run `48484393480` passed Linux and Windows build, synthetic tests, portable executable self-tests and artifact uploads.
- This is partial disk-backed indexing, not a claim of constant or bounded total memory. Remaining in-memory indexes and unresolved/opaque record collections are explicitly tracked under M1.4.3–M1.4.4.

## M1.4.3 — Unresolved-reference and opaque-metadata spooling (implemented; CI passed)

- Unresolved-reference records are now streamed to `unresolved-reference-candidates.jsonl`; the index ZIP uses this full spool instead of the bounded report list.
- Opaque-node metadata is streamed to `opaque-node-metadata.jsonl` while the opaque XML subtree sidecar remains written entry-by-entry. Opaque file numbering uses the full opaque-node counter, not the bounded sample list.
- JSON/Markdown retain at most 500 unresolved-reference and opaque-metadata samples. Full record counts are preserved in the index manifest and structured report.
- Synthetic coverage verifies 5,001 unresolved-reference records and a separate 501-node Mod-class fixture. It checks bounded report samples, all 501 opaque XML sidecar entries, all 501 metadata JSONL records, archive integrity and temporary spool cleanup.
- The first M1.4.3 CI attempt exposed a stale post-trim reference-count assertion and a malformed escaped XML test literal. Both were corrected; the final run passed Linux and Windows builds, self-tests, portable executables and artifact uploads.
- Latest code commit `214a21e83ce8574665384280bc9a48bd656073d3`; GitHub Actions run `48486998098` completed successfully.
- This does not bound total memory: the unresolved-ID aggregation and first-candidate maps remain in memory, as do the other identity/path/closure indexes and several metadata collections. Continue with M1.4.7 and M1.4.8.

## M1.4.4 — Release transient indexes and reduce dependency-edge memory (implemented; CI passed)

- Reference-resolution-only maps (`ReferenceCountsById`, first-path/first-candidate maps and `LoadIdByObjectPath`) are cleared after unresolved-reference output is complete.
- Object-path membership, parent-to-child adjacency and map-root indexes are cleared immediately after map dependency closures are generated. Saves with no map roots skip dependency-edge closure indexing.
- Map closure no longer retains full `DependencyEdgeRecord` objects in a source-path adjacency dictionary. It indexes each source path to compact field/target/byte-offset tuples and reads the full edge JSONL record from disk only when that source node is visited.
- The previous field-name/target-ID ordering is preserved in the offset lists so closure traversal remains deterministic.
- Synthetic tests retain the existing unique/ambiguous/unresolved/incidental/repeated closure checks and assert that transient reference/path indexes are empty after analysis.
- GitHub Actions run `48487674562` passed the transient-index release change; run `48488195808` passed the offset-backed closure change on Linux and Windows, including both portable executable self-tests and all three artifact uploads.
- Latest code commit `72603ba690058bd1723f0f9394544f74e38cfa34`.
- This reduces retained memory and removes full dependency-edge objects from the closure adjacency, but the source-path-to-offset index and scan-time identity/path indexes still scale with save size. No bounded-memory claim is made.

## M1.4.5 — Disk-backed structural containment and removal of object-path set (implemented; CI passed)

- Removed the full in-memory `ObjectPaths` set and `ChildrenByParent` dictionary that previously retained one path string per serialized object/containment edge.
- Map closure now builds a compact parent-path-to-JSONL-byte-offset index from `structural-containment.jsonl`, then reads each full containment record only when traversing that parent node.
- Removed the redundant target-object membership lookup: `TargetObjectPath` is assigned only from a uniquely resolved LoadID definition, so a second all-object path set was unnecessary.
- Dependency-edge traversal continues to use source-path-to-offset records, loading each complete edge from the JSONL spool only when needed.
- Existing map closure regression tests passed, including unique, ambiguous, unresolved, incidental and repeated-link evidence. The transient-index cleanup test was updated to verify remaining owner/reference maps and map roots are released.
- GitHub Actions run `48489015676` passed Linux and Windows builds, synthetic self-tests, portable executable self-tests and all three artifact uploads.
- Latest code commit `bfc21fe7d3cf84219b12ec14dbb0349b615d43fa`.
- Parent/source-path offset indexes and LoadID identity dictionaries still scale with save size. This is a memory reduction, not a bounded-memory claim.

## M1.4.6 — Release LoadID identity indexes after final use (implemented; CI passed)

- Added `ReleaseLoadIdIdentityIndexes()` to explicitly clear the unique-definition and duplicate-definition dictionaries once their final consumer has completed.
- A/B comparison releases both source and target identity dictionaries immediately after the collision diff is computed. Single-save analysis releases its identity dictionaries after the report samples are prepared.
- Added a synthetic assertion that the 5,001-entry unique identity index exists during analysis and is fully cleared when the release method is called.
- Refactored `CompareLoadIds` to use the existing source/target identity dictionaries for membership tests rather than duplicating every LoadID into two additional full-size HashSets.
- GitHub Actions run `48489981691` passed Linux and Windows builds, synthetic self-tests, portable executable self-tests and all three artifact uploads.
- Latest code commit `2266b95f4858436f2797593170297d037216134b`.
- Identity dictionaries are still required during each individual save's reference resolution, but A's full dictionary is released before B is scanned and neither side's dictionary is retained during the A/B merge comparison. Unresolved-reference and owner-path lookup maps remain the next major memory-boundary tasks. No bounded-memory claim is made.

## M1.4.7 — External sorted LoadID index and streaming A/B merge comparison (implemented; CI passed)

- Added a bounded external sort for the complete LoadID definition spool. It sorts chunks of 50,000 records and performs multi-pass merges with a maximum fan-in of 32; the self-test forces small chunk/fan-in values to exercise multiple merge passes.
- The verified index ZIP now contains `loadid-definitions-sorted.jsonl`, ordered by LoadID and then object path. Its record count, byte count and SHA-256 are included in the normal index manifest and post-write verification.
- A/B LoadID comparison now merge-joins the sorted definition streams from the two index ZIPs. It no longer constructs duplicate full-size source/target ID HashSets or requires either full identity dictionary during comparison.
- In A/B mode, source A's identity dictionaries are released immediately after its index archive is created and before target B is scanned. Target B's dictionaries are released after its archive is created and before the streaming comparison begins.
- The existing A/B synthetic acceptance fixture still verifies unique collisions, duplicate target groups, Mode B conflict classification, source-only IDs and target-only IDs. The external sort test verifies multi-pass order; archive tests verify sorted entry count and order.
- GitHub Actions run `48491792290` passed Linux and Windows builds, synthetic self-tests, Linux/Windows portable executable self-tests and all three artifact uploads.
- Latest code commit `929b850d748fa21a3358c794d8108e9d7a93284a`.
- Per-save identity dictionaries remain in memory during parsing/reference resolution. Unresolved-reference aggregation, owner-path lookup, path-offset indexes and A/B report difference lists remain memory-scaled. No bounded-memory claim is made.

## M1.4.8 — External unresolved-reference grouping (implemented; CI passed)

- Removed the per-ID reference-count, first-path and first-candidate dictionaries. Raw LoadID reference candidates are externally sorted by LoadID/path/field using bounded 50,000-record chunks and multi-pass merges with fan-in 32.
- Unresolved-reference output is generated by streaming sorted groups. The group reader retains only the first candidate and occurrence count for the current LoadID, not a list of all repeated candidates. `UnresolvedReferenceCandidateCount` counts occurrences; `UnresolvedReferenceRecordCount` counts unique unresolved LoadIDs.
- Synthetic tests prove that two references to the same missing LoadID produce one unresolved record while preserving an occurrence count of two. A multi-pass reference-sort test verifies deterministic LoadID/path/field order and bounded per-group memory.
- Latest code/test commit `7e23b63add2c5f2e756fa0185ddedba2076189f0`; Linux and Windows CI passed in run `48493886848`.

## M1.4.9 — Resource profiling instrumentation (foundation implemented; real-save acceptance pending)

- Added per-analysis elapsed time and phase samples for initialization, XML scan, reference sort/resolution, dependency closure, LoadID external sort and index archive generation.
- Samples process working set and managed heap during XML traversal and external-sort chunk/merge work; records process-lifetime OS peak working set separately from sampled per-stage working set.
- Tracks temporary spool-directory bytes and file count at phase boundaries and after external-sort run/merge creation.
- JSON reports carry the structured resource profile; Markdown reports include a phase table and measurement caveats.
- Synthetic large-index tests assert nonzero elapsed/resource/temp-disk telemetry and required phase samples. This validates instrumentation only; representative real-save performance acceptance remains outstanding.
- Telemetry implementation commits `0b6a02150ead959e0596ea54837b287fe86e4444` and `7e23b63add2c5f2e756fa0185ddedba2076189f0`; CI run `48493886848` passed Linux and Windows.
- Measurement limits are explicit: process peak working set is process-lifetime, managed heap is sampled rather than a GC event trace, and temporary disk excludes final output ZIP archives. No bounded-memory claim is made.

## M1.4.10 — Compact owner-path lookup with definition-spool offsets (implemented; CI passed)

- Replaced the object-path-to-LoadID-string dictionary with an object-path-to-64-bit-definition-offset dictionary.
- During XML scanning, the analyzer tracks exact UTF-8 JSONL byte offsets for each LoadID definition. During reference/Def-owner resolution it seeks to the definition record and reads the LoadID from disk.
- The owner-path offset dictionary is released immediately after reference and Def-candidate resolution. This reduces per-entry value storage but still retains one object-path key per indexed object.
- Bumped the index archive manifest format to `1.1` to identify the additional sorted LoadID definition entry used by streaming A/B comparison.
- Existing owner LoadID and dependency-edge source identity regression tests passed on Linux and Windows; temporary index cleanup and archive integrity checks also passed.
- Latest code commit `4d42d23dd054d957c0a790690e37b0a73f6adb11`; GitHub Actions run `48495481456` passed both platforms and all three artifact uploads.
- This is a compact in-memory path index, not a disk-backed path lookup and not a bounded-memory claim. Continue with M1.4.11 and M1.4.12.

## M1.5.1 — Full serialized XML coverage (implementation committed; CI pending)

- Added independent `inventory-xml --source A.rws --out new-inventory.zip` command.
- Streams XML node and value events with node IDs, parent IDs, namespace, prefix, attributes, document order and text chunks. No Class/Def allowlist is used. The ZIP also retains the original source bytes, independently verified by SHA-256 after writing. XML parser normalization is not byte-for-byte lexical preservation; source.rws provides that evidence.
- Output is created exclusively; existing files are not overwritten. DTDs are prohibited. Failed inventory output is removed.
- Synthetic tests exercise unknown namespaced classes, attributes, long Unicode text, CDATA, comments, processing instructions, source immutability and existing-output preservation.
- Implementation commits `64156b34a5bd9682e6a61b5bef4ed0597892917d` and `38a0b31b84911bb923ac61cde43b5f3ada6a34b1`.
- This is structural coverage, not runtime semantic coverage. Next: canonical typed object/field mapping, unknown-field evidence, runtime type/Def registry and Scribe validation, then real-save acceptance. Runtime-only state not serialized in the input cannot be recovered from XML alone. No migration writer is authorized in this milestone.

## M1.5.2 — Normalized XML object/field record layer (schema v1 implemented; Linux and Windows CI passed)

- Added `normalized-records.jsonl` to every full XML inventory archive. It emits one normalized `xml-node` record for each parser node and one `xml-value` record for each value chunk.
- Node records carry source node ID, parent ID, XML node type/depth, conservative XML role, field name, qualified-name components, empty-element marker, explicit end-element close-node link and an unverified candidate `Class` attribute. Value records carry source node ID, chunk index and raw decoded character data.
- The manifest now includes normalized-model SHA-256, byte length and record count. Archive verification checks the normalized stream hash/count and requires its record count to equal the XML event count.
- Synthetic tests verify unknown Mod Class retention, exact node/value coverage, parent-before-child provenance, value-to-node provenance, long Unicode chunks, source immutability and archive non-overwrite.
- Markdown reports now expose normalized model counts and hash. Schema contract documented in `CSM/docs/NORMALIZED-SAVE-DATA-MODEL.md`.
- Code commits: `3aa5b93f82f8755e2ce9e5c0f1f7b978657dad8f`, `dd4286d9bcba3adf517ccdaaacb89866f94d06a1`, `a7e474c71593244640ca87fe7573cdc8860d59c5`, `5262ba5125a8c46a4d56391e9a9c2bcadf46da2e`, `949d214900c780590b453ab49c718948e5937cea`, `7457424516ca4d60c7e4abbc30c08ac796fc09c5`, `5c284391277dbd3fa18125f3be28b18e220157c3`. Schema doc commit: `fd89a432d1fac23d43de9d2d511b1533980ed2be` (clarified by `e27bc84c49ed070871fc80a0c063cf59e07c020d`).
- First CI attempt `48686404177` compiled cleanly but exposed a ZIP writer constraint (cannot open another ZIP entry while the previous entry remains open). Corrected by streaming normalized JSONL to a temporary disk spool and adding it after the XML event entry closes. End-element records now reference their enclosing parent and explicitly identify the matching opening node via `closesNodeId`. The disk-spool fix passed Linux and Windows CI in `48686875335`.
- This is a lossless structural record layer, not yet a semantic Pawn/Thing/Map field model. XML class labels remain candidates; Scribe and runtime type/Def validation are not performed. No migration writing is included.


## M1.5.3 — Structural field paths and object-candidate index (implemented; Linux and Windows CI passed)

- Normalized node/value records now carry structural `fieldPath` values. Attributes use `/@name`; text, CDATA, whitespace, comments and processing instructions use explicit node markers.
- Every field/value record records the nearest ancestor-or-self element with a `Class` attribute as `nearestObjectNodeId` and `nearestObjectClassCandidate`. This remains structural ownership evidence, not verified runtime ownership.
- Added `object-candidates.jsonl`, one record for every element with a `Class` attribute, including its source node ID, nearest enclosing candidate object ID, candidate class, field path and namespace URI.
- Manifest format is now 1.2 and authenticates the object index with SHA-256, byte count and record count. The archive verifier checks all three.
- Synthetic tests now include nested unknown Mod classes and validate object parent links, attribute paths, end-element paths, scalar owner propagation, full normalized-record coverage, archive integrity and source immutability.
- Markdown source reports expose normalized model and object-index statistics. Schema and README documentation describe path ambiguity, stable node identity and unverified candidate semantics.
- Code commits: `878841f2ac758b6446bcdee7affc782a074ff924`, `86e4a63055ffddf225b3c6d3b5062bfc5793eadf`, `bdd80d02c263eac8b2fc982a181d6ba9d26c38f8`, `7fac22a72a53d9d56094c876d85a0f9ccb86ed86`, `95a79a2e2ccf4e22fc8b4e7a953686355a2559f4`, `6b819e1ebfdc54ed351f83a62cd2398fe56b814c`, `2992eac692f6c09e011c449b04db3750ddc35732`. Schema/README docs commits: `4c7d1e148768067773dd0ec01e2fc527caefe4a0`, `8ac802b6b23792021641bf31c2aa02137e080b53`, `ed6be0fece489b05aa04abfad0659a17262de097`.
- GitHub Actions run `48689005738` passed Linux build, synthetic tests, Linux self-contained executable tests, Windows self-contained build and Windows executable tests. All three artifacts uploaded successfully.
- The normalized model remains a structural representation. It does not yet resolve RimWorld/Mod CLR types, infer Scribe collection semantics, validate DefDatabase entries or prove runtime ownership.

## Next: M1.5.4 — Streamable field/object query layer

- Add a read-only query command over the full XML inventory archive.
- Support exact candidate Class filtering and structural path filtering without loading the entire archive into memory.
- Return candidate object records and their field/value evidence with source node IDs and integrity provenance.
- Add tests for nested object selection, duplicate sibling paths, empty fields, unknown Mod classes and large archives.
- After query semantics are stable, move to versioned RimWorld assembly metadata and Scribe/type interpretation. Runtime-only state still cannot be recovered from serialized XML.


## M1.5.4 — Streaming query over full XML inventory (implemented; Linux and Windows CI passed)

- Added `query-xml` CLI with exact candidate Class filtering and structural field-path prefix filtering.
- Class queries include the selected candidate object's nested candidate-object subtree. Path-only queries include candidate object headers for candidate ancestors and emit only node/value records under the selected field path.
- Path comparisons respect XML path-segment boundaries; the synthetic suite tests that `/savegame/unknownish` does not match `/savegame/unknown`.
- Query verifies the source byte entry, XML event stream, normalized record stream and object-candidate index against the archive manifest before returning data.
- Query output is JSONL with query header, candidate-object headers, matching normalized node/value records and a summary. Output creation is exclusive; existing files are not overwritten. Input save and inventory archive remain read-only.
- Query uses a set of selected candidate object IDs for class-filtered subtree selection and streams normalized records from the archive. Broad class filters can therefore retain memory proportional to the selected candidate-object count; the full XML record stream is never materialized in memory.
- Synthetic tests cover exact class selection, nested-object inclusion, path-only field extraction and path-boundary isolation.
- Code commits: `2256fb05517ae932b447eab94fe86287aa7fa6c8`, `0880f54aa487644c183e4918762057af13b35e97`, `9748f740d5400e179b6e88a5c0458b99902797df`, `ed16f32be52d9aef19b75b64006faded6c9ce499`, `c64f98ba96dc38d777baa04d054b7a4cab51d806`, `8b6c37a01f99efb47b5c25fc0f6a0cfa6185b088`. Documentation commits: `1eb809c3cda9f5cd688ff391e8e8bf0c6b3c7432`, `6d9cf0c90fe74032e96c522d757b14b1487e9a73`, `57f90d795aed97ee17039934cb3511002724ca88`, `509d00726248358981b7f36c6ec0b8cb3aff6ffd`.
- GitHub Actions run `48690432073` passed .NET build, Linux synthetic tests, Linux self-contained executable tests, Windows self-contained build and Windows executable tests. All three artifacts uploaded successfully.
- The query is structural and candidate-based. It does not resolve CLR runtime types, Scribe collection semantics, DefDatabase availability or runtime object ownership.

## Next: M1.5.5 — Typed value candidates and collection-shape inference

- Preserve raw values and add conservative lexical type candidates only where the complete scalar value can be safely observed.
- Identify common Scribe collection shapes (list, dictionary, array, item/value wrappers) as structural candidates without assuming runtime generic types.
- Keep all inferences explicitly unverified and retain the source node/path/object provenance.
- Add fixtures for empty collections, repeated list items, dictionary key/value pairs, booleans, integer/float values, enums, empty strings and malformed data.
- After this, integrate exact target-version RimWorld assembly metadata and a versioned type/field registry. DefDatabase and Scribe runtime validation remain separate.


## M1.5.5 — Bounded lexical scalar and collection-shape candidates (implementation committed; CI pending)

- Added `scalar-candidates.jsonl` for complete Attribute/Text/CDATA values up to 256 characters. It retains raw value, source node ID, field path, nearest candidate object and conservative lexical labels for empty string, null token, boolean, integer, decimal, floating-point and string.
- Long scalar values are not duplicated into the auxiliary scalar index; their full content remains in the normalized record stream, split into bounded chunks.
- Added `collection-candidates.jsonl` with structural candidates for repeated `li` containers, `li` key/value entries, parallel `keys`/`values` containers, deep object lists and mixed `li` containers.
- Collection inference is based on direct XML child-name structure and is not a claim about runtime generic types. Empty containers remain unclassified.
- Manifest format is now 1.4 and authenticates the scalar and collection indexes. The query command verifies both indexes before returning results.
- Synthetic fixtures exercise boolean/integer lexical candidates, nested object ownership, oversized scalar exclusion from the auxiliary index, and representative list/dictionary-like XML shapes.
- Code commits: `17838bdfb664ae8cf1bc71e39150e7e7a69ee892`, `73f3748a4c60a560e6c6f64b9664200291f0b3f8`, `a68dc51a95e707e924276fb746391751abb0ce9a`, `7261bf6b4b9826b254176777b22c646971bebb0e`, `70079c5888d5f0267dd30f95457ec2bc9c855a7b`, `8d0381685e37181ca9b9791221010096178714a6`, `2e7d9095287353a85ef4cfc92e2ec3c779e1b6cf`, `05a5eb9ac20727b7fce87fe3e5cf276ba13db68b`.
- CI run `48691345743` passed the scalar-index implementation on Linux and Windows. Collection-shape implementation is awaiting CI run `48692339772`.
- The scalar type labels and collection patterns are only structural hints. No actual Scribe generic type, enum type, CLR field type or DefDatabase binding is established.


## M1.5.6 — Field-path aggregate statistics index (implemented; Linux and Windows CI passed)

- Added manifest format 1.5 and `field-path-statistics.jsonl`, grouped by structural field path and nearest candidate object Class.
- Each aggregate record tracks XML node-kind counts, normalized value-chunk counts, bounded lexical scalar candidate counts/types, and collection-shape candidate counts/types.
- The index is authenticated by SHA-256, byte length and record count, and is verified after archive creation.
- Added `field-stats-xml` CLI with exact candidate-Class and segment-aware structural path filters. It verifies the index before export and creates output exclusively.
- Updated `query-xml` to accept inventory formats 1.4 and 1.5 and verify the new index for 1.5 archives.
- Synthetic tests verify the field index manifest, a known list-container aggregate, candidate Class/path filtering and collection-shape counts.
- This remains aggregate XML evidence. Candidate Class names are not CLR type verification, and field paths are not asserted to be actual C# field names or Scribe semantic paths.
- Implementation commits: `f6525782eecd4ef99ebab95120e628ec8ef5dddf`, `847d43704bf1468286c6d5b542a4e22eb5fe19d1`, `804fc16ff476013ab39a6afb660b559fdcb22649`, `6fd3dc1fb661e23cef2e8f59a1cf5e01c2d985e7`, `a61d306e0f46607184bb7e9763a340358b3b1e0c`.


## M1.5.7 — Complete assembly type/field/property catalog mode (implemented; Linux and Windows CI passed)

- Extended `inspect-assembly` with `--all-types`, which includes all managed type definitions instead of the default token-filtered audit.
- Catalog mode exports base types, interfaces, nested types, field names/signatures and property names/types/accessors; method bodies and method lists are omitted to keep the catalog focused.
- Uses PE metadata only. The inspected assembly is not loaded or executed.
- Added synthetic self-test against the analyzer's own managed assembly to require type, field and property records and ensure methods are omitted in catalog mode. The sidecar test is skipped only in single-file bundles, where the managed assembly is embedded and has no standalone DLL path; the regular managed build executes the test.
- The resulting catalog is intended to be generated from the exact target-version `Assembly-CSharp.dll` and relevant Mod assemblies. It is evidence for later XML-to-CLR correlation, not proof of Scribe semantics or runtime object validity.

- Final validation for M1.5.6 + M1.5.7: GitHub Actions run `48696176981` passed .NET build, full synthetic tests, Linux self-contained executable tests, Windows self-contained build and Windows executable tests. Artifacts: `CSM-SaveAnalyzer-net10` (222,450 bytes), `CSM-SaveAnalyzer-linux-x64-portable` (33,021,614 bytes), `CSM-SaveAnalyzer-win-x64-portable` (33,072,351 bytes).
- An earlier single-file publish attempt caught an IL3000 analyzer warning from `Assembly.Location` in the self-test. The test now resolves the sidecar DLL via `AppContext.BaseDirectory` and skips only when running from a single-file bundle without a sidecar; normal managed and Windows/Linux builds validate the catalog test.


## M1.5.8 — XML field to CLR metadata correlation candidates (implemented; Linux and Windows CI passed)

- Added `correlate-xml`, joining normalized XML Element/Attribute records to the nearest candidate object Class and a supplied `inspect-assembly --all-types` JSON catalog.
- Uses exact full type-name matching first; a unique simple type-name match is emitted as a weaker candidate, and ambiguous/unresolved classes are kept explicit.
- Compares exact case-sensitive XML field names against catalog field and property names; emits declared member types, attributes, source node IDs, field paths and namespace URI.
- Verifies normalized-model SHA-256, byte length and record count before correlation. Output is JSONL and is created exclusively.
- Synthetic fixture tests verify two field matches, one property match, exact class resolution and unmatched structural wrapper names.
- This is not Scribe binding proof. It cannot yet resolve inheritance, custom Scribe callbacks, generic collection types, DefDatabase bindings or runtime object initialization.

- M1.5.8 validation: GitHub Actions run `48697266439` passed .NET build, synthetic self-tests including exact field/property correlation, Linux self-contained executable tests, Windows self-contained build and Windows executable tests. Artifacts uploaded: `CSM-SaveAnalyzer-net10`, `CSM-SaveAnalyzer-linux-x64-portable`, `CSM-SaveAnalyzer-win-x64-portable`.


## M1.5.9 — Inherited CLR member correlation (implemented; Linux and Windows CI passed)

- XML-to-CLR correlation now walks the supplied catalog's base-type chain up to 64 levels, with cycle protection.
- Field/property matches retain the declaring type and inheritance depth, rather than incorrectly treating inherited members as members declared on the candidate class.
- Synthetic fixture verifies an XML field on `Example.Mod` correlates to `Base.Mod.inheritedField` at inheritance depth 1.
- Inheritance resolution only follows base types present in the supplied catalog. External base assemblies must also be catalogued; generic/base-type signature normalization is not yet complete.

- M1.5.9 validation: GitHub Actions run `48698064420` passed .NET build, full synthetic tests (including inherited member declaring type/depth), Linux self-contained executable tests, Windows self-contained build and Windows executable tests. Artifacts uploaded: `CSM-SaveAnalyzer-net10`, `CSM-SaveAnalyzer-linux-x64-portable`, `CSM-SaveAnalyzer-win-x64-portable`.
- The first M1.5.9 test run found a JSON casing mismatch in the synthetic assertion (nested record properties serialized in PascalCase). The correlation output was normalized to explicit camelCase member objects; the rerun passed on Linux and Windows.

## Direction correction — M1.6

The unapproved M1.5.10 CLR display-signature experiment was reverted. It is not an accepted milestone and must not be used to redirect the project. Continue from the M1.5.9 baseline into the M1.6 work defined in `CSM/DEVELOPMENT-ROADMAP.md`.

The existing bounded-memory limitation recorded in the current checkpoint remains open. Do not describe M1.4 as fully accepted until representative large-save profiling and real-save acceptance are complete.

## M1.6-A.1 — Multi-assembly metadata catalog (implemented; Linux and Windows CI passed)

- Added `inspect-assembly-set`, scanning a supplied directory of managed DLLs recursively by default; `--top-level-only` limits scanning.
- Reuses the existing PEReader metadata-only inspection path; no assembly is loaded or executed.
- Emits per-assembly and per-type JSONL records, retaining file SHA-256, MVID, assembly identity/version and relative source path for provenance.
- Reports duplicate full type names without choosing a winner, duplicate name/version/culture tuples, exact references absent from the supplied set, and rejected/unreadable DLL files.
- The manifest records JSONL byte lengths, record counts and SHA-256 values. Synthetic self-test copies the analyzer assembly into two nested paths and includes a deliberately invalid DLL.
- This is M1.6-A.1 inventory groundwork; it does not yet correlate XML Class candidates across the assembly set, prove Scribe semantics or resolve DefDatabase entries.
- GitHub Actions run `48706758881` passed .NET build, synthetic self-tests, Linux portable publish/self-test, Windows portable publish/self-test, and all three artifact uploads. Artifacts: `CSM-SaveAnalyzer-net10` (244,824 bytes), `CSM-SaveAnalyzer-linux-x64-portable` (33,037,247 bytes), `CSM-SaveAnalyzer-win-x64-portable` (33,101,260 bytes).
- No game/Mod assembly DLL is present in the currently accessible project files; validation against the user's current RimWorld build and relevant Mod assemblies remains pending those inputs.


## M1.6-A.2 — XML-to-multi-assembly correlation (implementation committed; CI pending)

- Extended `correlate-xml` to accept both the legacy single-assembly JSON catalog and the new assembly-set `*.types.jsonl` output.
- Type candidates and matched members retain source assembly path, name/version, SHA-256 and MVID provenance.
- Duplicate exact full type names are now explicitly ambiguous; unique simple-name matches remain weaker candidates. No arbitrary duplicate definition is selected.
- Base-type traversal follows only unique definitions in the supplied assembly set and reports missing, ambiguous, cyclic or depth-limited chains.
- Added a synthetic multi-assembly fixture covering exact matches, inherited members across catalogued types, duplicate full-name ambiguity and source-assembly provenance.
- The synthetic fixture is deterministic. Exact RimWorld/Mod assembly validation remains pending the current game-build DLL inputs.

## M1.6-B.1 — Metadata-only Scribe/DefDatabase IL inspection (implemented; Linux and Windows CI passed)

- Added `inspect-scribe` to decode managed method-body IL from a supplied PE without loading or executing the assembly.
- Default scan targets lifecycle method names: `ExposeData`, `ResolveReferences`, `PostLoadInit`, `PostLoad`, `PostExposeData` and `FinalizeInit`; `--all-methods` enables a complete method-body scan.
- Emits source assembly SHA-256/MVID, method tokens/RVAs, decoded IL instruction counts, `ldstr` literal candidates, Scribe/DefDatabase call-site candidates and relevant Scribe/LookMode/LoadSaveMode field accesses.
- Nearby string literals and integer constants are explicitly marked as candidates, not proven Scribe argument or enum bindings.
- Added synthetic IL decoding and Scribe callsite/label-candidate tests using an internal fixture. GitHub Actions run `48708845157` passed .NET build, synthetic self-tests, Linux portable publish/self-test, Windows portable publish/self-test and all three artifact uploads. Artifacts: `CSM-SaveAnalyzer-net10` (267,624 bytes), `CSM-SaveAnalyzer-linux-x64-portable` (33,062,103 bytes), `CSM-SaveAnalyzer-win-x64-portable` (33,123,729 bytes). Exact game/Mod assembly inspection remains pending current-build DLL inputs.
- This is static IL evidence only. It does not yet prove Scribe stack argument mapping, indirect calls, Harmony-patched behavior, runtime serialization success or custom post-load reconstruction.

## M1.6-B.2 — Call-target signatures and parameter metadata (implemented; Linux and Windows CI passed)

- Extended IL call-site resolution to decode method signatures from MethodDefinition and MemberReference metadata.
- When a call resolves to a MethodDefinition in the inspected assembly, parameter names are read from the Param metadata table and included in the call-site record.
- External MemberReference records retain their signature but do not invent parameter names absent from reference metadata.
- Synthetic Scribe fixture verifies that the scanner identifies the `Look` method signature, the `label` parameter name and the nearby synthetic label literal. GitHub Actions run `48709351659` passed .NET build, synthetic self-tests, Linux portable publish/self-test, Windows portable publish/self-test and all three artifact uploads.
- Parameter metadata identifies the API shape; stack argument-to-parameter mapping remains a separate, unimplemented analysis step.


## Current M1.6 validation input gap

- The current known game-build baseline is 1.7.4985, but the analyzer remains patch-version agnostic and must not hard-code it.
- No current-build 1.7.4985 `Assembly-CSharp.dll` or relevant Mod DLLs were found in the files accessible in this work session.
- Historical context records an older `Managed.zip` for RimWorld 1.5.4063. That older assembly set must not be used as evidence for 1.7.4985 Scribe/DefDatabase semantics.


## M1.6-B.3 — Conservative IL stack argument candidates (implemented; Linux and Windows CI passed)

- Added a basic-block-local evaluation-stack approximation for direct `call`, `callvirt` and `newobj` instructions.
- Uses decoded target parameter count, parameter types, in-assembly parameter names and opcode stack behavior to associate candidate stack values with call parameters.
- Preserves string literals, integer constants and unknown stack values with their source IL offsets.
- Resets stack state at branch targets and after control-flow transfers; marks insufficient context rather than inventing argument values.
- Synthetic Scribe fixture asserts that `"synthetic-scribe-label"` is mapped to the `label` parameter candidate. GitHub Actions run `48710344379` passed .NET build, synthetic self-tests, Linux portable publish/self-test, Windows portable publish/self-test and all three artifact uploads.
- This is not full CLR data-flow analysis: branch merges, exception paths, indirect calls, reflection, and unknown variable stack effects can make mappings unavailable. Do not treat candidates as runtime proof.


## M1.6-B.4 — LookMode/LoadSaveMode enum and Scribe state evidence (implemented; Linux and Windows CI passed)

- Added metadata extraction of enum literal constants from the inspected assembly.
- Maps integer stack candidates to enum member names only when the parameter's exact enum type is defined in the inspected assembly; preserves aliases rather than choosing one.
- Adds per-method integer-constant enum candidates for types whose names identify `LookMode` or `LoadSaveMode`, including load-state comparisons outside direct Scribe calls.
- Added same-assembly field-owner resolution so Scribe state field references can be attributed to their declaring type rather than an unknown placeholder.
- Synthetic fixture covers `LookMode.Deep`, `LoadSaveMode.PostLoadInit` and a Scribe-state field access. GitHub Actions run `48711097320` passed .NET build, synthetic self-tests, Linux portable publish/self-test, Windows portable publish/self-test and all three artifact uploads. Artifacts: `CSM-SaveAnalyzer-net10` (280,334 bytes), `CSM-SaveAnalyzer-linux-x64-portable` (33,081,661 bytes), `CSM-SaveAnalyzer-win-x64-portable` (33,125,988 bytes).
- External enum references remain unresolved unless the enum-defining assembly is also inspected. This is static metadata/IL evidence, not runtime proof.

## M1.6-A.3 — Semantic metadata in the multi-assembly catalog (implemented; Linux and Windows CI passed)

- Added optional `--include-semantic-members` to `inspect-assembly-set`.
- The catalog can now retain lifecycle method definitions across types, plus methods declared by Scribe/DefDatabase/LookMode/LoadSaveMode types.
- Method records include signature, return type, parameter types, parameter names, generic parameter count and instance/static calling shape.
- Every type record now includes enum literal names, numeric values and constant types when the type is an enum.
- Expanded default selected assembly audit tokens to include `LookMode` and `LoadSaveMode`.
- Synthetic assembly-set test verifies that a nested enum's `Deep = 2` constant and a Scribe `Look` method's `label` parameter survive the JSONL catalog. GitHub Actions run `48712042136` passed .NET build, synthetic self-tests, Linux portable publish/self-test, Windows portable publish/self-test and all three artifact uploads. Artifacts: `CSM-SaveAnalyzer-net10` (283,083 bytes), `CSM-SaveAnalyzer-linux-x64-portable` (33,083,444 bytes), `CSM-SaveAnalyzer-win-x64-portable` (33,127,272 bytes).
- This catalog is groundwork for cross-assembly API/enum resolution; it does not establish runtime patch behavior or loaded DefDatabase state.

## M1.6-B.5 — Cross-assembly Scribe/DefDatabase API catalog resolution (implemented; Linux and Windows CI passed)

- Added optional `--api-catalog assembly-set.types.jsonl` to `inspect-scribe`.
- Loads semantic method metadata and enum constants from the multi-assembly catalog, retaining source assembly name/version, SHA-256, MVID and relative path.
- Resolves external MemberReference calls by declaring type, method name, generic arity, instance/static shape, return type and parameter signature.
- Unique method matches enrich call-site records with external parameter names and source provenance.
- Multiple distinct assembly definitions remain ambiguous; identical copies of the same assembly identity are deduplicated rather than creating false ambiguity.
- External LookMode/LoadSaveMode enum candidates are merged with local definitions, retaining source provenance.
- Synthetic self-test feeds the assembly-set catalog back into Scribe inspection and verifies unique method resolution, parameter names, enum constants, provenance and deliberate ambiguity. GitHub Actions run `48713953318` passed .NET build, synthetic tests, Linux portable publish/self-test, Windows portable publish/self-test and all three artifact uploads. Artifacts: `CSM-SaveAnalyzer-net10` (292,974 bytes), `CSM-SaveAnalyzer-linux-x64-portable` (33,089,078 bytes), `CSM-SaveAnalyzer-win-x64-portable` (33,143,252 bytes).
- The catalog must match the exact game/Mod build set. Historical assemblies from other RimWorld versions must not be substituted.

## M1.6-B.6 — Lifecycle call graph and custom callback candidates (implemented; Linux and Windows CI passed)

- Added `LifecycleCallGraph.cs` as a metadata-only partial analyzer extension; no inspected game or Mod assembly is loaded or executed.
- Lifecycle roots are methods named `ExposeData`, `ResolveReferences`, `PostLoadInit`, `PostLoad`, `PostExposeData` and `FinalizeInit`.
- Builds a same-assembly method-definition index and resolves local MemberReference calls only on a unique full-signature match.
- Traverses same-assembly targets of `call`, `callvirt`, `newobj` and `jmp`; records `ldftn`/`ldvirtftn` as delegate callback candidates, not runtime-confirmed invocations.
- Emits `*.callgraph.jsonl` node/edge records and `*.callgraph-issues.jsonl` for unreadable methods or explicit safety-limit conditions. The main manifest includes record counts, SHA-256, truncation status and reason.
- Edge records include method token, IL offset, opcode, target signature, parameter types/names, resolution state and external assembly provenance.
- External API catalog definitions supply signatures only; external method bodies are not traversed. Reflection, Harmony patches, dynamic virtual dispatch, `calli` and runtime callback registration remain unresolved.
- Explicit limits: 100,000 reachable methods, 1,000,000 edges and depth 96; reaching a limit marks the graph truncated.
- Synthetic fixture now includes a direct helper call and a delegate callback; tests assert both the direct-reachable helper node and delegate-target-candidate node, plus their originating IL edges.
- GitHub Actions run `48914629532` passed .NET build, synthetic tests (including direct helper and delegate callback graph assertions), Linux portable publish/self-test, Windows portable publish/self-test and all three artifact uploads. Artifacts: `CSM-SaveAnalyzer-net10` (311,041 bytes), `CSM-SaveAnalyzer-linux-x64-portable` (33,108,656 bytes), `CSM-SaveAnalyzer-win-x64-portable` (33,155,510 bytes).

## M1.6-C.1 — Active Mod Def source catalog and save candidate correlation (implemented; Linux and Windows CI passed)

- Added read-only `inspect-defs` command, accepting a save, ModsConfig, one or more Mod roots and an optional game version.
- Maps activeMods entries in exact load order to unique `packageId` values in each `About/About.xml`; missing and ambiguous package roots fail the source-catalog completeness gate.
- Selects version-specific content through the matching `vMajor.Minor` group in `loadFolders.xml`; it requires an explicit game version and does not guess when the group is absent.
- Inventories direct XML Def declarations with Def type, DefName, package order, source file SHA-256, load-folder, abstract and ParentName metadata.
- Inventories PatchOperation type/XPath/condition candidates with source provenance, explicitly marked `catalogued-not-applied`. Retains both About display name and packageId; PatchOperationFindMod `<mods>` values are recorded as display-name conditions, not package IDs.
- Reads the complete `def-reference-candidates.jsonl` stream from the verified Scribe index ZIP, not the bounded 500-record report sample, and correlates every candidate with the pre-patch Def catalog.
- Compares save-embedded meta/modIds against the supplied ModsConfig load order; reports missing/extra/duplicate PackageIds.
- Emits definitions, patch-operation, Def-reference correlation and issue JSONL files plus a SHA-256/count manifest and Markdown summary.
- No PatchOperations are applied in C.1. A unique DefName match remains a candidate; runtime Scribe, BackCompatibility and DefDatabase behavior are not executed.
- Synthetic fixture covers unique candidate, duplicate DefName ambiguity, missing DefName, package/load-order mapping, v1.7 vs v1.6 loadFolders selection, fail-closed missing version group, and PatchOperationFindMod display-name inventory. GitHub Actions run `48917435685` passed .NET build, synthetic tests, Linux portable publish/self-test, Windows portable publish/self-test and all three artifact uploads. Artifacts: `CSM-SaveAnalyzer-net10` (346,814 bytes), `CSM-SaveAnalyzer-linux-x64-portable` (33,140,678 bytes), `CSM-SaveAnalyzer-win-x64-portable` (33,204,544 bytes).

## M1.6-C.2.2 — PatchOperation control-flow and Mod identity semantics (implemented; Linux and Windows CI passed)

- Added recursive static handling for `PatchOperationSequence`: executes child operations in order and stops at the first failed or unsupported child.
- Added `PatchOperationConditional`: evaluates its XPath against the current aggregate Def XML and executes only the selected `match` or `nomatch` branch.
- Added `PatchOperationTest`: records a known pass when XPath matches; a miss is a known failed/no-op result.
- Added `PatchOperationFindMod`: matches the `<mods><li>` values against active Mod display names from supplied roots, not PackageIds. Known installed but inactive Mod names select `nomatch`.
- Unknown/unmapped FindMod names remain unsupported because they may be DLC expansion labels or other identities not represented by supplied Mod roots. DLC labels are deliberately not inferred.
- Nested operation effects are retained under the parent patch-effect record. MayRequire/MayRequireAnyOf and custom/unimplemented operations remain unresolved and block later aggregate simulation operations.
- Added a fail-closed gate for incomplete Def source catalogs: if an active Def XML source is unreadable or the source catalog is incomplete, no PatchOperations are simulated and every later operation is recorded as skipped. A synthetic malformed-Def-source fixture verifies this behavior.
- Sequence failures after earlier child mutations are now distinguished from known no-op failures; the output preserves partial before/after hashes and child effects, and emits `patch-operation-failed-after-partial-effects`. A fixture verifies short-circuiting before the next child.
- Extended the synthetic fixture to cover Sequence order and child traces, Conditional match/nomatch, Test, active/inactive FindMod and unknown expansion-name fail-closed behavior.
- GitHub Actions run `48939682310` passed .NET build, synthetic self-tests, Linux portable publish/self-tests and Windows portable publish/self-tests.

## M1.6-C.3 — Post-patch Def candidate resolution (implemented; Linux/Windows CI passed)

- Added `*.postpatch-def-references.jsonl` while preserving the original pre-patch `*.def-references.jsonl`.
- Correlates the complete archived Scribe Def-reference candidate stream against the effective aggregate Def XML from static patch simulation.
- Scans discovered inactive Mod roots for only the DefNames present in the save candidate stream; excludes abstract Def declarations from candidate resolution.
- Adds post-patch classifications for unique, duplicate/ambiguous, missing, inactive-source-only, removed/replaced-by-patch and field-type-hint mismatch candidates.
- Records pre-patch status, post-patch match/type-hint counts, source provenance, patch history, inactive-source candidates, catalog-completeness flags and `patchAffected`.
- Does not promote a single match to unique when the active source catalog or patch simulation is incomplete. Unknown patch effects remain unresolved.
- Inactive-source scope is explicitly `supplied-mod-roots-only`; no match cannot prove absence from an unsupplied Mod root.

- Extended the MayRequire safety guard to scan the entire nested PatchOperation subtree, including XML nodes inside `<value>`; a synthetic direct self-test verifies such a value is left unapplied and marked unsupported.
- Manifest and Markdown summary now include post-patch output hash/count and candidate classifications. Console output lists the additional report path and counts.
- Synthetic tests cover a patch-modified unique candidate, duplicate active Defs, missing Def, inactive-only Def, and incomplete post-patch catalog behavior. GitHub Actions run `48941273524` passed .NET build, synthetic self-tests, Linux portable publish/self-tests and Windows portable publish/self-tests.

## M2 — Mod configuration and definition-set coverage (implementation committed; CI pending)

- Added `*.mod-coverage.jsonl`, one record per package ID across the save's embedded Mod list, ModsConfig active list and discovered supplied Mod roots.
- Each package record preserves embedded/config order, presence flags, duplicate-in-save/config flags, duplicate discovered PackageId status, and active/inactive/missing/ambiguous root status.
- Per-root coverage includes selected content folders, Def XML and Patch XML counts, `Assemblies/**/*.dll` counts, DLL SHA-256 values and assembly-catalog match evidence.
- Added repeatable `--assembly-catalog` to `inspect-defs`. Each supplied `*.assemblies.jsonl` must have its sibling manifest; the analyzer verifies bytes, SHA-256 and record count before using its assembly hashes.
- Active Mod assembly DLLs are hash-matched against one or more supplied assembly-set catalogs. Unmatched files are reported as coverage gaps; no DLL is loaded or executed.
- The report distinguishes "no Def source files observed" and "no assembly files observed" from missing package roots. A code-only or XML-only Mod is not automatically treated as broken.
- Added synthetic coverage for a matched DLL, an unmatched DLL, inactive root reporting, duplicate PackageIds and missing active roots.
- Linux synthetic self-tests passed in the current run; Windows validation is pending.
- Scope limitation: assembly catalogs and inactive roots are only as complete as the directories supplied by the user. The audit cannot infer an expected DLL that is absent from all supplied catalogs, or prove runtime assembly load success.
