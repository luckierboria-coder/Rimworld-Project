using RimWorld;
using Verse;

namespace MedievalStealth
{
    [DefOf]
    internal static class MSFDefOf
    {
#pragma warning disable CS0649 // Populated by RimWorld DefOf initialization.
        public static ThingDef MFSF_PatrolMarker;
        public static JobDef MFSF_Patrol;
        public static WorkTypeDef MFSF_PatrolWorkType;

#pragma warning restore CS0649

        static MSFDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(MSFDefOf));
        }
    }
}
