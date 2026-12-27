using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ChildApparelFilter
{
    public static class ChildApparelFilterUtility
    {
        public static bool IsDisallowed(Pawn pawn, ThingDef def)
        {
            var settings = ChildApparelFilterMod.Settings;
            if (settings == null || !settings.enabled) return false;
            if (pawn == null || def == null || def.apparel == null) return false;
            if (!pawn.DevelopmentalStage.Child()) return false;
            if (settings.onlyColonists && pawn.Faction != Faction.OfPlayer) return false;

            var filter = settings.allowedApparel;
            if (filter == null) return false;
            try
            {
                return !filter.Allows(def);
            }
            catch
            {
                return false;
            }
        }

        public static int StripDisallowedFromTracker(Pawn_ApparelTracker tracker, Pawn pawn)
        {
            if (tracker == null || pawn == null) return 0;
            var worn = tracker.WornApparel;
            if (worn == null || worn.Count == 0) return 0;

            List<Apparel> toRemove = null;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap != null && IsDisallowed(pawn, ap.def))
                {
                    if (toRemove == null) toRemove = new List<Apparel>();
                    toRemove.Add(ap);
                }
            }
            if (toRemove == null) return 0;

            int removed = 0;
            for (int i = 0; i < toRemove.Count; i++)
            {
                Apparel ap = toRemove[i];
                try
                {
                    if (tracker.Contains(ap))
                    {
                        tracker.Remove(ap);
                    }
                    if (ap.Spawned)
                    {
                        ap.DeSpawn();
                    }
                    if (pawn.MapHeld != null && pawn.PositionHeld.IsValid)
                    {
                        GenPlace.TryPlaceThing(ap, pawn.PositionHeld, pawn.MapHeld, ThingPlaceMode.Near);
                    }
                    else if (pawn.inventory != null && pawn.inventory.innerContainer != null)
                    {
                        pawn.inventory.innerContainer.TryAdd(ap, true);
                    }
                    removed++;
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[ChildApparelFilter] Failed to strip apparel: " + ex.Message, 918273646);
                }
            }
            return removed;
        }

        public static int StripAllDisallowedChildrenOnMaps()
        {
            int total = 0;
            try
            {
                if (Find.Maps == null) return 0;
                for (int m = 0; m < Find.Maps.Count; m++)
                {
                    Map map = Find.Maps[m];
                    if (map == null || map.mapPawns == null) continue;
                    var pawns = map.mapPawns.AllPawnsSpawned;
                    for (int i = 0; i < pawns.Count; i++)
                    {
                        Pawn p = pawns[i];
                        if (p == null || !p.DevelopmentalStage.Child() || p.apparel == null) continue;
                        total += StripDisallowedFromTracker(p.apparel, p);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[ChildApparelFilter] Manual strip failed: " + ex.Message);
            }
            return total;
        }
    }
}
