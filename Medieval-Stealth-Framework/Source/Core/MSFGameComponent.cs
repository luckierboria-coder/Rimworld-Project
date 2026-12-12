using System.Collections.Generic;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Game-wide player/AI sneak toggles. Pawn references are saved so the state survives
    /// map transitions and save/load; stale references are pruned periodically.
    /// </summary>
    public sealed class MSFGameComponent : GameComponent
    {
        public static MSFGameComponent Instance { get; private set; }

        private HashSet<Pawn> sneakingPawns = new HashSet<Pawn>();

        public MSFGameComponent(Game game)
        {
            Instance = this;
        }

        public static bool IsSneaking(Pawn pawn)
        {
            return pawn != null && Instance != null && Instance.sneakingPawns.Contains(pawn);
        }

        public static void SetSneaking(Pawn pawn, bool value)
        {
            if (pawn == null || Instance == null)
            {
                return;
            }

            if (value)
            {
                Instance.sneakingPawns.Add(pawn);
            }
            else
            {
                Instance.sneakingPawns.Remove(pawn);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref sneakingPawns, "msfSneakingPawns", LookMode.Reference);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                sneakingPawns = sneakingPawns ?? new HashSet<Pawn>();
                sneakingPawns.RemoveWhere(pawn => pawn == null || pawn.Destroyed);
                Instance = this;
            }
        }

        public override void GameComponentTick()
        {
            if (Find.TickManager != null && Find.TickManager.TicksGame % 2500 == 0 && sneakingPawns != null)
            {
                sneakingPawns.RemoveWhere(pawn => pawn == null || pawn.Destroyed);
            }
        }
    }
}
