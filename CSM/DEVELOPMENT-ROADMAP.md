# CSM Development Roadmap and Agent Instructions

**Status:** Authoritative project direction  
**Project:** Colony Save Migration (CSM) for RimWorld  
**Current known game-build baseline:** RimWorld 1.7.4985 (the user's build can change; the analyzer must not hard-code this version)  
**Current development branch:** `feature/csm-m1-save-analyzer`  
**Analyzer:** Read-only, patch-version-independent structural analyzer; exact game/Mod metadata evidence must be version-pinned.

> All agents and contributors must read this file before changing CSM code or documentation. This document defines the project goal, phase order, frozen decisions, and evidence rules. Do not create a competing roadmap or silently change milestone scope.

## 1. Project objective

CSM is first a **complete RimWorld save parser and semantic analyzer**. Its purpose is to understand and preserve serialized save data deeply enough to support a later high-fidelity colony migration tool.

The current project is **not** the migration-writing Mod. Do not implement save mutation, transplant execution, or migration output until the parser/analyzer has reached the agreed completion and has passed acceptance against the user's real saves.

The immediate engineering objective is not to accumulate XML statistics. CSM must progressively explain what serialized nodes represent in RimWorld: their actual CLR types, Scribe serialization behavior, Def references, object identity, ownership, and dependency semantics. Keep observed serialized facts separate from metadata-derived candidates and runtime-confirmed behavior.

## 2. Authoritative phase plan

### M1.1 — XML/Scribe structural inventory
**Status: implemented.**

XML/Scribe structural parsing, save inventory, map payload handling and the foundational serialized-object inventory are implemented. See `CSM/docs/M1.1-SCRIBE-AND-MAP-PAYLOADS.md`.

### M1.2 — Static identity, reference and dependency analysis
**Status: implemented through M1.2.6.**

Includes LoadID candidates and namespaces, reference/dependency candidates, object relationships/subsystems, Def-name inventory, ModsConfig/save metadata comparisons, dependency closure and PE metadata audit foundations. These remain static candidates unless explicitly verified against runtime semantics. See `CSM/docs/M1.2-DEPENDENCY-GRAPH.md`.

### M1.3 — A/B migration-risk preflight
**Status: initial read-only preflight implemented; deliberately fails closed.**

It must not certify migration or emit migration output. Exact Mode B conflict classification still requires runtime-level natural-versus-player-created object evidence and explicit semantic adapters. Do not mistake a preflight report for migration approval.

### M1.4 — Large-save memory, complete indexes and JSONL persistence
**Status: substantial implementation exists; acceptance remains OPEN.**

Already implemented: temporary JSONL spooling for high-cardinality records, complete index ZIP archives, external sorting for LoadID definition streams, A/B identity-index release before collision merge, on-demand reads for selected graph queries, bounded report samples, archive/hash/count verification, and resource telemetry.

Still open: the analyzer is **not yet proven bounded-memory**. Per-save unique/duplicate LoadID dictionaries, object-path-to-definition-offset maps, compact path indexes, A/B collision/source-only/target-only lists and other metadata still scale with save size. Complete real-save memory profiling and acceptance are outstanding. Never claim M1.4 fully complete or bounded-memory without measured evidence on representative large saves. Never silently truncate complete indexes; bounded report samples must remain clearly distinguished from complete archived records.

### M1.5 — Deep object recognition and field/assembly correlation
**Status: M1.5.9 implemented; prior Linux and Windows CI validation recorded.**

Implemented increments include:
- Pawn, Thing, Map, World and other serialized-object candidate recognition and subsystem/relationship candidates.
- Full XML normalized model, object/field-path queries, scalar and collection-shape structural candidates, field-path statistics.
- PE metadata inspection and all-type field/property catalogs.
- XML Class/field/property correlation to supplied assembly catalogs.
- Inherited field/property correlation through catalogued base types, with cycle protection and declaring-type/inheritance-depth evidence.

The last accepted M1.5 increment in the project record is **M1.5.9**. Do not treat the unapproved M1.5.10 display-signature experiment as an accepted milestone; its code and documentation additions were reverted.

### M1.6 — Real assembly mapping, Scribe semantics and DefDatabase correlation
**Status: NEXT ACTIVE DEVELOPMENT PHASE.**

This is the next direction. Build on the existing `inspect-assembly` and `correlate-xml` foundations; do not restart the analyzer or replace its architecture.

#### M1.6-A: Exact assembly evidence and catalog mapping

The multi-assembly catalog now has an optional semantic metadata mode that retains enum literal values, lifecycle method signatures/parameter names, and Scribe/DefDatabase API method metadata across the supplied assembly set. This is intended to feed later cross-assembly call/enum resolution; it is not itself runtime semantic proof.
- Inspect the exact `Assembly-CSharp.dll` for the game build currently supplied by the user, plus relevant original and Mod assemblies. The currently known baseline is 1.7.4985, but future game updates must be supported without source-code version hard-coding.
- Preserve each assembly's file name, SHA-256, assembly identity/version, module MVID, assembly references, and the catalog provenance.
- Map serialized Class candidates to actual types across the supplied assembly set; represent exact, ambiguous, unresolved and external-reference cases explicitly.
- Resolve base types and member declarations only when the required assembly evidence is present.
- Do not load or execute inspected assemblies merely to inspect metadata. The existing PE metadata-only safety model remains in force.

#### M1.6-B: Scribe serialization semantics

Cross-assembly API/enum resolution is now supported through the semantic assembly-set `*.types.jsonl` catalog. The Scribe inspector can resolve external MemberReference signatures to unique Scribe/DefDatabase method definitions and parameter names, preserve ambiguous definitions, and import LookMode/LoadSaveMode enum constants with source provenance. The catalog must match the exact inspected game/Mod build set.

First implementation increment: metadata-only IL inspection of lifecycle methods and direct Scribe/DefDatabase call sites. The `inspect-scribe` command records method-body evidence, source assembly SHA-256/MVID, nearby string/integer candidates and relevant state-field accesses. It must not treat nearby literals as proven argument bindings. Call-target method signatures, in-assembly parameter names and conservative basic-block-local stack argument candidates are now part of the IL evidence. Enum literal metadata and same-assembly Scribe state field attribution are now included; integer candidates can be labelled for locally defined LookMode/LoadSaveMode enums. Next work is stronger control-flow/data-flow handling, external enum resolution from the multi-assembly catalog, and custom callback/call-graph tracing against the current supplied game/Mod assemblies.
- Trace actual RimWorld Scribe APIs and call patterns: `Scribe_Values`, `Scribe_References`, `Scribe_Defs`, `Scribe_Deep`, `Scribe_Collections`, `Look`, `LookMode`, and custom `ExposeData`/loading callbacks.
- Determine how fields and properties are actually serialized, including labels, value kinds, deep/reference semantics, collection modes, dictionary key/value behavior and custom load-time reconstruction.
- Use metadata/IL or source evidence matching the currently analyzed game build where available; do not hard-code a single RimWorld patch version. Distinguish exact target-build evidence, public decompiled reference evidence, static inference and pending runtime verification.
- Do not infer Scribe semantics from a field name, CLR type name, XML shape or a generic collection signature alone.

#### M1.6-C: DefDatabase and Def resolution

C.1 is implemented. For C.2, use the RimWorld 1.7 XML patching reference as an implementation guide, not as exact-build proof: https://github.com/Kon-on/rimworld-modding-skill/blob/master/references/04-xml-patching.md (that guide reports testing against 1.7.4981; the target project baseline is 1.7.4985 and its exact assemblies have not yet been supplied). In particular, `PatchOperationFindMod` matches Mod display names, not PackageIds; DLC expansion labels require separate handling.

Incremental implementation sequence:
- **C.1 — Direct Def source catalog:** read active PackageIds in ModsConfig order; map them to unambiguous local Mod roots; select versioned content from `loadFolders.xml` using an explicit game version; inventory direct XML Def declarations with source hashes and package provenance; correlate the complete archived save Def-reference candidate stream. Inventory PatchOperation records but do not claim they have been applied.
- **C.2.1 — Safe node/attribute operations:** implemented Add, Replace, Remove, Insert, AttributeAdd, AttributeSet, AttributeRemove and SetName in ModsConfig package order. Each top-level operation emits before/after hashes, affected DefNames and nested child-effect evidence. Unsupported effects block later operations rather than allowing a possibly incorrect aggregate Def set.
- **C.2.2 — Control/condition operations:** implemented Sequence short-circuiting, Conditional XPath match/nomatch branches, Test assertions and FindMod display-name matching. FindMod compares Mod display names from active Mod roots; a known installed but inactive Mod selects nomatch. Unmapped names (including possible DLC expansion labels) remain unsupported/unresolved; DLC labels are not guessed. MayRequire/MayRequireAnyOf remain unresolved until exact version/DLC identity is supplied.
- **C.2 — Remaining operations:** AddModExtension and any other unsupported operation types remain explicit unresolved effects. Do not silently skip unsupported operations.
- **C.3 — Post-patch resolution:** the analyzer emits a separate `*.postpatch-def-references.jsonl` stream correlating the complete save candidate index against the simulated effective Def XML and a candidate-filtered scan of supplied inactive Mod roots. It distinguishes unique, duplicate, missing, inactive-source-only, removed/replaced-by-patch, type-hint mismatch and patch-affected candidates. If the active source catalog or patch simulation is incomplete, a single match is not promoted to a unique result. Inactive-source scope is explicitly limited to the supplied Mod roots; absent results do not prove that an unsupplied Mod root lacks the Def. Runtime DefDatabase resolution remains unverified.
- **C.3 — Resolution and acceptance:** classify unique, missing, duplicate/ambiguous, inactive-source, type-hint mismatch and patch-affected candidates. Keep every save field value a candidate until the matching Scribe API/CLR field evidence establishes it as a Def reference.

- Correlate serialized DefName candidates with Def definitions from the exact active game and Mod data set.
- Report resolved, missing, duplicate/ambiguous and unresolved Defs; retain package/source provenance and relevant Def type information.
- Compare save-embedded Mod metadata with the supplied `ModsConfig.xml`, including package identity and load order, before claiming a Def lookup is complete.
- Do not treat a string that resembles a DefName as a verified Def reference without supporting field/Scribe/type evidence.

M1.6 outputs must preserve evidence provenance and confidence. A static match is not proof of runtime instantiation, successful cross-reference resolution, or save validity.

### M2 — Mod configuration and definition-set audit

Complete the systematic `ModsConfig.xml` versus save-embedded Mod metadata comparison and connect it to assembly/Def coverage. Identify missing or ambiguous package roots, missing Def sources, duplicate PackageIds, unmatched assembly files and incomplete load-order evidence.

Current implementation includes a per-package coverage JSONL report:
- Save-embedded and ModsConfig package presence/order, duplicate IDs and load-order comparison.
- Active, inactive, missing and ambiguous discovered Mod roots; duplicate PackageIds across supplied roots.
- Selected Def/Patch XML source counts per active package.
- Optional hash matching of each discovered Mod `Assemblies/**/*.dll` against one or more manifest-verified `inspect-assembly-set` catalogs.
- Unmatched DLLs and absent Def/assembly folders are evidence gaps, not proof that a code assembly or Def source is required. Catalog verification covers the supplied catalogs only; it does not prove that the user supplied every installed root or expected assembly.
- No assemblies are loaded or executed. Runtime load success remains outside this audit.

### M3–M5 — Reports, stability, scale and acceptance
Complete integrated reports, error/unknown-data handling, regression fixtures, malformed-input handling, large-save resource profiling, complete-index verification, Linux/Windows builds and executable self-tests. Then run the CSM parser against the user's private real source and target saves and matching `ModsConfig.xml` files for **parser acceptance only**. Do not publish private saves, hashes, colony identifiers or private Mod lists to a public repository.

### M6 — CSM analyzer delivery
Deliver the accepted read-only parser/analyzer, documented evidence limits, reproducible build artifacts and acceptance report. The separate migration-writing Mod remains a later, separately authorized project.

## 3. Frozen migration design decisions

These are design constraints for the later migration system, **not permission to implement migration writes during M1.x**:

1. **A provides the colony; B provides the world.**
2. Original/source save A is read-only and must never be modified.
3. Mode B conflict policy: when an eligible conflict is positively identified, A's source data overrides the corresponding conflicting content in destination world B. Do not apply this blindly to world-authority objects, destination Map containers, shared/global dependencies, ideology, world pawns, research or unknown Mod state; these require explicit classification/adapters and safety gates.
4. Preserve unknown Mod XML payloads as completely as possible. Unknown does not mean safe to discard.
5. Complete indexes must not be silently truncated. Any bounded samples in human-readable reports must point to complete, integrity-verified archives.
6. The save's embedded Mod metadata must be compared with the corresponding `ModsConfig.xml`; do not claim complete compatibility analysis when that evidence is missing.
7. Fail closed whenever identity, ownership, Scribe semantics, Def resolution or migration-domain classification is ambiguous.

## 4. Evidence and implementation rules for all agents

- Read this roadmap and `CSM/docs/PROGRESS.md` before work. Also inspect the relevant phase specification and current code.
- The roadmap is authoritative for **direction**; `PROGRESS.md` is the implementation ledger; phase-specific specs define detailed behavior. If they conflict, stop and reconcile the documents before coding.
- Do not invent milestones, renumber phases, promote experiments to accepted milestones, or change the project's goal without the user's explicit approval.
- Do not add parallel/competing process documents. Update this roadmap only when the user changes the plan; update the progress ledger after each verified implementation increment.
- Preserve the existing .NET 10 analyzer architecture, read-only input behavior, JSONL/index archive design and PE metadata-only inspection model unless a demonstrated defect requires a narrowly scoped change.
- Keep all source-save inputs read-only. Write reports/artifacts only to explicit output paths.
- Keep complete records separate from bounded samples. No silent truncation or unreported loss.
- Preserve unknown Mod XML data and record why any data cannot be parsed or classified.
- Label evidence as one of: observed save/XML fact; exact target-build metadata/IL; public reference-source evidence; static candidate/inference; runtime-verified fact; pending verification.
- Never describe a Class/field-name match, LoadID-shaped token, DefName-like string, collection-shaped XML node or CLR signature as runtime truth without the required Scribe/runtime evidence.
- Never claim CI passed unless the exact commit's current GitHub Actions run is complete and successful on all required jobs. Historical CI records are not current CI evidence.
- Do not substitute historical assemblies from another RimWorld build for current-build evidence. The previously supplied historical `Managed.zip` corresponds to RimWorld 1.5.4063; it is not valid evidence for the current known 1.7.4985 baseline. If current-build game/Mod DLLs are unavailable, continue building generic parser capability but do not claim current-build Scribe/DefDatabase semantics.
- Never put the user's private save, private ModsConfig, private identifiers or derived private lists into a public commit.
- Before reverting or deleting files, inspect their contents and history. Revert only the identified unapproved experiment; do not erase valid source history or unrelated work.
- Every implementation change must include appropriate synthetic tests, documentation updates and a verified build/test result. If the environment cannot run a test, state that explicitly.

## 5. Current implementation snapshot

This snapshot prevents Agents from confusing the approved roadmap with experimental commits or stale progress fragments.

| Area | Current status | Validation |
|---|---|---|
| M1.1–M1.3 | Implemented in the historical project baseline | Historical records; do not treat as current CI |
| M1.4 | Bounded-memory/full-index/JSONL work remains an outstanding completion gate | Real large-save profiling and acceptance still required |
| M1.5 | Pawn/Thing/Map/World recognition, field-path indexes and XML-to-CLR member/ inheritance correlation were recorded through M1.5.9 | Historical CI recorded 2026-12-11; real-save completeness remains unproven |
| M1.6-A.1–A.3 | Assembly-set inventory, duplicate-safe correlation, semantic method metadata and enum constants implemented | Linux/Windows CI run `48712042136` passed |
| M1.6-B.1 | Metadata-only IL decoding and Scribe/DefDatabase callsite detection implemented | Linux/Windows CI run `48708845157` passed |
| M1.6-B.2 | Call-target signatures and in-assembly parameter names implemented | Linux/Windows CI run `48709351659` passed |
| M1.6-B.3 | Conservative basic-block-local argument candidates implemented | Linux/Windows CI run `48710344379` passed |
| M1.6-B.4 | LookMode/LoadSaveMode enum candidates and Scribe state field attribution implemented | Linux/Windows CI run `48711097320` passed |
| M1.6-B.5 | Cross-assembly Scribe/DefDatabase method and enum resolution via semantic API catalog implemented | Linux/Windows CI run `48713953318` passed |
| M1.6-B.6 | Lifecycle call-graph/custom callback tracing | Implemented; Linux and Windows CI run `48914629532` passed |
| M1.6-C.1 | Direct Def source catalog, package/load-folder mapping and full save-candidate correlation | Implemented; Linux/Windows CI run `48917435685` passed |\n| M1.6-C.2.1 | Safe node/attribute PatchOperation subset, ordered static simulation and provenance | Implemented; Linux/Windows CI run `48939682310` passed |\n| M1.6-C.2.2 | Sequence, Conditional, Test and Mod-display-name FindMod semantics | Implemented; Linux/Windows CI run `48939682310` passed |\n| M1.6-C.3 | Post-patch candidate resolution and acceptance | Implemented; Linux/Windows CI run `48941273524` passed |

Current code is maintained on `feature/csm-m1-save-analyzer`. The default `main` branch contains this roadmap and the direction correction so that Agents opening the default branch see the same authority.

### Exact-build input gap

The current known RimWorld baseline is 1.7.4985, but the analyzer must remain patch-version agnostic. No current-build 1.7.4985 `Assembly-CSharp.dll` or relevant Mod DLL set was available in the current work session. A historical `Managed.zip` from RimWorld 1.5.4063 must not be used as evidence for 1.7.4985 Scribe/DefDatabase semantics. Generic parser development can continue, but exact-build semantic conclusions require matching current game and Mod assemblies.

## 6. Immediate next actions

1. M1.6-A.1–A.3 are implemented and passed Linux/Windows CI: complete assembly-set inventory, duplicate-safe XML-to-assembly correlation, and semantic method/enum metadata catalogs.
2. M1.6-B.1–B.5 are implemented and passed Linux/Windows CI: metadata-only IL decoding, Scribe/DefDatabase callsite detection, parameter/stack argument candidates, LookMode/LoadSaveMode evidence, and cross-assembly API/enum resolution with ambiguity and provenance handling.
3. M1.6-B.6 and M1.6-C.1–C.3 are implemented and passed Linux/Windows CI. M2 package/Def/assembly coverage reporting is implemented; finish its Linux/Windows validation and extend synthetic coverage for catalog-integrity failures and incomplete supplied roots. Do not claim runtime assembly loading or runtime DefDatabase resolution.
4. Proceed to M1.6-C DefDatabase/Def candidate resolution with ModsConfig load order, direct XML definitions, patch operations and unresolved/duplicate cases; do not claim final runtime DefDatabase state from XML candidates alone.
5. Validate against the current supplied game/Mod assemblies. Do not use the historical RimWorld 1.5.4063 Managed.zip as evidence for the current known 1.7.4985 baseline; do not hard-code a patch version.
6. Keep M1.4 bounded-memory profiling and real-save acceptance visible as outstanding completion gates; do not silently mark them complete.

**Do not begin migration-writing Mod development during these phases.**
