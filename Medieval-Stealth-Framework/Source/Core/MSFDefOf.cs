using RimWorld;
using Verse;

namespace MedievalStealth
{
    [DefOf]
    internal static class MSFDefOf
    {
#pragma warning disable CS0649 // Populated by RimWorld DefOf initialization.
        public static JobDef MFSF_Patrol;
        public static JobDef MFSF_LostContactSearch;
        public static JobDef MFSF_ManLookout;
        public static ThingDef MFSF_LookoutPost;
        public static JobDef MFSF_RefillWatchcrow;
        public static ThingDef MFSF_WatchcrowTower;
        public static JobDef MFSF_UseTelescope;
        public static ThingDef MFSF_Telescope;
        public static ThingDef MFSF_Mote_Telescope;
        public static WorkTypeDef MFSF_PatrolWorkType;
        public static HediffDef MFSF_Sneaking;

#pragma warning restore CS0649

        static MSFDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(MSFDefOf));
        }
    }
}
