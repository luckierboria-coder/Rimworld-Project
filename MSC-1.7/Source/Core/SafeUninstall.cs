using System;
using HarmonyLib;
using MSC.Melee;
using MSC.Range;
using RimWorld;
using Verse;

namespace MSC.Core
{
    internal static class SafeUninstall
    {
        // Deliberately session/game-local. Preparing is irreversible in this
        // running game; reopening a pre-cleanup backup restores original data.
        private static System.WeakReference<Game> preparedGame;
        private static bool failed;
        internal static bool Prepared => preparedGame != null && preparedGame.TryGetTarget(out var game) && game == Current.Game;
        internal static bool Failed => Prepared && failed;
        internal static void Prepare()
        {
            var game = Current.Game;
            if (game == null || Prepared || Scribe.mode != LoadSaveMode.Inactive) return;
            if (!Find.TickManager.Paused) { Messages.Message("MSC_Uninstall_Pause".Translate(), MessageTypeDefOf.RejectInput, false); return; }
            try
            {
                // Capture and purge all vanilla known pawn locations. The save
                // filter independently excludes markers in mod-owned containers.
                preparedGame = new System.WeakReference<Game>(game);
                failed = false;
                StanceHealthMarker.ClearPending();
                foreach (var pawn in new System.Collections.Generic.List<Pawn>(PawnsFinder.All_AliveOrDead)) StanceHealthMarker.Remove(pawn);
                RangeCombatHooks.ClearLaunchCredits();
                game.components.RemoveAll(c => c is StaminaGameComponent || c is MeleeGameComponent ||
                    c is GameComponent_RangedStanceRegistry);
                Log.Message("[MSC] Safe uninstall prepared: own GameComponents removed; transient markers and launch credits omitted.");
                Messages.Message("MSC_Uninstall_Done".Translate(), MessageTypeDefOf.PositiveEvent, false);
            }
            catch (Exception e)
            {
                failed = true;
                Log.Error("[MSC] Safe uninstall failed; do not save this session. Reload backup: " + e);
                Messages.Message("MSC_Uninstall_Failed".Translate(), MessageTypeDefOf.RejectInput, false);
            }
        }
    }
}
