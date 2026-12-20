using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Presentation-only concealment for things covered by the tactical fog.
    /// Fire and corpses that the player cannot currently see are hidden so a
    /// battle inside fog does not leak through flames or bodies. Other non-Pawn
    /// things keep vanilla behavior. Ally Pawns are visible while their cell is
    /// inside the player's (including ally-shared) vision. Never used for
    /// simulation, work, targeting or pathfinding.
    /// </summary>
    internal static class MSFThingConcealment
    {
        private static int cacheFrame = -1;
        private static Map cacheMap;
        private static readonly Dictionary<int, bool> frameCache = new Dictionary<int, bool>();

        internal static bool Allows(Thing thing)
        {
            if (!PawnPresentationPolicy.Enabled) return true;
            if (thing is not Fire && thing is not Corpse) return true;
            if (!thing.Spawned) return true;
            Map map = thing.Map;
            Faction player = Faction.OfPlayer;
            if (map == null || player == null) return true;
            var component = MSFSightMapComponent.Get(map);
            if (component == null || !component.InFogScope(MedievalStealthMod.Config)) return true;

            // Fire and corpses are numerous during raids; resolve each thing
            // once per frame instead of repeating grid lookups per draw pass.
            int now = Time.frameCount;
            if (cacheFrame != now || cacheMap != map)
            {
                frameCache.Clear();
                cacheFrame = now;
                cacheMap = map;
            }
            int id = thing.thingIDNumber;
            if (frameCache.TryGetValue(id, out bool cached)) return cached;
            bool allowed;
            if (!component.Ready) allowed = false;
            else
            {
                IntVec3 position = thing.Position;
                if (position.Fogged(map)) allowed = false;
                else if (!component.TryGetVisibility(player, position, out bool visible, out _)) allowed = false;
                else allowed = visible;
            }
            frameCache[id] = allowed;
            return allowed;
        }

        internal static bool AllowsAllyPawn(Thing thing)
        {
            if (thing is not Pawn pawn || !PawnPresentationPolicy.Enabled) return false;
            Faction player = Faction.OfPlayer;
            if (player == null) return false;
            Faction faction = pawn.Faction;
            if (faction == null || faction == player ||
                faction.RelationKindWith(player) != FactionRelationKind.Ally) return false;
            Map map = pawn.Map;
            if (map == null) return false;
            var component = MSFSightMapComponent.Get(map);
            if (component == null || !component.InFogScope(MedievalStealthMod.Config) || !component.Ready)
                return false;
            return component.TryGetVisibility(player, pawn.Position, out bool visible, out _) && visible;
        }
    }
}
