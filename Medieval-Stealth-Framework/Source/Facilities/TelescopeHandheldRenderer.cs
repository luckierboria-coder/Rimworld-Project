using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Attached handheld overlay shown only while aiming or observing through a
    /// telescope. Follows the Pawn's four-way rotation and draw position.
    /// The texture slot is intentionally empty until authorized art is supplied;
    /// see docs/telescope-assets.md. No weapon/verb/equipment state is changed.
    /// </summary>
    public sealed class Mote_Telescope : Mote
    {
        private Pawn pawn;

        internal void AttachTo(Pawn target)
        {
            pawn = target;
            UpdatePose();
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            // Handheld overlays are never persisted; a restored copy without a
            // live owner would be an orphan visual, so remove it.
            if (respawningAfterLoad && (pawn == null || !pawn.Spawned || pawn.Map != map))
            {
                Destroy(DestroyMode.Vanish);
                return;
            }
            UpdatePose();
        }

        protected override void TimeInterval(float deltaTime)
        {
            base.TimeInterval(deltaTime);
            UpdatePose();
        }

        private void UpdatePose()
        {
            if (pawn == null || !pawn.Spawned || pawn.Map != Map) return;
            Rot4 rotation = pawn.Rotation;
            Vector3 facing = rotation.FacingCell.ToVector3();
            exactPosition = pawn.DrawPos + facing * 0.8f;
            Rotation = rotation;
            exactRotation = rotation.AsAngle;
            yOffset = rotation == Rot4.North ? -1.25f : -0.5f;
        }
    }

    internal static class TelescopeHandheldRenderer
    {
        private const string EastPath = "Things/Mote/MFSF/Telescope/Spyglass_east";
        private const string NorthPath = "Things/Mote/MFSF/Telescope/Spyglass_north";
        private const string SouthPath = "Things/Mote/MFSF/Telescope/Spyglass_south";
        private const string WestPath = "Things/Mote/MFSF/Telescope/Spyglass_west";

        // Authorized art must be supplied at the documented size (>= 64x64).
        // The bundled 32x32 transparent placeholders keep the def loadable but
        // are deliberately ignored so no invisible mote is spawned and the
        // placeholder is never mistaken for licensed art. Missing textures or
        // placeholders simply disable the overlay without error spam.
        private const int MinArtSize = 64;
        private static int artCache; // 0 unknown, 1 available, 2 unavailable

        internal static bool ArtAvailable()
        {
            if (artCache != 0) return artCache == 1;
            bool ok = IsRealTexture(EastPath) && IsRealTexture(NorthPath) &&
                IsRealTexture(SouthPath) && IsRealTexture(WestPath);
            artCache = ok ? 1 : 2;
            return ok;
        }

        private static bool IsRealTexture(string path)
        {
            Texture2D texture = ContentFinder<Texture2D>.Get(path, false);
            return texture != null && texture.width >= MinArtSize && texture.height >= MinArtSize;
        }

        internal static void Sync(Pawn pawn, ref Mote mote, MedievalStealthSettings config)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null || MSFDefOf.MFSF_Mote_Telescope == null)
            {
                Destroy(ref mote);
                return;
            }
            if (config == null || !config.TelescopeHandheldRender || !ArtAvailable())
            {
                Destroy(ref mote);
                return;
            }
            if (mote != null && !mote.Destroyed && mote.Spawned && mote.Map == pawn.Map)
                return;
            Destroy(ref mote);
            if (ThingMaker.MakeThing(MSFDefOf.MFSF_Mote_Telescope) is not Mote_Telescope created)
                return;
            created.solidTimeOverride = 999999f;
            GenSpawn.Spawn(created, pawn.Position, pawn.Map, WipeMode.Vanish);
            created.AttachTo(pawn);
            mote = created;
        }

        internal static void Destroy(ref Mote mote)
        {
            if (mote != null && !mote.Destroyed)
                mote.Destroy(DestroyMode.Vanish);
            mote = null;
        }
    }
}
