using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace WorldSettlementCleaner
{
    /// <summary>
    /// Destructive world-map maintenance actions. These actions only target Settlement
    /// world objects; quest sites, ancient complexes, ambush sites and other world
    /// objects are deliberately left untouched.
    /// </summary>
    public static class WorldSettlementCleanerActions
    {
        [DebugAction("World", "Delete hostile faction settlements (keep neutral)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void DeleteHostileFactionSettlements()
        {
            ConfirmAndDelete(includeNeutral: false);
        }

        [DebugAction("World", "Delete ALL non-player faction settlements", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void DeleteAllNonPlayerFactionSettlements()
        {
            ConfirmAndDelete(includeNeutral: true);
        }

        private static void ConfirmAndDelete(bool includeNeutral)
        {
            if (Find.World == null || Find.WorldObjects == null)
            {
                Messages.Message("World map is not available.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<Settlement> targets = Find.WorldObjects.Settlements
                .Where(settlement =>
                    settlement != null &&
                    settlement.Faction != null &&
                    settlement.Faction != Faction.OfPlayer &&
                    (includeNeutral || settlement.Faction.HostileTo(Faction.OfPlayer)))
                .ToList();

            if (targets.Count == 0)
            {
                Messages.Message("No matching faction settlements were found.", MessageTypeDefOf.NeutralEvent, false);
                return;
            }

            string scope = includeNeutral
                ? "all non-player faction settlements, including neutral and allied factions"
                : "hostile faction settlements only (neutral and allied factions will be kept)";

            string message =
                "This will permanently remove " + targets.Count + " faction settlement(s) from the world map.\n\n" +
                "Scope: " + scope + ".\n\n" +
                "Your faction's settlements and all non-settlement world sites will be preserved.\n\n" +
                "This operation cannot be undone except by loading a save.";

            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                message,
                delegate
                {
                    int removed = 0;
                    foreach (Settlement settlement in targets)
                    {
                        if (settlement == null || settlement.Destroyed)
                            continue;

                        Find.WorldObjects.Remove(settlement);
                        removed++;
                    }

                    Messages.Message(
                        "Removed " + removed + " faction settlement(s).",
                        MessageTypeDefOf.PositiveEvent,
                        false);
                },
                "Delete settlements",
                "Cancel",
                null,
                "Confirm world-map cleanup"));
        }
    }
}
