using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Marker building for the MFSF lookout post.
    /// The in-world tower is the static Graphic_Single sprite
    /// Things/Building/MFSF/LookoutPost; RimWorld tints it automatically from
    /// the building's Stuff (Stony only) and Graphic_Single draws the same
    /// image for every Rot4, so North/East/South/West all look identical.
    /// The stationed guard's draw position is lifted onto the tower's top
    /// wooden platform by LookoutPawnPresentation; simulation stays on the
    /// center cell.
    /// </summary>
    public sealed class Building_MSFLookout : Building
    {
    }
}
