# MFSF facility art / 设施美术

## Lookout tower — static stone tower sprite

The in-world lookout tower now uses one static sprite, `1.7/Textures/Things/Building/MFSF/LookoutPost.png` (392×574 RGBA), taken from the local "Medieval Tower" texture set by Okagrim (`Mods/3554443016/Textures/MedievalTower.png`). The earlier procedural four-direction mesh renderer has been removed.

- **One upright sprite, never rotated**: `graphicClass` is `Graphic_Single` with `drawRotated` set to `false`, and the building itself is `rotatable false` with `defaultPlacingRot South`. `Graphic_Single` would otherwise rotate the sprite with the building rotation (or, with rotation disabled but the building rotated East/West, swap the (3, 6) draw size and stretch the sprite sideways), which made the towers look crooked. Every direction now draws the identical upright image.
- **Colour comes from the building material**: the Def keeps `costStuffCount 90` and accepts only the `Stony` stuff category (`stuffCategories` = `Stony`). The texture is drawn through RimWorld's normal `GraphicColoredFor(Thing)` path, so `DrawColor` = `GetColorForStuff(Stuff)` tints the whole sprite from the chosen stone (marble, limestone, sandstone, granite, slate, etc.). No custom colour code is involved.
- **Footprint vs. tall sprite**: `size` stays `(3,3)`. Drawing follows the Medieval Tower `BunkerPatch.xml` layout: `graphicData.drawSize` is `(3, 6)` and `graphicData.drawOffset` is `(0, 0, 1.5)` so the tower base sits on the footprint's south edge while the tower rises 6 cells northward over the cells behind it. `altitudeLayer` is `BuildingOnTop` and `drawerType` is `MapMeshOnly`, so the sprite is printed into the map mesh below Pawn altitude; the guard therefore draws on top of the tower.
- **Guard on the top wooden platform**: the stationed guard still occupies the center cell for simulation, jobs, pathing, reservations and combat. `LookoutPawnPresentation` only offsets the draw origin to the centre of the wooden platform in the sprite: with the drawSize/drawOffset above, the platform centre sits at `PawnOffsetX = -0.05`, `PawnProjection = 2.99` cells relative to the building centre. The offset is the same for every rotation because the sprite is identical in every rotation.
- **Blueprint / UI icon**: like the BunkerPatch, `uiIconPath` now points at the tower sprite `Things/Building/MFSF/LookoutPost` so the architect-menu icon matches the building. `useBlueprintGraphicAsGhost` is true, so the blueprint ghost also uses the tower sprite. Total Fog's `1.7/Textures/UI/Watchtower/Build.png` is retained in the package but is no longer referenced by the Def.
- `Building_MSFLookout.cs` has no custom `DrawAt`, `Print` or mesh code; it only normalizes a horizontal (East/West) rotation from older saves back to South in `SpawnSetup` so existing rotated towers also load upright.

### Files
- `1.7/Textures/Things/Building/MFSF/LookoutPost.png` — static 392×574 tower sprite (Medieval Tower by Okagrim).
- `1.7/Textures/UI/Watchtower/Build.png` — unchanged Total Fog asset retained in the package (no longer referenced by the Def).
- `1.7/Defs/ThingDefs_Buildings/MFSF_Lookout.xml` — non-rotatable 3x3 stone-only Stuff building (`rotatable false`, `defaultPlacingRot South`), `Graphic_Single`, `drawSize (3, 6)`, `drawOffset (0, 0, 1.5)`, `drawRotated false`, `altitudeLayer BuildingOnTop`, `uiIconPath` = tower sprite.
- `Source/Facilities/Building_MSFLookout.cs` — building class that normalizes legacy horizontal rotations to South on spawn.
- `Source/Facilities/LookoutPawnPresentation.cs` — draw-only guard offset onto the top wooden platform (`PawnOffsetX -0.05`, `PawnProjection 2.99`).
- `Source/Mod/FacilityConstructionSettings.cs` — custom construction override preserves Stuff categories when the selected override is itself a Stuff; non-Stuff overrides remain cost-only and cannot provide native Stuff tinting.

### Acceptance requirements
- Confirm in-game that the tower appears once, upright, with the base sitting on the 3x3 footprint and the guard standing on the top wooden platform.
- Confirm the tower always draws upright with the same (3, 6) size, including towers that were rotated East/West in an older save, and that the guard offset stays on the platform.
- Confirm at least two stone Stuffs (e.g., sandstone vs. granite/marble) visibly tint the sprite; wood and metal must no longer be selectable as building materials.
- Confirm blueprint ghost, placement, deconstruction, guard destination and save/load. The static-sprite switch has been compiled and checked by GridTests but is not yet runtime-verified in RimWorld.

## Watchcrow tower — static pixel-art wooden crow tower

The 1x1 watchcrow tower uses one static sprite, `1.7/Textures/Things/Building/MFSF/WatchcrowTower.png` (448×1272 RGBA, cropped from the user-supplied `像素风木屋乌鸦塔.png` by trimming only fully transparent margins).

- **Footprint stays 1x1**: `size` is `(1,1)`, `passability` remains `PassThroughOnly`.
- **Drawn 1 cell wide × 3 cells tall**: `graphicData.drawSize` is `(1, 3)` with `graphicClass Graphic_Single` and `rotatable false`. `graphicData.drawOffset` is `(0, 0, 1)` so the birdhouse base sits on the south edge of the 1x1 footprint and the pole/crossbar/raven rise 3 cells northward.
- No custom rendering code: the default `Building` draws the sprite at `Building` altitude (below Pawns), and `graphicData.drawRotated` is `false` so the sprite always stays upright. Food selection uses the vanilla Storage tab (`IStoreSettingsParent`/`StorageSettings`/`ThingFilter`); nutrition and work logic are unchanged.

## Licensing
- `Build.png` is distributed under Apache-2.0 by Total Fog. See `THIRD-PARTY-NOTICES.md` and `ThirdParty/Apache-2.0-TotalFog-LICENSE.md`.
- `LookoutPost.png` is taken from the Steam Workshop mod "Medieval Tower" by Okagrim (local folder `Mods/3554443016`). Its About.xml has no license field and no permission document has been recorded; see `THIRD-PARTY-NOTICES.md`.
- `WatchcrowTower.png` is cropped from a user-supplied local image `像素风木屋乌鸦塔.png`; author and license are not recorded. See `THIRD-PARTY-NOTICES.md`.

