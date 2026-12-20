using System;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Pure observer eligibility filter. Animals never act as sight observers,
    /// and vehicle/airship mods (whose Pawn subclasses or ThingDefs carry a
    /// Vehicle/Airship type name) are excluded from fog-of-war observation.
    /// Targets are unaffected: excluded pawns can still be seen by others.
    /// </summary>
    internal static class MSFObserverFilter
    {
        private static bool HasVehicleName(string name) =>
            !string.IsNullOrEmpty(name) &&
            (name.IndexOf("Vehicle", StringComparison.OrdinalIgnoreCase) >= 0 ||
             name.IndexOf("Airship", StringComparison.OrdinalIgnoreCase) >= 0);

        internal static bool IsVehicle(Pawn pawn)
        {
            if (pawn == null) return false;
            if (HasVehicleName(pawn.GetType().FullName)) return true;
            ThingDef def = pawn.def;
            return def != null && HasVehicleName(def.GetType().FullName);
        }

        internal static bool IsExcludedObserver(Pawn pawn) =>
            pawn == null || pawn.RaceProps?.Animal == true || IsVehicle(pawn);
    }
}
