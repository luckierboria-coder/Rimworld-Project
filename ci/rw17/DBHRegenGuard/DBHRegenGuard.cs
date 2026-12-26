using System;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using Verse;

namespace DBHRegenGuard
{
    /// <summary>
    /// Defensive Harmony guard for Dubs Bad Hygiene 3.2.3260 (RimWorld 1.7).
    ///
    /// Symptom being fixed:
    ///   Root level exception in Update(): NullReferenceException
    ///     at DubsBadHygiene.MapComponent_Hygiene.RegenSection()
    ///     at DubsBadHygiene.HygienePipeMapComp.RefreshInternetsOnTile(Int32 tile)
    ///     at Verse.Map.MapUpdate()
    ///
    /// DBH's MapUpdate prefix (GridRegen_Prefix) calls RegenPipeGrids() on the map whose
    /// pipe grid is dirty. When anything is dirty, RefreshInternetsOnTile() iterates the
    /// static dictionary MapComponent_Hygiene.DBHComps (all maps ever registered, keyed by
    /// Map.uniqueID) and calls RegenSection() on every component. RegenSection() uses
    /// Find.CameraDriver.CurrentViewRect, map.mapDrawer and the mapDrawer section layers
    /// (SectionLayer_Irrigation / XSectionLayer_Sewage). If any entry belongs to a map that
    /// is disposed / has no MapDrawer / lacks those section layers (e.g. vehicle maps from
    /// Vehicle Map Framework, removed or half-removed maps from map-expansion mods, stale
    /// DBHComps entries), the null dereference escapes DBH's MapUpdate prefix and aborts
    /// Verse.Map.MapUpdate for the current map every time the pipe grid becomes dirty.
    ///
    /// Fix: skip RegenSection for invalid components (prefix) and swallow any remaining
    /// exception from RegenSection (finalizer), so a bad map can never break MapUpdate.
    /// The DBH section layers are only visual overlays; skipping them for an invalid map
    /// has no gameplay effect.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        private const string HarmonyId = "allen.dbh.reggenguard";
        private static int _warned;
        private static FieldInfo _irrigationGrid;
        private static FieldInfo _sewageGrid;

        static Bootstrap()
        {
            try
            {
                Type compType = AccessTools.TypeByName("DubsBadHygiene.MapComponent_Hygiene");
                if (compType == null)
                {
                    Log.Warning("[DBHRegenGuard] DubsBadHygiene.MapComponent_Hygiene not found; nothing patched.");
                    return;
                }

                MethodInfo regen = AccessTools.Method(compType, "RegenSection", Type.EmptyTypes);
                if (regen == null)
                {
                    Log.Warning("[DBHRegenGuard] MapComponent_Hygiene.RegenSection not found; nothing patched.");
                    return;
                }

                _irrigationGrid = AccessTools.Field(compType, "IrrigationGrid");
                _sewageGrid = AccessTools.Field(compType, "SewageGrid");

                MethodInfo prefix = typeof(Bootstrap).GetMethod(nameof(Prefix), BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo finalizer = typeof(Bootstrap).GetMethod(nameof(Finalizer), BindingFlags.Static | BindingFlags.NonPublic);

                var harmony = new Harmony(HarmonyId);
                harmony.Patch(regen,
                    prefix: new HarmonyMethod(prefix),
                    finalizer: new HarmonyMethod(finalizer));

                Log.Message("[DBHRegenGuard] Patched MapComponent_Hygiene.RegenSection (prefix null-guards + finalizer).");
            }
            catch (Exception ex)
            {
                Log.Warning("[DBHRegenGuard] Patch setup failed: " + ex);
            }
        }

        // Returns false (skip original) when the component or its map cannot be refreshed safely.
        private static bool Prefix(MapComponent __instance)
        {
            if (__instance == null) return false;

            Map map = __instance.map;
            if (map == null || map.Disposed) return false;
            if (map.mapDrawer == null) return false;

            if (_irrigationGrid != null && _irrigationGrid.GetValue(__instance) == null) return false;
            if (_sewageGrid != null && _sewageGrid.GetValue(__instance) == null) return false;

            return true;
        }

        // Swallows any exception still thrown by RegenSection so DBH's MapUpdate prefix
        // cannot abort Verse.Map.MapUpdate. Logs the first few occurrences only.
        private static Exception Finalizer(Exception __exception, MapComponent __instance)
        {
            if (__exception == null) return null;

            if (Interlocked.Increment(ref _warned) <= 3)
            {
                string info = "unknown";
                try
                {
                    Map map = __instance != null ? __instance.map : null;
                    if (map == null)
                    {
                        info = "comp=" + (__instance != null) + " map=null";
                    }
                    else
                    {
                        info = "map=" + map.UniqueLoadID + " tile=" + map.Tile + " drawer=" + (map.mapDrawer != null) + " disposed=" + map.Disposed;
                    }
                }
                catch
                {
                }
                Log.Warning("[DBHRegenGuard] Suppressed RegenSection exception (" + info + "): " + __exception.GetType().Name + ": " + __exception.Message);
            }

            return null;
        }
    }
}
