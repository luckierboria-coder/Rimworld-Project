using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Cell-only targeting source for the telescope. Draws only the geometric
    /// observation region outline and direction line; it never highlights or
    /// queries hidden Pawns, buildings or items inside fog.
    /// </summary>
    internal sealed class TelescopeTargetingSource : ITargetingSource
    {
        private readonly Pawn pawn;
        private readonly MedievalStealthSettings config;
        private readonly TargetingParameters parameters;
        private readonly List<int> region = new List<int>();
        private readonly List<IntVec3> regionCells = new List<IntVec3>();

        internal TelescopeTargetingSource(Pawn pawn, MedievalStealthSettings config)
        {
            this.pawn = pawn;
            this.config = config;
            parameters = new TargetingParameters
            {
                canTargetLocations = true,
                canTargetSelf = false,
                canTargetPawns = false,
                canTargetBuildings = false,
                canTargetItems = false,
                canTargetFires = false,
                canTargetAnimals = false,
                canTargetHumans = false,
                canTargetMechs = false,
                canTargetPlants = false,
                canTargetSubhumans = false,
                canTargetEntities = false,
                mustBeSelectable = false,
                mapBoundsContractedBy = 0
            };
        }

        public bool CasterIsPawn => true;
        public bool IsMeleeAttack => false;
        public bool Targetable => true;
        public bool MultiSelect => false;
        public bool HidePawnTooltips => true;
        public Thing Caster => pawn;
        public Pawn CasterPawn => pawn;
        public Verb GetVerb => null;
        public Texture2D UIIcon => null;
        public TargetingParameters targetParams => parameters;
        public ITargetingSource DestinationSelector => null;

        public bool CanHitTarget(LocalTargetInfo target) =>
            pawn != null && TelescopeUtility.IsValidTarget(pawn, target.Cell, config);

        public bool ValidateTarget(LocalTargetInfo target, bool showMessages = true) =>
            CanHitTarget(target);

        public void DrawHighlight(LocalTargetInfo target)
        {
            if (pawn == null || pawn.Map == null || !target.IsValid || !target.Cell.InBounds(pawn.Map))
                return;
            int radius = TelescopePolicy.ClampRadius(config.TelescopeRadius);
            TelescopePolicy.CollectRegionCells(pawn.Map.Size.x, pawn.Map.Size.z,
                target.Cell.x, target.Cell.z, radius, region);
            regionCells.Clear();
            var map = pawn.Map;
            for (int i = 0; i < region.Count; i++)
                regionCells.Add(map.cellIndices.IndexToCell(region[i]));
            GenDraw.DrawFieldEdges(regionCells, new Color(0.45f, 0.85f, 1f, 0.85f));
            if (TelescopeUtility.IsValidTarget(pawn, target.Cell, config))
            {
                GenDraw.DrawLineBetween(
                    pawn.Position.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                    target.Cell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                    SimpleColor.Cyan, 0.18f);
            }
        }

        public void OrderForceTarget(LocalTargetInfo target)
        {
            if (pawn == null) return;
            if (!TelescopeUtility.TryStartObserving(pawn, target.Cell))
                Messages.Message("MFSF_TelescopeStartFailed".Translate(), MessageTypeDefOf.RejectInput, false);
        }

        public void OnGUI(LocalTargetInfo target)
        {
        }
    }
}
