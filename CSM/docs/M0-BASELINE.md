# CSM M0 — Frozen Requirements and Audit Baseline

## Product definition

CSM moves a colony from source save A into target save B.

- **B provides the world**: world map, world objects, world time, quests, history, diplomacy, factions and destination natural environment.
- **A provides the colony**: selected map content, pawns, buildings, items, inventories, equipment, colony-specific state and dependencies required by those objects.
- **Research is merged**: completed research from either save must not be lost. Unfinished progress from either save must be preserved under a conflict rule verified against the actual runtime fields.

## Frozen migration modes

### Mode A — Full map migration

Transfer the selected source map as a complete map unit, including map-local terrain and state, while retaining B's world. Dependencies outside the map must be explicitly analyzed and merged or reported.

### Mode B — Colony relocation to a different map

Preserve B's destination environment: terrain, coastline, rivers, natural rock, natural roofs, wild plants, biome/weather and natural resources. Move A's artificial colony content: pawns, buildings, furniture, items, inventories, player-built floors/roofs, colony zones/areas and supported colony settings.

Destination placement is previewed before application. The player can move the whole layout and adjust individual objects. Multi-cell objects remain atomic. Re-run legality checks after adjustments. No conflicting object may be silently discarded.

### Mode B — Source Override (approved requirement)

In addition to automatic and manual placement, the player may explicitly choose Source Override for all or selected conflicts. A's colony objects and their serialized state take placement priority. Replace only the conflicting B terrain layers and roof cells with corresponding A data where needed, and remove conflicting B map-local objects atomically. Preserve non-conflicting B natural environment and all B world-level authority. Keep multi-cell objects atomic; report removed B objects, changed cells and affected references, then revalidate placement, connectivity and dependencies. Out-of-bounds placement is not solved by override. Never modify either original save; apply only to the new output after preview and preflight. This is a future M2 feature, not implemented in the read-only analyzer.

## Data ownership matrix

| Data | Authority | Policy |
|---|---|---|
| World map, tiles, world objects | B | Preserve |
| World time / TickManager | B | Preserve B time base; rebase only recognized A absolute timestamps that must survive with colony objects |
| Quests, history, tales, battles, diplomacy | B | Preserve B; do not import A world history |
| Faction diplomacy/relations | B | Preserve B; source pawn faction affiliation requires explicit mapping |
| Colony map / pawn / building / item content | A | Transfer selected colony content |
| Completed research | A+B | Union; completed wins |
| Unfinished research progress | A+B | Preserve both contributions; merge rule must be verified against actual runtime semantics before implementation |
| Unknown Mod components / references | Source object | Preserve raw data where possible; classify and report; block output if loss may corrupt the save |

## Mode B object classification

| Category | Default source |
|---|---|
| Natural terrain, water, coastline, rivers | B |
| Natural rock and natural mineral deposits | B |
| Natural roofs and wild plants | B |
| Player-built buildings, furniture, facilities | A |
| Player-built floors, bridges and roofs | A, subject to destination legality |
| Colonists, animals, mechanoids | A |
| Ground items, containers and inventories | A |
| Player-created blueprints and construction frames | A, subject to Def and placement checks |
| Zones, areas, storage groups, designations | A, transformed and revalidated |
| Weather, snow, pollution and map-local natural state | B |

Classification must use runtime Def/Thing properties and ownership markers where available. A single TerrainDef natural flag or CanRemoveTopLayerAt check is insufficient to classify every player-created terrain layer.

## Evidence from the supplied Colony Relocation package

The user supplied Workshop package 3702372892.zip and an IL/metadata reverse-engineering archive for 1.6 and 1.7. The archive identifies PackageId nakamura.colonyrelocation and confirms the package contains DLLs and metadata but no original C# source/PDB.

The supplied IL metadata exposes a limited MapSnapshot with map size, terrain grid, under-terrain grid, roof grid, Things, Pawns and a special Armor Slots payload. PawnSnapshot and ThingSnapshot store selected scalar fields rather than full Scribe object graphs. The implementation reconstructs Pawns through PawnGenerator.GeneratePawn and Things through ThingMaker.MakeThing; it is a selective snapshot importer, not a lossless save merger.

The supplied reverse-engineering report records missing generic ThingComp/PawnComp state, many pawn trackers, bills, storage filters, container contents, map components, zones/areas/designations and world references. It also records non-transactional target clearing and object skipping. These findings are based on the user's supplied 1.6/1.7 IL exports, not original C# source.

Evidence files in the supplied archive:
- README_σ«íΦ«íτ╗ôΦ«║.md
- 1.7/metadata.txt, 1.7/il.txt, 1.7/exception_handlers.txt
- Corresponding 1.6 files.

## Version policy

The user's current test baseline is RimWorld 1.7.4985. This is a test baseline, not a compile-time or runtime hard-coded support ceiling.

- The standalone analyzer is version-agnostic and does not reference Assembly-CSharp.dll.
- The future Runtime Bridge must inspect the running game's version and assembly identity, then probe required types, fields, methods and serialization capabilities.
- Known capability profiles can enable specific operations.
- Unknown or partially matching profiles remain read-only; migration is disabled until reviewed.
- A numerically newer version string does not by itself prove compatibility.

## Evidence confidence labels

Every M0 technical statement must be classified as:
- **Verified from supplied IL/metadata** — directly present in the user's supplied reverse-engineering package.
- **Verified against a named game assembly/source version** — exact version and file hash recorded.
- **Reference only** — older decompilation or public compile reference, not proof of current runtime behavior.
- **Inference / pending save validation** — not yet confirmed with A/B saves and the matching game assembly.

## Safety invariants

1. Never overwrite either input save.
2. Write a separate output save only after full preflight passes.
3. Unknown object types/components must be preserved or explicitly reported.
4. Duplicate IDs, unresolved critical references, missing required Defs and invalid placement block output unless a safe adapter exists.
5. Transformations must be journaled and reproducible.
6. Source and target files must remain byte-identical after analysis and migration.