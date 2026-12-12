using System.Collections.Generic;
using RimWorld;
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

        // The saved set is player-owned intent, not a second movement/AI loop.
        internal static bool CanSetPlayerSneak(Pawn pawn)
        {
            var config = MedievalStealthMod.Config;
            return config.Enabled && config.ExperimentalSneak &&
                pawn != null && pawn.Spawned && !pawn.Dead && !pawn.Downed &&
                pawn.IsColonistPlayerControlled && pawn.Drafted && !pawn.InMentalState &&
                MSFSightMapComponent.Get(pawn.Map)?.Ready == true;
        }

        public static bool IsSneaking(Pawn pawn)
        {
            if (pawn == null || Instance == null) return false;
            if (pawn.IsColonistPlayerControlled)
                return Instance.sneakingPawns.Contains(pawn) && CanSetPlayerSneak(pawn);
            var config = MedievalStealthMod.Config;
            return config.Enabled && config.ExperimentalSneak && config.ExperimentalNpcSneak &&
                pawn.Spawned && MSFSightMapComponent.Get(pawn.Map)?.IsNpcSneaking(pawn) == true;
        }

        public static void SetSneaking(Pawn pawn, bool value)
        {
            if (pawn == null || Instance == null)
            {
                return;
            }

            if (value)
            {
                if (CanSetPlayerSneak(pawn)) Instance.sneakingPawns.Add(pawn);
            }
            else
            {
                Instance.sneakingPawns.Remove(pawn);
            }
        }

        internal void ClearForRemoval() => sneakingPawns.Clear();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref sneakingPawns, "msfSneakingPawns", LookMode.Reference);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                sneakingPawns = sneakingPawns ?? new HashSet<Pawn>();
                sneakingPawns.RemoveWhere(pawn => pawn == null || pawn.Destroyed || pawn.Dead);
                Instance = this;
            }
        }

        public override void GameComponentTick()
        {
            if (Find.TickManager != null && Find.TickManager.TicksGame % 2500 == 0 && sneakingPawns != null)
            {
                sneakingPawns.RemoveWhere(pawn => pawn == null || pawn.Destroyed || pawn.Dead);
            }
        }
    }
}
