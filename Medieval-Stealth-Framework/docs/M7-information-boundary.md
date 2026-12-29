# M7 information boundary audit / 信息边界审计

Status: source integration and public-reference compilation are not runtime verification.
The external decompiled reference repository returned HTTP 451; no bypass attempted.
Use existing project adapters and public RimRef APIs; verify exact game hooks in 1.7.9790.

| Channel | Current adapter | Remaining verification |
|---|---|---|
| Pawn draw and shadows | DynamicDrawManager native cull flags | Runtime struct and hook; alternate draw mods |
| Pawn labels, bars, overhead overlays | Pawn.DrawGUIOverlay, GenMapUI.DrawThingLabel | Actual overlay coverage, third-party UI |
| Silhouettes | SilhouetteUtility.ShouldDrawSilhouette | Runtime signature and zoom modes |
| Mouse selection | Selector.SelectableObjectsUnderMouse, SelectInternal | Click, drag, multiselect |
| Existing selection | ReconcileSelection | Lost contact and map changes |
| Bootstrap / settings rebuild | Scoped non-player Pawn suppression until Ready | Initial draw, no flash; excluded maps vanilla |
| Hover readout / GUI target previews | Scoped GenUI ThingsUnderMouse / TargetsAt exact list or enumerable result adapters | Whether readout uses these methods in the actual game; direct cell listing remains unfiltered |
| Combat target candidates | AttackTargetFinder validator | Actual vanilla and modded combat selection |
| Manual attack | TargetingParameters filter | Attack, rescue, arrest, trade, nonattack abilities |
| Existing chase / attack Job | Optional sampled autonomous humanlike NPC AttackMelee / AttackStatic lease guard | Runtime job interruption, reacquisition, forced orders, drafted pursuit and other job types |
| Floating damage text | Opt-in synchronous TakeDamage scope + optional exact MoteMaker.ThrowText adapter; hidden victim, same map, local radius | Verify runtime binding and attribution; delayed/asynchronous or alternative text paths not covered |
| Other motes, flecks, projectiles, sounds | Not covered | Distinguish visible evidence from hidden-Pawn identity; no simulation suppression |
| Pawn-attached map highlights | Optional typed adapters for GenDraw.DrawTargetHighlight / TargetHighlighter.Highlight (static void, native game assembly, Thing / LocalTargetInfo / GlobalTargetInfo) | Runtime binding, specific caller behavior; other overloads, positional/world markers and camera jumps remain native |
| Map alerts, letters, look targets, event popups | Identifiable raid letter and facility alerts only; highlight drawing may be filtered when it retains a Pawn reference | Other native and third-party channels; letter contents and navigation may still disclose information |
| Static terrain, buildings, corpse/items | Live vanilla state; no historical snapshot | Frozen design does not promise hidden-world snapshots |

Never globally alter ThingGrid, health, reservation, simulation, WorkGiver or generic target search for presentation. Scoped GUI adapters are optional, use the existing frame cache, leave non-Pawn values untouched and never mutate vanilla-owned lists. No new per-tick scan. Direct query paths not routed through these GUI scopes are NOT claimed covered. Existing debug bypass stays intentional.
