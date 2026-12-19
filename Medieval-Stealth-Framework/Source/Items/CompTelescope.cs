using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MedievalStealth
{
    public sealed class CompProperties_MSFTelescope : CompProperties
    {
        public CompProperties_MSFTelescope() { compClass = typeof(CompMSFTelescope); }
    }

    /// <summary>
    /// Inventory tool marker. Provides the "pick up into inventory" float menu
    /// option so crafted telescopes can be carried by a Pawn without adding
    /// equipment, apparel or weapon slots.
    /// </summary>
    public sealed class CompMSFTelescope : ThingComp
    {
        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            foreach (var option in base.CompFloatMenuOptions(selPawn)) yield return option;
            if (!TelescopeUtility.CanPickUp(selPawn, parent)) yield break;
            yield return new FloatMenuOption("MFSF_TelescopePickUp".Translate(), () =>
            {
                if (!TelescopeUtility.TryStartPickUp(selPawn, parent))
                    Messages.Message("MFSF_TelescopePickUpFailed".Translate(), MessageTypeDefOf.RejectInput, false);
            });
        }

        public override string CompInspectStringExtra()
        {
            if (parent.Faction != null && parent.Faction != Faction.OfPlayer) return null;
            return "MFSF_TelescopeToolHint".Translate();
        }
    }
}
