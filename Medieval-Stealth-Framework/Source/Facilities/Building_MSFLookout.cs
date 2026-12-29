using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Building class for the MFSF lookout post.
    /// The in-world tower is the static Graphic_Single sprite
    /// Things/Building/MFSF/LookoutPost; RimWorld tints it automatically from
    /// the building's Stuff (Stony only). The Def is non-rotatable and
    /// drawRotated is false, so the sprite is always drawn upright with the
    /// same (3, 6) draw size. The stationed guard's draw position is lifted
    /// onto the tower's top wooden platform by LookoutPawnPresentation;
    /// simulation stays on the center cell.
    /// </summary>
    public sealed class Building_MSFLookout : Building
    {
        // Older saves may still contain a horizontal (East/West) rotation.
        // Graphic_Single swaps the draw size for horizontal rotations when
        // drawRotated is false, which would stretch the tall sprite sideways.
        // Normalize the stored rotation before spawning.
        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            if (Rotation.IsHorizontal) Rotation = Rot4.South;
            base.SpawnSetup(map, respawningAfterLoad);
        }
    }
}
