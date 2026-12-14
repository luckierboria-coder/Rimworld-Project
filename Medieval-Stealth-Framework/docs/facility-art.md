# MFSF facility art candidate / 设施美术候选
- Original procedural vector artwork, 256x256 RGBA PNG with transparent padding; no borrowed game or MO texture.
- LookoutPost: open timber platform, parapets and central south stair opening. User explicitly requested 3x3; size and drawSize are both (3,3), standable, nonrotatable, single guard on center cell. Vanilla combat LOS unchanged. Same DefName; 45 WoodLog, HP120, work800, radius40 and efficiency1.5 defaults unchanged pending balance and runtime tests.
- WatchcrowTower: 1x1 covered timber perch with food trough and decorative crow silhouette; no actual animal Pawn. Existing nutrition/hauling and 75 WoodLog default unchanged.
- Reproduce: node Tools/generate_facility_art.mjs from mod directory. The package validator checks path, footprint, 256x256 RGBA, chunk CRC, decompressed scanlines and presence of transparent and opaque pixels.
- Visual assets are a first candidate, not verified against in-game rendering or exact MO style. No assumption of actual elevated terrain or weapon LOS. Test guard draw order, center-cell pathing, cover effects across nine cells, building placement and map edge.
- Upgrade warning: remove old 1x1 lookout buildings, blueprints and frames while using the previous version before upgrading a test save; no automatic footprint migration is implemented. Retain the original Alpha 1 baseline and save backup.
