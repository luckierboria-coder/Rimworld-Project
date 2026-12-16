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
        private static Game preparedGame;
        internal static bool Prepared => preparedGame != null && preparedGame == Current.Game;
        internal static void Prepare()
        {
            var game = Current.Game;
            if (game == null || Prepared || Scribe.mode != LoadSaveMode.Inactive) return;
            if (!Find.TickManager.Paused) { Messages.Message("MSC_Uninstall_Pause".Translate(), MessageTypeDefOf.RejectInput, false); return; }
            try
            {
                // Capture and purge all vanilla known pawn locations. The save
                // filter independently excludes markers in mod-owned containers.
                preparedGame = game;
                foreach (var pawn in PawnsFinder.All_AliveOrDead) StanceHealthMarker.Remove(pawn);
                RangeCombatHooks.ClearLaunchCredits();
                game.components.RemoveAll(c => c is StaminaGameComponent || c is MeleeGameComponent ||
                    c is GameComponent_RangedStanceRegistry);
                Log.Message("[MSC] Safe uninstall prepared: own GameComponents removed; transient markers and launch credits omitted.");
                Messages.Message("MSC_Uninstall_Done".Translate(), MessageTypeDefOf.PositiveEvent, false);
            }
            catch (Exception e)
            {
                Log.Error("[MSC] Safe uninstall failed; do not save this session. Reload backup: " + e);
                Messages.Message("MSC_Uninstall_Failed".Translate(), MessageTypeDefOf.RejectInput, false);
            }
        }
    }
}
