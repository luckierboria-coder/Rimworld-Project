using RimWorld;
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
            if (!component.Ready) return false;
            IntVec3 position = thing.Position;
            if (position.Fogged(map)) return false;
            if (!component.TryGetVisibility(player, position, out bool visible, out _)) return false;
            return visible;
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
