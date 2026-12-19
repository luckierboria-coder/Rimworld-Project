# MFSF facility art / 设施美术

## Lookout tower — Total Fog reference integration

The user selected Total Fog's `1.7/Textures/UI/Watchtower/Build.png` as the visual reference and construction icon. The original PNG is copied unchanged to `1.7/Textures/UI/Watchtower/Build.png` and used by the lookout Def's `uiIconPath` and blueprint ghost.

Important asset distinction:
- `Build.png` is a top-down construction/UI icon, not the in-world tower texture. Total Fog uses it through `WatchtowerIcons.Build` / `uiIconPath`.
- Total Fog's actual in-world tower is procedurally drawn with cached meshes and a white cutout material tinted from the selected Stuff. MFSF follows this architecture rather than stretching the flat UI icon across the map.
- MFSF's custom `Building_MSFLookout` creates separate body and foreground meshes and transforms local tower geometry for all four `Rot4` directions. The ladder opening remains on local south and therefore follows rotation correctly. The map's visual gravity/projection remains fixed; the sprite is not rotated as a flat image.
- Straightened geometry pass: every upright part is drawn on a fixed vertical face (`WallHalf 1.08`), the platform is a square deck (`DeckHalf 1.28`) raised by `PlatformHeight 1.65`, matching the guard's `PawnProjection = 1.65f`. There is no tapering base, no leaning struts and no bent ladder: the ladder is two straight rails with six level rungs, the deck is not flattened toward the viewer, the front fascia overlaps the deck lip so no background gap shows, and rails are drawn after posts so the top bar stays continuous. Stone uses symmetric staggered masonry joints; wood/metal use symmetric crossed braces with vertical corner posts, sill and top band. Faces seen edge-on collapse to one clean vertical rail bar instead of a split, blobby outline.
- Pawn presentation: the stationed guard remains at the building's native center cell for simulation, jobs, pathing, reservations and combat. A Harmony presentation scope applies a draw-only map-Z projection of 1.65 cells while the pawn is assigned and holding the post. This follows Total Fog's `TowerPresentation` / `PawnProjection` approach; it does not change `Pawn.Position` or teleport the pawn. Drafted guards at the post are also rendered on the platform.
- Material categories are accepted from Woody, Stony and Metallic. Stone uses masonry course treatment; wood/metal use structural beam treatment and the actual Stuff tint. The selected construction Stuff controls the rendered colour.
- The custom building suppresses the placeholder map-mesh print and draws cached meshes at building/pawn altitude layers. Rotation or Stuff changes invalidate and rebuild the cached meshes.

### Files
- `1.7/Textures/UI/Watchtower/Build.png` — unchanged upstream UI/build icon.
- `1.7/Defs/ThingDefs_Buildings/MFSF_Lookout.xml` — rotatable 3x3 Stuff-based lookout, default facing South.
- `Source/Facilities/Building_MSFLookout.cs` — four-direction, material-aware in-world mesh renderer.
- `Source/Mod/FacilityConstructionSettings.cs` — custom construction override preserves Stuff categories when the selected override is itself a Stuff; non-Stuff overrides remain cost-only and cannot provide native Stuff tinting.

### Directional acceptance requirements
- North, East, South, West must each produce their own transformed geometry.
- Do not rotate a finished flat sprite; map-space elevation must remain vertically consistent.
- Ladder and entry gap must remain on the tower's local south face after rotation.
- Body/foreground ordering must prevent front supports and ladder from being drawn behind the Pawn.
- Confirm all four rotations in-game, including blueprint ghost, placement, deconstruction, guard destination and save/load.
- Confirm at least one Woody, one Stony and one Metallic Stuff. The current mesh renderer has been added but is not yet runtime-verified in RimWorld.

### Other facility
The 1x1 watchcrow tower remains unchanged and its previous placeholder is still rejected. It requires a separate approved art pass.

### Licensing
The unchanged Total Fog Build icon is distributed under Apache-2.0. See `THIRD-PARTY-NOTICES.md` and `ThirdParty/Apache-2.0-TotalFog-LICENSE.md`.
