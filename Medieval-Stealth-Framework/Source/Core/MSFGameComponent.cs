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
        private const int SneakHediffReconcileInterval = 30;

        public static MSFGameComponent Instance { get; private set; }

        private HashSet<Pawn> sneakingPawns = new HashSet<Pawn>();
        private readonly List<Pawn> invalidSneakingPawns = new List<Pawn>();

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
                if (CanSetPlayerSneak(pawn))
                {
                    Instance.sneakingPawns.Add(pawn);
                    SyncSneakHediff(pawn, true);
                }
            }
            else
            {
                Instance.sneakingPawns.Remove(pawn);
                SyncSneakHediff(pawn, false);
            }
        }

        // Health-tab indicator: one cosmetic hediff that mirrors the effective
        // player sneak state. Never touches movement, stats or AI.
        private static void SyncSneakHediff(Pawn pawn, bool sneaking)
        {
            if (pawn == null || pawn.Destroyed || pawn.health == null) return;
            HediffDef def = MSFDefOf.MFSF_Sneaking;
            if (def == null) return;
            Pawn_HealthTracker health = pawn.health;
            if (sneaking)
            {
                if (pawn.Dead || health.hediffSet.HasHediff(def)) return;
                Hediff hediff = health.AddHediff(def);
                if (hediff != null) hediff.Severity = 1f;
            }
            else
            {
                Hediff hediff = health.hediffSet.GetFirstHediffOfDef(def);
                while (hediff != null)
                {
                    health.RemoveHediff(hediff);
                    hediff = health.hediffSet.GetFirstHediffOfDef(def);
                }
            }
        }

        private void ReconcileSneakHediffs()
        {
            if (sneakingPawns == null || sneakingPawns.Count == 0) return;
            var config = MedievalStealthMod.Config;
            bool sneakEnabled = config.Enabled && config.ExperimentalSneak;
            invalidSneakingPawns.Clear();
            foreach (Pawn pawn in sneakingPawns)
            {
                if (pawn == null || pawn.Destroyed)
                {
                    invalidSneakingPawns.Add(pawn);
                    continue;
                }
                // Keep saved intent and its hediff while a freshly loaded map is
                // still initializing its sight component.
                if (sneakEnabled && !pawn.Dead && pawn.Map != null &&
                    MSFSightMapComponent.Get(pawn.Map)?.Ready != true)
                    continue;
                if (!CanSetPlayerSneak(pawn))
                {
                    invalidSneakingPawns.Add(pawn);
                    SyncSneakHediff(pawn, false);
                    continue;
                }
                SyncSneakHediff(pawn, true);
            }
            for (int i = 0; i < invalidSneakingPawns.Count; i++)
                sneakingPawns.Remove(invalidSneakingPawns[i]);
            invalidSneakingPawns.Clear();
        }

        internal void ClearForRemoval()
        {
            if (sneakingPawns != null)
            {
                foreach (Pawn pawn in sneakingPawns)
                    SyncSneakHediff(pawn, false);
                sneakingPawns.Clear();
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
            if (Instance != this) Instance = this;
            int ticks = Find.TickManager?.TicksGame ?? 0;
            if (ticks % SneakHediffReconcileInterval == 0)
                ReconcileSneakHediffs();
        }
    }
}
