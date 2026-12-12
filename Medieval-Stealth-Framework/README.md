# MFSF — Medieval Fog of War & Stealth Framework

The user-approved project baseline is the repository-root [开发路径.md](../开发路径.md), including its final approval and supplemental requirements. The existing directory, assembly name and branch remain unchanged for continuity.



Unified tactical fog, symmetric stealth and non-omniscient combat targeting; lightweight patrols, staffed wall-penetrating lookout and nutrition-powered wall-penetrating watchcrow tower with alarms. All gameplay parameters configurable, bilingual UI, existing-save addition/removal as a release gate. No complex infiltration, new skills or modern security systems. MO optional.

The old MSF prototype is NOT a tested MFSF release. Its historical public RimRef 1.7.5028 build does not establish compatibility with exact target 1.7.9790. NNE is a design reference only.

## Current work

M1/M2 foundation and experimental game integration, not a playable release. The frozen scope is in the root roadmap.

- FactionVisibilityGrid, SightMaskBuilder and MapSightRegistry provide incremental faction coverage, symmetric shadowcasting, penetrating disks, source lifetime, opacity invalidation and exploration bitset persistence.
- MSFSightMapComponent reads live map opacity in bounded slices, tracks Pawn sources in a round-robin, and uses vanilla FogGrid only as an optional initialization input. Wall/door/despawn lifecycle hooks do not modify original gameplay results.
- New: LocalPawnIndex is a sparse map-local spatial bucket index of sampled spawned faction Pawns; ordinary source masks use quantized orientation, configurable cone and near radius. Facilities remain omnidirectional unless explicitly configured.
- New: ContactBook records sampled detection progress, current confirmation and expiring last-known coordinates separately. MapComponent samples local hostile candidates using the source mask and environmental factors, without a second per-pair GenSight scan. It has no AI or render consumer yet. Body orientation is a preliminary model; contact samples and spatial entries may lag movement, and dense bucket occupancy and opacity backlog need additional scheduling work before runtime activation. Contacts are transient in this revision.
- Retired prototype detection loop, target postfix and sneak movement/UI hooks stay disabled until the replacement is ready. No changes to normal work or pathing; no watchtower/watchcrow defs yet.
- Earlier runtime adapter and exploration build run 48921547200 succeeded against public RimRef 1.7.5028. Standalone tests 48922106882 and game build 48922119156 both succeeded. Actual target 1.7.9790 and in-game behavior remain unverified.
- New M2 preview: FogChunkQueue and MSFTacticalFogRenderer implement 16-cell chunks, dirty-cell coalescing, bounded per-frame color refresh, camera culling, cached Unity meshes and disposal on map removal/disable. The overlay uses MatBases.FogOfWar and leaves the original FogGrid unchanged. Off by default until runtime rendering is verified. English/Chinese preview toggle and explored-area opacity slider added.
- The preview is a visual overlay ONLY. It does not hide Pawn rendering/labels, live changes to buildings, selection, overlays or messages. Initial/changing chunks may lag, and material/depth/render ordering, pause/map switch and lifecycle need in-game tests. Not a complete fog-of-war mode.
- Latest standalone tests 48922570589 and game build 48922574774 were requested. See root roadmap for results.
- Current experimental work includes candidate-level automatic target filtering and manual ITargetingSource/drafted attack-menu filtering. Both are opt-in and not game-verified. Next: complete remaining object-presentation/input channels and player/NPC sneak behavior. No installable package yet.

## Build

```powershell
dotnet build Medieval-Stealth-Framework/Source/MedievalStealth.csproj -c Release
```

Existing .NET 10 / RimRef CI; exact local references via `-p:RimWorldReferenceDir=ABSOLUTE_PATH`. Read the root roadmap before making changes.

## Approved stealth scope and live contact update (2026-12-12)

Root roadmap section 13 freezes the user's approved stealth rules: configurable normal/sneak movement and environmental visibility, three awareness states, event-based sound and attack exposure, default lightweight raid-group policy plus an extensible autonomous NPC decision interface. These mechanics and their final settings UI are not implemented yet.

New FactionContactIndex maintains a reverse index of sampled positive confirmations by faction and target, with witness replacement, faction transfer and removal. ContactBook provides expiring confirmation leases separately from immutable last-known coordinates. MSFSightMapComponent validates actual current observer/target geometry when querying a lease: range, facing and current cached mask, or vanilla LOS when the mask is stale or opacity changes are pending. This removes the old requirement that both Pawns remain on their exact sampled cells and the global veto for any pending opacity event. The index is not itself authorization. Last-known coordinates still update only at sampling, not on read.

Standalone test run 48923739662 passed; latest game compile run 48923759905 was requested. No rendering/selection or AI consumer is enabled. Live LOS fallback needs profiling, sample gaps can miss brief losses of sight, dense witnesses/nearby candidates need further budget work, and actual game rendering and save compatibility remain untested. Next: player presentation query integration after these boundaries are checked, then the frozen stealth state and NPC policy interfaces.

## Experimental hostile Pawn presentation (2026-12-12)

PawnPresentationPolicy gates spawned hostile Pawns by the live-validated player faction contact index. It leaves owned, player-controlled, nonhostile, prisoner and uninitialized-map cases to vanilla. Results are cached for the current frame/map/game; only the map-update thread may consult the mutable registry. Unexpected worker callbacks retain native behavior. PawnPresentationPolicy does not despawn or alter a Pawn, change combat eligibility, or intercept normal work.

Patch_PawnPresentation adds optional post-native-cull model/shadow suppression, GUI overlay, label, silhouette and SelectInternal gates. The map component reconciles existing selections and clears presentation state on removal. Model culling uses the ComputeCulledThings API shape documented by the reviewed Total Fog upstream snapshot (not a verified match to the user's installed executable). No worker-thread read of the perception registry is intended. A missing optional hook may leave a presentation channel visible.

The bilingual ExperimentalPawnConcealment switch defaults off and requires ExperimentalFogOverlay. This is a partial preview, not a complete information boundary: hover lists, non-attack mouse targeting, alerts/letters, effects, corpses/flyers, live static geometry, mod-specific renderers, bootstrap and frame-cache delays remain to be audited. A separate opt-in ExperimentalCombatTargeting path now filters automatic candidates, drafted right-click attack menus and active ITargetingSource targeters, but needs in-game verification. No gameplay AI changes or new save types in this step. Build evidence and limitations are tracked in the root roadmap. Do not publish a playable release before in-game verification.

## Corrected user-approved mechanism decisions (2026-12-12)

The authoritative list is in root `开发路径.md` section 16. The corrected choice for exploration memory is **A: real-time static terrain**, not historical building snapshots. Non-player Pawns (hostile, allied, neutral and factionless wildlife) all accumulate detection; same-faction Pawns remain normally visible. Allies share confirmed contacts; neutral factions do not. Close-range valid sight can force confirmation. Fog is independently configurable by map category. Work-based patrol is the primary patrol design.

Current implementation increment:
- `FogMapScopePolicy` and five persisted category toggles (player home, hostile settlement, other settlement, quest/encounter, other map); all default on to preserve current behavior.
- Map scope is classified through player-home status, settlement faction hostility and other map parents; out-of-scope maps stop processing and release transient state.
- Local pawn index now includes factionless Pawns as detectable targets, while only faction-bearing, capable Pawns become observers. All non-own targets enter the same sparse ContactBook and faction contact index.
- Ally contact sharing is cached by faction and refresh interval, with a bilingual toggle. Same faction plus currently allied factions are queried; neutral factions are excluded.
- Configurable close-range force-confirm path uses the same current sight mask and observer visual capacity. It does not bypass wall occlusion.
- Standalone policy tests passed in run 48927594698. A public RimRef compile first found missing `RimWorld.Planet` namespace for `Settlement`; that fix was applied and the next build was requested. See section 17 in the roadmap for the final result.
- No game-in-session test yet. Actual map category classification, ally relation transitions, all-Pawn workload and UI concealment still require verification against the user's exact RimWorld 1.7 + MO environment.

## Latest implementation increment (2026-12-12)

The latest authoritative decisions are in root `开发路径.md` section 16; the corrected exploration choice is A (real-time static terrain), not a building-history snapshot.

- Fog scope now has five independent map-category toggles, defaulting on.
- All non-player Pawns, including allied, neutral and factionless wildlife, enter the same local candidate index and discovery process; own-faction Pawns remain visible. No second whole-map scan is introduced.
- Confirmed contacts are shared within the faction and with currently allied factions. Neutral factions do not share. Ally relation lists are cached and refresh on a configurable interval.
- A valid, unobstructed visual contact inside the configurable close radius can be force-confirmed immediately.
- The obsolete physical PatrolMarker Def, ThingID ordering and Thing-target patrol job have been removed. Patrol route data is stored as ordered `IntVec3` coordinates in `MSFPatrolRoute`, with per-Pawn multi-route assignments and a `NonScanJob` WorkGiver. The JobDriver uses vanilla cell pathing and repeats route traversal with Loop/PingPong modes. Pawn Gizmos, coordinate Designator, route editor (rename/order/insert/split/remove/dwell/color/priority/mode), cached route overlays and an explicit drafted-patrol ordered job are implemented in code. In-game verification remains pending.
- Standalone policy/contact tests passed (runs 48927594698 and 48927780666). Map scope/all-Pawn/ally/close-detection public RimRef build passed (run 48928004572).
- Coordinate patrol compiles against the public RimWorld 1.7.5028 reference in run 48938806989. Source-integrity and pure route selection/traversal tests pass in run 48938746629. Def XML loading, Work tab behavior, drafted control, pathing, job interruption, save/load, rendering and actual RimWorld 1.7.9790 + MO gameplay remain unverified. No installable release is available.

### Historical Work-marker patrol compile result (superseded by coordinate routes)

This historical result refers to the now-deleted physical PatrolMarker scaffold. That implementation was superseded by the pure-coordinate route system in roadmap section 19; its marker ThingDef, ThingID ordering and Thing-target JobDriver are not part of the current code.

Latest coordinate-patrol public-reference build: run 48938806989 completed/success, including the route editor, split/preview, drafted ordered-job mode, priority-tier short-circuit and disable-switch guards. This still does not validate in-game Def loading, runtime pathing, save/load or produce an installable package.


## Coordinate patrol implementation (2026-12-12)

The old physical marker ThingDef and marker ThingID traversal have been removed. The new route model stores ordered `IntVec3` nodes, per-node dwell overrides, route-level dwell, route color, internal priority and Loop/PingPong mode. A map component stores route definitions plus per-Pawn route membership, current route, last visited node and pending node state. Multiple routes may be assigned to one Pawn; multiple Pawns may share a route. Selection follows the approved order: higher route priority, keep the current route on equal priority, then nearest reachable node for initial entry; route ID is a deterministic final tie-breaker. WorkGiver uses `WorkGiver.NonScanJob` rather than `WorkGiver_Scanner`, and the JobDriver uses cell targets with vanilla path following. Standalone tests cover selection, Loop/PingPong traversal, blocked-node skipping, legacy marker absence, Def wiring, XML parsing and bilingual localization. Route editor/designator, selection-scoped overlay, assignment UI and drafted patrol are implemented in source; runtime validation remains pending. Read roadmap section 19 for the complete requirements.


### Coordinate patrol implementation status (2026-12-12)

The approved Surveillance Shift-inspired architecture is now implemented as a pure coordinate route system. It reuses the reference mod's MapComponent ownership, per-Pawn assignment, route-priority selection, NonScanJob WorkGiver and travel/dwell/advance JobDriver patterns, but does not copy its Building waypoint implementation. MFSF nodes are `IntVec3` values only.

- A Pawn can hold multiple route assignments; routes can be shared by multiple Pawns.
- Higher route priority wins; equal priority retains the actual current route; first entry uses the nearest reachable node; stable route ID breaks exact ties.
- Loop/PingPong traversal, route split, insert/remove/reorder, route and node dwell, color, rename and priority controls are present.
- Work patrol is non-scan and uses vanilla cell pathing. Drafted patrol is an explicit player-ordered job using the same route and JobDriver.
- The route overlay is selection-scoped, uses cached materials and shows node indices; the Designator draws a cursor preview line.
- Structural route edits preserve the Pawn's current node by coordinate identity; if that node is removed, the cursor is anchored before the next surviving node in Loop/PingPong order. Load-time invalid-node cleanup remaps valid cursors and safely resets corrupt/duplicate-node routes.
- Tests: run 48938746629 passed, including route selection, Loop/PingPong, unreachable-node skipping, legacy-marker absence, Def wiring, XML parsing, bilingual keys, assignment persistence structure and editor source integrity. Latest full build run 48938806989 completed successfully for drafted patrol, route split/preview, priority-tier short-circuit and disable-switch lifecycle.
- No in-game verification or installable package yet. The exact user's RimWorld 1.7.9790 + Medieval Overhaul environment still needs Def loading, Work tab, pathing, drafted control, save/load, overlay and performance testing.


- Experimental combat targeting is opt-in and defaults off. It composes a faction-contact predicate with vanilla `AttackTargetFinder.BestAttackTarget` before target scoring, and separately filters undetected hostile Pawns from the vanilla drafted right-click attack menu and active `ITargetingSource` targeters. Other manual targeting and third-party target paths remain outside verified coverage.
