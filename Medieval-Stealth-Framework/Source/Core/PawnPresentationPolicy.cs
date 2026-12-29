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
            if (!Enabled) return true;
            if (thing is not Pawn pawn) return MSFThingConcealment.Allows(thing);
            if (!pawn.Spawned || pawn.Dead) return true;
            var player = Faction.OfPlayer;
            var map = pawn.Map;
            if (player == null || map == null || pawn.Faction == player ||
                pawn.IsColonistPlayerControlled) return true;
            var component = MSFSightMapComponent.Get(map);
            if (component == null || !component.InFogScope(MedievalStealthMod.Config)) return true;

            // Resolve each Pawn's presentation once per rendered frame. Ally
            // visibility and contact confirmation are cached together so the
            // cull pass never repeats relation or witness queries per frame.
            int now = Time.frameCount;
            if (frame != now || cachedMap != map || cachedGame != Current.Game)
            {
                frameResults.Clear();
                frame = now;
                cachedMap = map;
                cachedGame = Current.Game;
            }
            int id = pawn.thingIDNumber;
            if (frameResults.TryGetValue(id, out bool allowed)) return allowed;

            if (MSFThingConcealment.AllowsAllyPawn(pawn))
                allowed = true;
            else if (!component.Ready || pawn.Position.Fogged(map))
                // Do not reveal unconfirmed Pawns during initial bootstrap or
                // a settings-triggered rebuild. Out-of-scope maps remain vanilla.
                allowed = PresentationBoundaryPolicy.Allows(true, false, true, component.Ready,
                    pawn.Position.Fogged(map), false);
            else
                allowed = PresentationBoundaryPolicy.Allows(true, false, true, true, false,
                    component.IsFactionContactConfirmed(player, pawn));
            frameResults[id] = allowed;
            return allowed;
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
