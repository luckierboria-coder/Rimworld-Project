using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    // Main-thread presentation boundary. Never used for WorkGiver, reservations,
    // pathfinding, health, simulation or AI. Unverified adapters are opt-in.
    internal static class PawnPresentationPolicy
    {
        private static readonly Dictionary<int, bool> frameResults = new();
        private static int frame = -1;
        private static int presentationThread;
        private static Map cachedMap;
        private static Game cachedGame;
        private static readonly List<object> deselect = new();

        // Bind to MapComponentUpdate's thread, never let a worker enter the
        // mutable perception registry. Unexpected worker callers retain native
        // behavior; this is a preview, not a complete information boundary.
        internal static bool Enabled =>
            System.Threading.Volatile.Read(ref presentationThread) == Environment.CurrentManagedThreadId &&
            MedievalStealthMod.Config.Enabled &&
            MedievalStealthMod.Config.ExperimentalFogOverlay &&
            MedievalStealthMod.Config.ExperimentalPawnConcealment &&
            DebugViewSettings.drawFog &&
            Current.ProgramState == ProgramState.Playing;

        internal static bool Allows(Thing thing)
        {
            if (!Enabled || thing is not Pawn pawn || !pawn.Spawned ||
                pawn.Dead || pawn.Faction == null || pawn.IsPrisoner) return true;
            var player = Faction.OfPlayer;
            var map = pawn.Map;
            if (player == null || map == null || pawn.Faction == player ||
                pawn.IsColonistPlayerControlled || !pawn.HostileTo(player)) return true;
            var component = MSFSightMapComponent.Get(map);
            if (component == null || !component.Ready) return true;

            // Do not override vanilla fog; the underlying game retains its
            // own visibility rules. This gate may only suppress presentation.
            if (pawn.Position.Fogged(map)) return false;
            int now = Time.frameCount;
            if (frame != now || cachedMap != map || cachedGame != Current.Game)
            {
                frameResults.Clear();
                frame = now;
                cachedMap = map;
                cachedGame = Current.Game;
            }
            int id = pawn.thingIDNumber;
            if (!frameResults.TryGetValue(id, out bool visible))
            {
                visible = component.IsFactionContactConfirmed(player, pawn);
                frameResults.Add(id, visible);
            }
            return visible;
        }

        // Selected enemies may disappear after selection. Reconcile the tiny
        // selection list only, not every Pawn in the map or every job.
        internal static void ReconcileSelection(Map map)
        {
            System.Threading.Volatile.Write(ref presentationThread, Environment.CurrentManagedThreadId);
            if (!Enabled || Find.CurrentMap != map || Find.Selector == null) return;
            var selector = Find.Selector;
            var selected = selector.SelectedObjectsListForReading;
            deselect.Clear();
            for (int i = 0; i < selected.Count; i++)
                if (selected[i] is Pawn pawn && pawn.Map == map && !Allows(pawn))
                    deselect.Add(pawn);
            for (int i = 0; i < deselect.Count; i++) selector.Deselect(deselect[i]);
            deselect.Clear();
        }

        internal static void Clear()
        {
            frameResults.Clear();
            deselect.Clear();
            cachedMap = null;
            cachedGame = null;
            frame = -1;
        }
    }
}
