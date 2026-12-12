# CSM Save Analyzer

Read-only first-stage analyzer for RimWorld Colony Save Migration.

## Build

Requires the .NET 10 SDK. This project intentionally has no RimWorld assembly reference and does not import the repository's RimWorld reference props. It is not pinned to a specific RimWorld patch version.

    dotnet build CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release
    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- --self-test

## Prebuilt Windows tool

The CI workflow publishes a self-contained Windows x64 artifact named CSM-SaveAnalyzer-win-x64-portable. Download it from a successful GitHub Actions run, extract it, and run the executable from PowerShell. No separate .NET installation is required.

    .\CSM.SaveAnalyzer.exe analyze-source --source "A.rws" --source-mods-config "ModsConfig.xml" --out "CSM-Source-Report"

The analyzer is read-only. Reports and the compressed opaque-XML archive are written beside the chosen output prefix.

## Analyze one source save

Useful when A is available but the destination save B has not yet been created or supplied:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- analyze-source --source A.rws --source-mods-config A-ModsConfig.xml --out CSM-Source-Report

The single-source report compares the save's embedded meta/modIds list with the supplied ModsConfig activeMods list, including load order. It does not claim A/B compatibility.

## Analyze two saves

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- analyze --source A.rws --target B.rws --source-mods-config A-ModsConfig.xml --target-mods-config B-ModsConfig.xml --out CSM-Report

Both ModsConfig arguments are optional. If either is missing, the report marks Mod/Def compatibility as incomplete.

The command writes:
- CSM-Report.json
- CSM-Report.md
- CSM-Report.opaque/ when non-core Class-typed XML subtrees are found

## Alpha scope

- Opens two .rws files read-only.
- Computes SHA-256 fingerprints.
- Inventories XML element names, structural section paths, Class attributes, candidate version tokens, ID-like fields, reference-shaped tokens and large/compressed-looking text nodes.
- Compares embedded save `meta/modIds` with `ModsConfig.xml` active PackageIds, preserving list order and duplicate entries; reports missing/extra IDs, load-order mismatch and duplicate PackageIds. Compares known expansions when available.
- Builds a Scribe Class-node index and coarse Pawn/Thing/Map/WorldObject/Faction/Zone/Area/ResearchManager categories.
- Reconstructs candidate LoadIDs for selected core types, indexes LoadID-shaped reference values and reports duplicate/unresolved candidates.
- Associates each stored reference candidate with its nearest serialized Class owner and emits a static dependency-edge inventory with target-index status, dependency group, potential impact and migration scope. Direct identity fields are excluded from outgoing edges to prevent false self-dependencies.
- Streams full object, structural-containment, LoadID-definition, Def-reference, resolved LoadID-reference and dependency-edge records to temporary JSONL spools during parsing/resolution. The report model retains at most 500 samples per large collection; compact lookup/path indexes remain in memory, so this is not yet a bounded-memory store.
- Adds path-based migration-domain candidates to objects and dependency edges so later migration adapters can distinguish map-local colony content, world-authoritative data, research merge candidates, world pawns and shared/global dependencies. These are heuristics, not final migration authority.
- Retains LoadID namespaces independently from object kinds and links a dependency edge to a target object path only when exactly one exact-LoadID definition exists. Duplicate targets remain explicitly ambiguous and are never resolved by choosing the first match.
- Sorts dependency edges deterministically and reports unique, ambiguous and unresolved candidate counts separately.
- Builds map-rooted candidate dependency-closure summaries by traversing serialized Class containment and unique reference edges, while reporting ambiguous, unresolved, incidental and repeated-link evidence. This is not a migration copy list.
- Adds subsystem candidates for Pawn trackers/state, ThingOwner containers, BillStack, zones/areas, storage groups, ideology/precepts, map/world/game components and world/faction registries. These are routing hints for later semantic adapters, not copy-authority decisions.
- Indexes serialized `def`, `defName`, `recipe` and `*Def` scalar candidates with owner paths and field-name type hints. These values are not checked against the active runtime DefDatabase.
- Compares the exact-case serialized Def-name candidate sets found in A and B, labelling A-only/B-only/shared usage. These differences are not evidence of runtime Def availability or absence.
- Compares A/B LoadID definitions, detects shared identity collisions and within-save duplicates, and reports Class/kind/DefName/migration-domain differences. Mode B Source Override is only a candidate when both objects are colony map content; B world authority and destination Map containers are preserved, research requires merging, and unknown domains block output. No save data is changed.
- Includes the frozen M0 Mode B authority matrix in A/B reports so every conflict candidate is interpreted against B-world authority, A-colony transfer, A+B research merge and unknown-domain blocking rules.
- Compares embedded `meta/modIds` in A and B separately from their external ModsConfig files, and cross-checks each save's embedded list against its own config, including order and duplicate IDs.
- Treats unqualified Class names as ambiguous instead of assuming they are Mod classes; only fully qualified non-core Class nodes are written to opaque sidecars.
- Probes Base64/Deflate fields. For compressedThingMap payloads, it checks the native little-endian ushort-per-cell grid shape and map-size consistency. Other nested map payloads receive conservative byte-width or packed-bit size candidates when their decoded lengths match the map dimensions.
- Writes fully qualified non-core Class-typed XML subtrees as entries in one compressed ZIP archive under the .opaque directory, with path, size and SHA-256.
- Writes JSON and Markdown reports. After closing the index ZIP, reopens it from disk and verifies every JSONL entry's record count, uncompressed byte count and SHA-256, plus the embedded manifest content; the report records the whole ZIP SHA-256 and verification status.
- Includes synthetic self-tests for XML inventory, Mod comparison, reference indexing, map payload decoding, opaque sidecars and input immutability.

## Limitations

This is the read-only analysis foundation for the future migration engine, not a standalone end product or a migration engine.

## Migration preflight risk matrix

A/B reports include an evidence-linked risk matrix with blocker candidates and manual-review findings. It highlights duplicate/ambiguous LoadIDs, unclassified objects, missing map/research roots, Mod metadata differences, unresolved references, incomplete map dependency closure, opaque Mod payloads, unverified colony classification, research/WorldPawns/ideology adapters, DefDatabase checks, undecoded payloads, version uncertainty and Source Override preview requirements.

This is a static triage aid only. The report always keeps `MigrationCertified=false` and `MigrationOutputAllowed=false`; it never authorizes save writing or migration.

## Exact game assembly metadata audit

The `inspect-assembly --assembly Assembly-CSharp.dll` command reads managed PE metadata without loading or executing the target assembly. It records assembly identity, MVID, SHA-256, referenced assemblies, and types/methods/fields relevant to Scribe, cross-reference resolution, object directories, DefDatabase, maps, pawns, world objects, components, research, ideology and other migration-critical systems. Use the exact `Assembly-CSharp.dll` from the target RimWorld build; metadata names are evidence, not runtime behavior proof. It does not execute RimWorld Scribe, resolve cross-references through the game runtime, map ThingDef short hashes through DefDatabase, validate Def availability, instantiate Mod components, merge research, validate Mode B placement or write saves. Unknown Mod fields embedded inside core Class nodes may not be captured by the sidecar heuristic. It must not be used to infer that a save is safe to migrate.

The analyzer records version tokens found in the save; it does not hard-code the current game patch. The future in-game Runtime Bridge will inspect the running game's version and assembly identity, then probe required types and members by capability. Unknown capability profiles remain read-only and cannot perform migration.

See ../docs/PROGRESS.md for the current project checkpoint and next development steps.

See ../docs/M1.1-SCRIBE-AND-MAP-PAYLOADS.md for the evidence-based Scribe and map payload notes.


Mode B safety note: a map-local A/B collision is not an automatic Source Override candidate. The static analyzer cannot reliably distinguish natural terrain, rocks, wild plants and natural roofs from player-created content. Runtime classification must happen before any future Source Override preview.


## Large-save capture limits

The analyzer retains only identity/Def scalar fields needed for LoadID reconstruction in parent frames. Ordinary text fields are capped at 4 KiB; recognized compressed map payload text is capped at 16 MiB and decoded payloads at 64 MiB. Oversize fields are listed by exact XML path and are flagged in the preflight report rather than silently treated as complete.

Unresolved-reference candidates and opaque-node metadata are streamed to temporary JSONL files and copied into the verified index ZIP; the report retains at most 500 samples of each. Raw LoadID reference candidates are externally sorted in bounded chunks, then unresolved records are produced by streaming one LoadID group at a time while retaining only its first candidate and occurrence count. Map dependency closure reads structural-containment and dependency-edge records from disk through compact parent/source-path-to-byte-offset indexes. The analyzer no longer keeps a full object-path set or parent-to-child path lists, and releases temporary closure indexes after use. Each save writes a bounded externally sorted `loadid-definitions-sorted.jsonl` entry into its verified index ZIP. The index manifest is now format 1.1. A/B comparison merge-joins the sorted archive streams; A's identity dictionaries are released before B is scanned, and B's dictionaries are released before comparison. Per-analysis telemetry records elapsed time, sampled working set/managed heap, process-lifetime peak working set, temporary spool bytes/file count and phase samples; JSON and Markdown reports expose the measurements and caveats. Owner resolution now stores object-path keys with 64-bit offsets into the LoadID definition spool rather than retaining duplicate LoadID strings; the path-key dictionary still scales with object count and is released after resolution. Compact path-to-offset indexes, identity dictionaries during each save's reference resolution, A/B diff output lists, and compressed-payload/dependency-closure/truncated-text metadata still scale with save size. Real-save profiling and memory acceptance remain outstanding.


## Complete index sidecars

Each save analysis writes a ZIP sidecar into the output `.opaque` directory. It contains JSONL entries for all indexed objects, LoadID definitions/references, dependency edges, structural containment, Def candidates, unresolved/duplicate IDs, opaque metadata, compressed payloads, dependency closures and text-truncation evidence. The main JSON/Markdown report keeps up to 500 sample records per large collection and records the full counts and archive name.

In A/B mode, the full high-cardinality record spools are archived before target B is scanned; compact LoadID identity indexes remain until cross-save collision comparison finishes. This reduces duplicate record retention, but the remaining lookup maps and closure adjacency still prevent a bounded peak-memory claim.

## Full serialized XML inventory (M1.5.1)

`analyze-source` now also writes `A-full-xml.zip` in the report's .opaque directory. The independent command is:

```
CSM.SaveAnalyzer inventory-xml --source A.rws --out new-inventory.zip
```

The archive contains exact input bytes (`source.rws`), a streaming node/value event inventory (`xml-events.jsonl`), and a manifest with SHA-256, byte counts, event counts and node-type statistics. Node IDs and parent IDs preserve hierarchy and record order; large text is split into value chunks. No Class allowlist is required. The archive is reopened and its raw/event entries checked against their hashes and counts. Existing full-XML archives are not overwritten; choose a fresh output prefix. The raw input is private: keep the generated archive local; never publish it to the repository. Extra disk space and processing time are required.

XML events reflect XML parser normalization, not lexical bytes; the raw input preserves lexical data. This does not resolve runtime types, DefDatabase, custom Scribe semantics, or information never serialized in the save. Real-save semantic acceptance remains pending.


## Normalized object/field records (M1.5.2 schema v1)

Every full XML inventory now includes `normalized-records.jsonl`. It is a streaming-friendly normalized representation with one `xml-node` record per XML parser node and one `xml-value` record per decoded value chunk. Records retain stable source node IDs, parent IDs, node kind, depth, qualified-name components, candidate unqualified `Class` attribute and raw values. The manifest authenticates the stream with SHA-256, byte length and record count. The record count must equal the event count; the verifier checks parent-before-child, explicit end-element-to-opening-node links and value-to-node provenance in the synthetic test suite. The normalized stream is first written to a temporary disk spool because ZIP archives cannot create a second entry while the first entry stream is still open; the spool is removed after being copied into the archive.

This schema intentionally does not claim semantic field typing: a `Class` attribute is an unverified candidate, and all values remain raw character data. The schema and invariants are documented in [NORMALIZED-SAVE-DATA-MODEL.md](../docs/NORMALIZED-SAVE-DATA-MODEL.md). The next increment will add semantic field paths and efficient query indexes; versioned RimWorld runtime type metadata and Scribe/Def resolution remain separate milestones.


### Structural object and field index

Full XML inventory archives now include:
- `normalized-records.jsonl`: complete node/value records with structural `fieldPath`, nearest `Class`-candidate owner ID and candidate class string.
- `object-candidates.jsonl`: one compact record per XML element with a `Class` attribute, including its parent candidate object ID, field path and namespace URI.
- Manifest hashes and record/byte counts for both streams.

Repeated sibling elements can share a structural field path; source node IDs are the unique identity. Candidate class labels are not runtime type validation. See [NORMALIZED-SAVE-DATA-MODEL.md](../docs/NORMALIZED-SAVE-DATA-MODEL.md).


## Query a full XML inventory

The full XML inventory is queryable without extracting or loading the complete archive into memory:

```
CSM.SaveAnalyzer query-xml --inventory A-full-xml.zip --class Verse.Pawn --out pawn-query.jsonl
CSM.SaveAnalyzer query-xml --inventory A-full-xml.zip --path /savegame/maps --out map-fields.jsonl
```

- `--class` is an exact, case-sensitive candidate `Class` filter. The selected object subtree includes nested candidate objects.
- `--path` is a structural field-path prefix filter. A path-only query includes candidate object headers for candidate ancestors of the selected path and returns node/value records under that field path. Path boundaries are respected.
- At least one of `--class` or `--path` is required.
- Output is JSONL with query header, candidate-object records, matching normalized XML node/value records and a summary.
- Before querying, the command verifies the raw source, XML event stream, normalized records and object-candidate index against the archive manifest SHA-256 hashes and counts.
- Existing output files are never overwritten. The input save and inventory archive are read-only.
- The query retains selected object node IDs in memory; very broad class filters can therefore use memory proportional to the number of selected candidate objects. It does not load the entire normalized record stream into memory.

All class names and object ownership in this structural query remain unverified XML candidates, not runtime CLR type or Scribe validation.


### Scalar lexical candidate index

The full XML inventory also includes `scalar-candidates.jsonl`. It stores complete short Attribute/Text/CDATA values up to 256 characters, their field path and nearest candidate object, and a lexical type candidate (boolean, integer, decimal, floating-point, null-token, empty-string or string). These are not verified Scribe field types. Long values remain intact in `normalized-records.jsonl` but are excluded from this small-value helper index. The manifest authenticates both scalar and collection-shape indexes, and `query-xml` verifies them before returning results.


### Collection-shape candidate index

The archive includes `collection-candidates.jsonl`, which records repeated `li` containers, `li` entries with `key` and `value`, parallel `keys`/`values` containers, and `li` entries containing Class-typed child objects. These are unverified XML shape candidates, not assertions about runtime List/Dictionary/array types. Empty containers remain unclassified.


### Field-path aggregate statistics (inventory format 1.5)

Every new full XML inventory includes `field-path-statistics.jsonl`, authenticated by the manifest. It aggregates records by structural field path and nearest candidate object Class, with node-kind counts, value-chunk counts, lexical scalar candidate counts, and collection-shape candidate counts. It is an aggregate index: it does not claim that a path is a CLR field or that a candidate Class is runtime-verified.

Export/filter the statistics with:

```
CSM.SaveAnalyzer field-stats-xml --inventory A-full-xml.zip --out all-field-stats.jsonl
CSM.SaveAnalyzer field-stats-xml --inventory A-full-xml.zip --class Verse.Pawn --out pawn-field-stats.jsonl
CSM.SaveAnalyzer field-stats-xml --inventory A-full-xml.zip --path /savegame/maps --out map-field-stats.jsonl
CSM.SaveAnalyzer field-stats-xml --inventory A-full-xml.zip --class Verse.Pawn --path /savegame/maps --out pawn-map-field-stats.jsonl
```

The class filter is exact and case-sensitive; the path filter is a segment-aware prefix. The command verifies the field-path index hash, byte length and record count before exporting. It creates a new output file and never modifies the save or inventory.


### Complete assembly type/field/property catalog

Use `inspect-assembly --all-types` to export every managed type definition, base type, interfaces, nested types, fields and properties from the exact target-version assembly. In this mode, methods are omitted to keep the catalog focused and bounded:

```
CSM.SaveAnalyzer inspect-assembly --assembly "RimWorldWin64_Data/Managed/Assembly-CSharp.dll" --all-types --out RimWorld-1.7.4985-TypeCatalog
```

The output is PE metadata only: the assembly is not loaded or executed. It provides exact field/property names and declared signatures for later correlation with serialized XML field paths. It does not itself prove that a serialized XML element maps to a particular CLR member or that Scribe restores it with the declared type.


### Correlate XML field names with CLR metadata candidates

After generating an all-types catalog from the exact game build (and, separately, the relevant Mod assemblies), correlate serialized XML field names against declared CLR fields/properties:

```
CSM.SaveAnalyzer correlate-xml --inventory A-full-xml.zip --catalog RimWorld-TypeCatalog.json --out xml-clr-correlations.jsonl
```

The command verifies the normalized XML model hash/count, then compares each serialized Element/Attribute name with the owning candidate Class and catalog type/member names. It reports exact type-name matches, unique simple-name-only candidates, unresolved classes, field-name matches, property-name matches and unmatched names. It walks catalogued base types (up to 64 levels, with cycle protection) and records each matched member's declaring type and inheritance depth. The output retains source node IDs and paths.

This is deliberately a metadata correlation layer. A name match does not prove that Scribe binds the XML node to that member, that the field is active in this save, or that runtime initialization succeeds. Unmatched names may be Scribe wrappers, collection entries, custom serializers, inherited members not represented in the catalog or Mod-specific serialization conventions.


## M1.6-A.1 — Inspect a supplied assembly set

The multi-assembly catalog scans a supplied directory of game/Mod managed DLLs without loading or executing them:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- inspect-assembly-set --directory "RimWorldWin64_Data/Managed" --out "CSM-Assembly-Set"

Subdirectories are scanned recursively by default. Add `--top-level-only` to limit the scan to the selected directory.

Outputs:
- `*.manifest.json`: record counts and SHA-256/byte-length integrity metadata for each JSONL output.
- `*.assemblies.jsonl`: assembly identity, file hash, MVID and referenced assemblies.
- `*.types.jsonl`: all type definitions with source assembly provenance, fields and properties.
- `*.duplicate-types.jsonl`: duplicate full type names and every source path; no arbitrary winner is selected.
- `*.unresolved-references.jsonl`: exact name/version/culture references absent from the supplied set. Framework/external references may be expected.
- `*.issues.jsonl`: DLL files that could not be inspected as managed assemblies.

This is assembly-set inventory groundwork only. It does not prove Scribe binding, DefDatabase registration or runtime load success. The exact game build is determined from the supplied files; no RimWorld patch version is hard-coded.


### Correlate serialized XML against the complete assembly set

Pass the generated `*.types.jsonl` file to the existing correlation command:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- correlate-xml --inventory "A-full-xml.zip" --catalog "CSM-Assembly-Set.types.jsonl" --out "field-correlations.jsonl"

The command also continues to accept the original single-assembly `inspect-assembly --all-types` JSON catalog.

For an assembly-set catalog, each candidate type/member match retains the source assembly path, identity/version, SHA-256 and MVID. Duplicate exact full type names are reported as ambiguous; unique simple-name candidates remain weaker candidates. Base-type traversal continues only when the base type has one unique definition in the supplied set. No arbitrary duplicate definition is selected.

This remains XML-to-CLR metadata correlation, not proof of Scribe binding or runtime behavior.


## M1.6-B.1 — Static IL inspection of serialization/lifecycle methods

Inspect a supplied managed assembly without loading or executing it:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- inspect-scribe --assembly "Assembly-CSharp.dll" --out "CSM-Scribe-IL"

By default the command inspects method bodies named `ExposeData`, `ResolveReferences`, `PostLoadInit`, `PostLoad`, `PostExposeData` and `FinalizeInit`. Add `--all-methods` to inspect every method body in the assembly.

It emits method-level JSONL records, a manifest with source assembly SHA-256/MVID and output integrity hashes, an issues JSONL for unreadable method bodies, and a Markdown summary. Candidate call sites include `Scribe_Values`, `Scribe_References`, `Scribe_Defs`, `Scribe_Deep`, `Scribe_Collections`, `DefDatabase` and lifecycle callbacks. It also retains relevant Scribe/LookMode/LoadSaveMode field accesses.

Nearby `ldstr` values and integer constants are only candidate labels/enum arguments. They are not proven parameter bindings. The IL report is static evidence, not a runtime serialization trace; indirect calls, reflection, Harmony patches and custom load-time behavior still require additional analysis.


### M1.6-B.2 — Call-target signatures and parameter names

Scribe/DefDatabase call-site records now include the statically decoded target signature. When the call resolves to a MethodDefinition in the inspected assembly, the report also includes parameter names from its metadata. For MemberReference calls, parameter types/signature are available but parameter names are not present in the reference metadata and are left empty.

This identifies the declared API shape (for example, a string label parameter or a LookMode parameter) but still does not prove which stack value was passed to which parameter. Exact argument mapping is a separate analysis step.


### M1.6-B.3 — Conservative call-argument candidates

For direct `call`, `callvirt` and `newobj` instructions, the IL report includes a basic-block-local evaluation-stack approximation. Where enough stack context is available, candidate values are associated with the target method's parameter index, type and metadata name, including the source IL instruction offset.

The analysis retains string literals, integer constants, null and unknown values. It resets stack state at branch targets/control-flow transfers and reports insufficient context rather than guessing. This is not a complete CLR control-flow/data-flow analysis: exception handlers, branch merges, indirect calls, delegates, reflection, Harmony patches and unknown variable stack effects remain unresolved. Argument candidates are static evidence, not runtime proof.


### M1.6-B.4 — Enum and Scribe-state candidates

The IL report reads enum literal constants from the inspected assembly. Integer arguments are associated with enum member names only when the call parameter's exact enum type is defined in that same assembly; aliases are preserved. Integer constants elsewhere in lifecycle methods also receive candidate names for enum types containing `LookMode` or `LoadSaveMode`, which helps identify collection modes and load-state comparisons such as `PostLoadInit`.

Same-assembly field tokens are resolved to their declaring type, allowing Scribe state fields to be identified. Enum references defined only in another assembly remain unresolved; inspect the defining game assembly or provide a matching multi-assembly metadata source before claiming a resolution.


### M1.6-A.3 — Semantic metadata in multi-assembly catalogs

For cross-assembly Scribe/DefDatabase analysis, generate the assembly-set catalog with semantic metadata enabled:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- inspect-assembly-set --directory "RimWorldWin64_Data/Managed" --include-semantic-members --out "CSM-Assembly-Set-Semantic"

The `*.types.jsonl` records then include:
- Enum literal names and numeric values for enum definitions in each inspected assembly.
- Method signatures, return types, parameter types, parameter names and instance/static calling shape for lifecycle methods across types.
- Method metadata for types whose names identify Scribe, DefDatabase, LookMode or LoadSaveMode APIs.

Without `--include-semantic-members`, the assembly-set catalog remains a smaller type/field/property/enum inventory and omits method definitions. Duplicate type/method definitions are retained with source assembly provenance; no arbitrary winner is selected.


### M1.6-B.5 — Cross-assembly Scribe/DefDatabase API resolution

First build a semantic catalog from the exact game/Mod assembly set:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- inspect-assembly-set --directory "RimWorldWin64_Data/Managed" --include-semantic-members --out "CSM-Game-API"

Then inspect a Mod assembly while supplying that catalog:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- inspect-scribe --assembly "SomeMod.dll" --api-catalog "CSM-Game-API.types.jsonl" --out "CSM-Mod-Scribe-IL"

The analyzer matches external MemberReference calls by declaring type, method name, generic arity, instance/static shape, return type and parameter signature. A unique catalog match supplies parameter names and source assembly SHA-256/MVID provenance. Multiple distinct definitions remain explicitly ambiguous; identical copies of the same assembly identity are deduplicated. The same catalog supplies external LookMode/LoadSaveMode enum values with provenance.

The catalog must be generated from the same game/Mod build set being inspected. A catalog from a different RimWorld or Mod version is not valid semantic evidence. No build number is hard-coded.

## Project direction

Before changing CSM, read [`CSM/DEVELOPMENT-ROADMAP.md`](../DEVELOPMENT-ROADMAP.md). It is authoritative for the frozen objective, phase sequence, non-goals, validation requirements and Agent operating rules. Do not revive the unapproved M1.5.10 CLR-shape detour or infer a new direction from historical progress fragments.

### M1.6-B.6 — Lifecycle call graph and custom callback candidates

Every `inspect-scribe` run now also emits two additional files alongside the method and issue reports:

- `<prefix>.callgraph.jsonl` — lifecycle root nodes, reachable same-assembly methods and IL call edges.
- `<prefix>.callgraph-issues.jsonl` — unreadable method bodies and explicit traversal-limit diagnostics.

The call graph starts from methods named `ExposeData`, `ResolveReferences`, `PostLoadInit`, `PostLoad`, `PostExposeData` and `FinalizeInit`. It follows exact same-assembly method definitions reached by `call`, `callvirt`, `newobj` and `jmp`. MemberReference calls are matched to local method definitions only when the full signature key has one unique match.

Delegate function pointers from `ldftn` and `ldvirtftn` are retained as callback-target candidates and their same-assembly method bodies may be traversed with the lower-confidence `delegate-target-candidate` reachability status. The graph does not claim that a function pointer is registered or invoked at runtime.

Each JSONL record has `recordType` equal to `node` or `edge`. Node records retain the lifecycle-root/direct/delegate reachability class, depth, method token, signature, RVA and source assembly SHA-256/MVID. Edge records retain the source token and IL offset, opcode, edge kind, target signature, parameter types/names, resolution status, external assembly provenance, and whether the IL opcode represents an invocation or an unresolved virtual dispatch.

External API catalog entries provide signatures and parameter names but not method bodies, so a single-assembly graph does not traverse external assembly methods. `calli`, reflection, Harmony patches, dynamic dispatch targets and runtime callback registration remain unresolved unless separately established. A `callvirt` edge traverses only its statically referenced target; it does not resolve the runtime override.

Traversal safety limits are explicit: 100,000 reachable methods, 1,000,000 edges and depth 96. If any limit is reached, the manifest sets `callGraphTruncated=true` and records the reason; the graph must then be treated as incomplete. The graph is static evidence, not proof that any method ran or that Scribe completed successfully.

### M1.6-C.1 — Active Mod Def source catalog and save candidate correlation

Use the new read-only command:

    CSM.SaveAnalyzer.exe inspect-defs --save "Colony.rws" --mods-config "Config/ModsConfig.xml" --mods-root "RimWorld/Data/Core" --mods-root "RimWorld/Mods" --mods-root "Workshop/content/294100" --game-version 1.7.4985 --out "CSM-Def-Catalog"

Repeat `--mods-root` for each directory that contains active Mod roots. A supplied root is treated as a single Mod when it directly contains `About/About.xml`; otherwise its immediate child directories are checked for that file. Each root is mapped by the `packageId` in `About/About.xml`, then selected in the exact `ModsConfig.xml` activeMods order. Missing and duplicate package roots are reported, not guessed.

If a Mod has `loadFolders.xml`, `--game-version` is required. The analyzer selects the matching `vMajor.Minor` group and scans the listed content folders. It does not guess a version folder when the required group is missing.

Outputs:
- `.defs.jsonl` — direct XML Def declarations, Def type, DefName, package order, source file SHA-256, load folder, abstract/ParentName metadata.
- `.patches.jsonl` — PatchOperation type, XPath/condition candidates, source packageId and About display name, source provenance and explicit `catalogued-not-applied` status.
- `.def-references.jsonl` — the complete Def-reference candidate stream from the verified Scribe index archive, correlated with pre-patch Def declarations.
- `.issues.jsonl`, `.manifest.json` and `.md` — package-root/load-folder/XML issues, input fingerprints, record hashes/counts and completeness flags.
- `.inventory/SAVE-index.zip` — the complete verified Scribe index archive used as the candidate source.

A unique name match is not a verified DefDatabase lookup. The save values are still scalar/field-name candidates; the analyzer does not execute Scribe, apply PatchOperations, run BackCompatibility or validate runtime DefDatabase registration. Patch effects are deliberately left unknown until M1.6-C.2.

For `PatchOperationFindMod`, the `<mods>` values are Mod display names rather than PackageIds. C.1 therefore records both the `packageId` and the About `<name>`, and stores FindMod conditions as `ConditionModNames`; it does not mislabel them as PackageIds or apply the condition. DLC expansion labels and custom patch classes remain for C.2/C.3 review. The operation semantics reference used for the next increment is the [RimWorld 1.7 XML patching guide](https://github.com/Kon-on/rimworld-modding-skill/blob/master/references/04-xml-patching.md), tested by that guide against 1.7.4981; exact 1.7.4985 assemblies are still required for final target-build verification.

### M1.6-C.2 — Static PatchOperation simulation

`inspect-defs` now emits an in-memory effective Def XML candidate set and `*.patch-effects.jsonl`. It never writes to source Mod files and never executes game code.

The safe static subset currently includes:

- Node operations: `PatchOperationAdd`, `Replace`, `Remove`, `Insert`, `SetName`.
- Attribute operations: `AttributeAdd`, `AttributeSet`, `AttributeRemove`.
- Control operations: `Sequence` (ordered, stops at first failed/unsupported child), `Conditional` (XPath `match`/`nomatch`), and `Test`.
- `FindMod` compares values in `<mods><li>…</li></mods>` against Mod **display names** from supplied Mod roots, not PackageIds. A known installed but inactive Mod selects `nomatch`. If a name is not mapped to a supplied Mod root, the result remains unsupported/unresolved because it may be a DLC expansion label or otherwise unavailable identity. DLC labels are not guessed.

Each top-level patch effect records package/load order, source file hash, operation class, XPath, status, affected DefNames, before/after hashes and nested child effects. An incomplete active Def source catalog (including unreadable Def XML) also blocks the entire patch simulation; no partial source set is presented as complete. An unsupported or unreadable patch effect blocks later operations in the aggregate simulation; later operations are recorded as skipped rather than applied against potentially incorrect state. `MayRequire`/`MayRequireAnyOf`, `AddModExtension`, custom operation classes and other unimplemented semantics remain unresolved. The output is a static candidate, not proof of runtime PatchOperation or DefDatabase behavior.

A sequence that fails after one or more earlier children have already changed the aggregate XML is reported as `failed-sequence-after-partial-effects`, with the partial before/after hashes and child trace preserved; it is not mislabeled as a no-op.

The synthetic Def catalog fixture covers sequence order and child tracing, Conditional match and nomatch branches, Test, FindMod active and known-inactive Mod branches, and fail-closed handling of an unmapped expansion label. Linux build, synthetic tests, portable publish/executable self-tests and Windows portable publish/executable self-tests passed in GitHub Actions run `48939682310`.

### M1.6-C.3 — Post-patch candidate resolution

The analyzer retains the original pre-patch correlation file and additionally writes `*.postpatch-def-references.jsonl`. It correlates every record from the complete Scribe Def-reference candidate archive against:

1. The effective aggregate Def XML produced by the static C.2.1–C.2.2 simulator.
2. Candidate-matching Def declarations found in discovered inactive Mod roots.

Post-patch records include the pre-patch status, post-patch match count and type-hint count, effective Def source provenance, patch history, inactive-source candidates, catalog completeness flags and a `patchAffected` indicator. Classifications distinguish unique candidates, duplicate/ambiguous matches, missing candidates, inactive-source-only candidates, candidates removed/replaced by a patch, and field-type-hint mismatches.

A single effective match is not promoted to a unique result when the active source catalog or PatchOperation simulation is incomplete. Abstract Def declarations are excluded from candidate resolution, consistent with the direct source catalog. Inactive-source scanning is limited to the Mod roots supplied to `inspect-defs`; an absent match does not prove that an unsupplied Mod root lacks that Def. The output remains static evidence and does not verify runtime Scribe resolution, BackCompatibility, Harmony effects or final `DefDatabase` contents.

The synthetic fixture covers a patch-modified unique candidate, duplicate active definitions, a missing candidate, an inactive-only candidate, a Def removed by patch, and incomplete post-patch catalog behavior when a DLC/Mod identity remains unresolved. GitHub Actions run `48941273524` passed Linux and Windows builds, synthetic tests and portable executable self-tests.

### M2 — Per-package Mod, Def and assembly coverage

Build assembly-set catalogs from the Mod root and the game's Managed/Core assembly directory. Each catalog is a matched pair of `*.assemblies.jsonl` and `*.manifest.json`:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- inspect-assembly-set --directory "D:/RimWorld/Mods" --out "CSM-ModAssemblies"
    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- inspect-assembly-set --directory "D:/RimWorld/RimWorldWin64_Data/Managed" --out "CSM-GameAssemblies"

Then pass the catalog JSONL files to `inspect-defs`:

    dotnet run --project CSM/SaveAnalyzer/CSM.SaveAnalyzer.csproj -c Release -- inspect-defs --save "Colony.rws" --mods-config "ModsConfig.xml" --mods-root "D:/RimWorld/Data/Core" --mods-root "D:/RimWorld/Mods" --game-version "1.7.4985" --assembly-catalog "CSM-ModAssemblies.assemblies.jsonl" --assembly-catalog "CSM-GameAssemblies.assemblies.jsonl" --out "CSM-Def-Audit"

The additional `*.mod-coverage.jsonl` reports each package's save-embedded and ModsConfig order/presence, duplicate IDs, active/inactive/missing/ambiguous root status, selected Def/Patch source counts, and assembly DLL counts. DLLs are SHA-256 matched to the supplied assembly catalogs. The analyzer verifies each catalog's sibling manifest (byte count, SHA-256 and record count) before using it.

Interpretation limits:
- `assemblyCatalogComplete` means the supplied catalog files passed their manifest integrity checks; it does not prove that every installed Mod/Managed directory was supplied.
- An unmatched DLL means that file was not found in the supplied catalogs. It does not prove the game requires it or that it is missing from the installation.
- No observed `Assemblies` or `Defs` directory is reported as an absence of source files, not automatically as a broken Mod; many Mods are code-only or XML-only.
- Duplicate PackageIds and missing/ambiguous active roots are reported explicitly. Save/config order is retained per package.
- Assemblies are never loaded or executed. This is file/metadata coverage, not runtime load validation.
