using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    /// <summary>
    /// Integrates telescope carry assignment into RimWorld's inventory
    /// generation. Only eligible NPC fighters (raiders, defenders, patrols,
    /// lookout guards) of medieval or higher tech factions receive a chance
    /// roll; colonists, traders, caravans, prisoners and visitors are excluded.
    /// </summary>
    [HarmonyPatch(typeof(PawnInventoryGenerator), nameof(PawnInventoryGenerator.GenerateInventoryFor))]
    internal static class Patch_PawnInventoryGenerator
    {
        private static void Postfix(Pawn p, PawnGenerationRequest request)
        {
            try
            {
                var config = MedievalStealthMod.Config;
                if (p == null || !config.Enabled || config.TelescopeNpcCarryChance <= 0f ||
                    MSFDefOf.MFSF_Telescope == null || p.inventory?.innerContainer == null ||
                    p.RaceProps?.Humanlike != true) return;
                var faction = p.Faction ?? request.Faction;
                if (faction == null || p.IsColonist || p.IsPrisoner) return;
                bool isTrader = p.kindDef?.trader == true || p.TraderKind != null;
                bool isFighter = p.kindDef?.isFighter == true;
                int tech = (int)(faction.def?.techLevel ?? TechLevel.Undefined);
                bool eligible = TelescopeNpcPolicy.EligibleCarrier(true, isFighter, isTrader,
                    p.IsPrisoner, faction == Faction.OfPlayer, p.IsColonist, tech);
                if (!eligible) return;
                float roll = TelescopeNpcPolicy.RollFor(p.thingIDNumber, p.kindDef?.shortHash ?? 0);
                if (!TelescopeNpcPolicy.ShouldCarry(eligible, config.TelescopeNpcCarryChance, roll)) return;
                TelescopeUtility.GiveTelescope(p);
            }
            catch (Exception e)
            {
                Log.WarningOnce("[MFSF] Telescope inventory generation skipped: " + e.Message, 0x4D465354);
            }
        }
    }
}
