using RimWorld;
using Verse;

namespace MedievalStealth
{
    [DefOf]
    internal static class MSFDefOf
    {
        public static ThingDef MFSF_PatrolMarker;
        public static JobDef MFSF_Patrol;
        public static WorkTypeDef MFSF_PatrolWorkType;

        static MSFDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(MSFDefOf));
        }
    }
}
