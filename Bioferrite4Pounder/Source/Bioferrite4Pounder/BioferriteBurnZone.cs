using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Bioferrite4Pounder
{
    [StaticConstructorOnStartup]
    internal static class ShellResearch
    {
        static ShellResearch()
        {
            var recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("MakeAmmo_4lbsCannonBall_Bioferrite");
            var project = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("BioferriteIgnition");
            if (project != null && project.techLevel >= TechLevel.Industrial)
                recipe?.researchPrerequisites?.Remove(project);
            LongEventHandler.ExecuteWhenFinished(ShellRegistration.Restore);
        }
    }

    // Shared across staggered pulses, including the last pulse of an expiring zone.
    public sealed class BurnCooldowns : MapComponent
    {
        private Dictionary<int, int> until = new Dictionary<int, int>();
        private readonly List<int> expired = new List<int>();
        private int nextPrune;
        public BurnCooldowns(Map map) : base(map) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref until, "BF4P_cooldowns", LookMode.Value, LookMode.Value);
            until ??= new Dictionary<int, int>();
        }

        public bool TryHit(int id, int now, int interval)
        {
            if (now >= nextPrune)
            {
                expired.Clear();
                foreach (var pair in until)
                    if (pair.Value <= now) expired.Add(pair.Key);
                foreach (int key in expired) until.Remove(key);
                nextPrune = now + interval;
            }
            if (until.TryGetValue(id, out int end) && now < end) return false;
            until[id] = now + interval;
            return true;
        }
    }

    public class BioferriteBurnZone : Thing
    {
        private const int DefaultDurationTicks = 900;       // 15 seconds
        private const int PulseIntervalTicks = 60;          // 1 damage pulse per second
        private const int FireMaintenanceIntervalTicks = 15;
        private const float PawnPulseDamage = 5f;
        private const float BuildingPulseDamage = 3f;
        private const float MinMaintainedFireSize = 0.4f;
        private const float MaxMaintainedFireSize = 0.75f;  // peak stays well below 1.0f (vanilla TrySpread threshold)

        private IntVec3 face = IntVec3.Invalid;
        private List<IntVec3> footprint;

        private bool Reached(Map map, IntVec3 cell)
        {
            if (footprint != null && !footprint.Contains(cell)) return false;
            return cell == Position || BlastCover.Visible(map, face.IsValid ? face : Position, cell);
        }

        public int expiryTick;
        public float zoneRadius = 3f;
        public Thing instigator;
        public ThingDef weaponDef;

        private List<int> ownedFireIds = new List<int>();
        private int nextPulseTick;
        private int nextFireMaintenanceTick;

        // Non-scribed runtime caches.
        private List<IntVec3> affectedCellsCache;
        private readonly List<Thing> cellBuffer = new List<Thing>();
        private readonly HashSet<Thing> hitThisPulse = new HashSet<Thing>();
        private bool cleanedUp;

        private static ThingDef cachedZoneDef;
        private static DamageDef cachedBurnDamageDef;

        private static ThingDef ZoneThingDef =>
            cachedZoneDef != null
                ? cachedZoneDef
                : (cachedZoneDef = DefDatabase<ThingDef>.GetNamedSilentFail("BF4P_BioferriteBurnZone"));

        private static DamageDef BurnDamageDef =>
            cachedBurnDamageDef != null
                ? cachedBurnDamageDef
                : (cachedBurnDamageDef = DefDatabase<DamageDef>.GetNamedSilentFail("BF4P_BioferriteBurn") ?? DamageDefOf.Burn);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref face, "BF4P_face", IntVec3.Invalid);
            Scribe_Collections.Look(ref footprint, "BF4P_exposed", LookMode.Value);
            Scribe_Values.Look(ref expiryTick, "BF4P_expiryTick", 0);
            Scribe_Values.Look(ref zoneRadius, "BF4P_zoneRadius", 3f);
            Scribe_References.Look(ref instigator, "BF4P_instigator");
            Scribe_Defs.Look(ref weaponDef, "BF4P_weaponDef");
            Scribe_Collections.Look(ref ownedFireIds, "BF4P_ownedFireIds", LookMode.Value);
            Scribe_Values.Look(ref nextPulseTick, "BF4P_nextPulseTick", 0);
            Scribe_Values.Look(ref nextFireMaintenanceTick, "BF4P_nextFireMaintenanceTick", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                ownedFireIds ??= new List<int>();
                affectedCellsCache = null;
            }
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            affectedCellsCache = null;
        }

        public void Initialize(int expiryTick, float zoneRadius, Thing instigator, ThingDef weaponDef)
        {
            int now = Find.TickManager.TicksGame;
            this.expiryTick = expiryTick;
            this.zoneRadius = zoneRadius;
            this.instigator = instigator;
            this.weaponDef = weaponDef;
            this.nextPulseTick = now + PulseIntervalTicks;
            this.nextFireMaintenanceTick = now; // ignite eligible ground on first tick
            affectedCellsCache = null;
        }

        /// <summary>
        /// Spawns one zone or refreshes an existing nearby zone instead of stacking overlapping damage zones.
        /// </summary>
        public static BioferriteBurnZone SpawnOrRefresh(Map map, IntVec3 center, float radius, int durationTicks, Thing instigator, ThingDef weaponDef, IntVec3 face, HashSet<IntVec3> exposed)
        {
            if (map == null || !center.InBounds(map))
            {
                return null;
            }

            ThingDef zoneDef = ZoneThingDef;
            if (zoneDef == null)
            {
                Log.ErrorOnce("Bioferrite4Pounder: ThingDef BF4P_BioferriteBurnZone is missing; cannot spawn burn zone.", 918273);
                return null;
            }

            int now = Find.TickManager.TicksGame;
            List<Thing> existingZones = map.listerThings.ThingsOfDef(zoneDef);
            for (int i = 0; i < existingZones.Count; i++)
            {
                if (existingZones[i] is BioferriteBurnZone existing && !existing.Destroyed)
                {
                    if (existing.Position == center && existing.face == face && existing.footprint != null && exposed.SetEquals(existing.footprint))
                    {
                        existing.expiryTick = Mathf.Max(existing.expiryTick, now + durationTicks);
                        if (instigator != null)
                        {
                            existing.instigator = instigator;
                        }
                        if (weaponDef != null)
                        {
                            existing.weaponDef = weaponDef;
                        }
                        return existing;
                    }
                }
            }

            BioferriteBurnZone zone = ThingMaker.MakeThing(zoneDef) as BioferriteBurnZone;
            if (zone == null)
            {
                Log.ErrorOnce("Bioferrite4Pounder: BF4P_BioferriteBurnZone failed to instantiate BioferriteBurnZone.", 918274);
                return null;
            }

            zone.face = face;
            zone.footprint = new List<IntVec3>(exposed);
            zone.Initialize(now + durationTicks, radius, instigator, weaponDef);
            GenSpawn.Spawn(zone, center, map, Rot4.North, WipeMode.Vanish);
            return zone;
        }

        protected override void TickInterval(int delta)
        {
            base.TickInterval(delta);
            if (Destroyed || cleanedUp)
            {
                return;
            }

            Map map = Map;
            if (map == null)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            if (now < expiryTick && now >= nextFireMaintenanceTick)
            {
                nextFireMaintenanceTick = now + FireMaintenanceIntervalTicks;
                MaintainGroundFires(map);
            }
            if (now >= nextPulseTick && nextPulseTick <= expiryTick)
            {
                nextPulseTick += PulseIntervalTicks;
                ApplyDamagePulse(map);
            }
            if (now >= expiryTick && !Destroyed) Destroy(DestroyMode.Vanish);
        }

        private List<IntVec3> GetAffectedCells()
        {
            if (affectedCellsCache != null)
            {
                return affectedCellsCache;
            }

            affectedCellsCache = new List<IntVec3>();
            int r = Mathf.CeilToInt(zoneRadius);
            float radiusSq = zoneRadius * zoneRadius;
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    if (dx * dx + dz * dz > radiusSq)
                    {
                        continue;
                    }
                    affectedCellsCache.Add(Position + new IntVec3(dx, 0, dz));
                }
            }
            return affectedCellsCache;
        }

        private Thing GetEffectiveInstigator()
        {
            return (instigator != null && !instigator.Destroyed) ? instigator : this;
        }

        private static Fire FindGroundFireAt(IntVec3 cell, Map map)
        {
            List<Thing> list = map.thingGrid.ThingsListAt(cell);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is Fire fire && !fire.Destroyed && fire.parent == null)
                {
                    return fire;
                }
            }
            return null;
        }

        private void MaintainGroundFires(Map map)
        {
            var previous = ownedFireIds;
            var current = spareIds;
            current.Clear();
            foreach (var cell in GetAffectedCells())
            {
                if (!cell.InBounds(map)) continue;
                if (!Reached(map, cell) || BlastCover.Solid(map, cell) || cell.GetTerrain(map)?.defName == "Space")
                {
                    var stale = FindGroundFireAt(cell, map);
                    if (stale != null && previous.Contains(stale.thingIDNumber)) stale.Destroy(DestroyMode.Vanish);
                    continue;
                }
                Fire fire = FindGroundFireAt(cell, map);
                if (fire == null)
                {
                    fire = (Fire)ThingMaker.MakeThing(ThingDefOf.Fire);
                    fire.fireSize = Rand.Range(0.4f, 0.55f);
                    GenSpawn.Spawn(fire, cell, map);
                    if (!fire.Spawned || fire.Destroyed) continue;
                }
                else if (!previous.Contains(fire.thingIDNumber)) continue;
                fire.fireSize = Mathf.Clamp(fire.fireSize, MinMaintainedFireSize, MaxMaintainedFireSize);
                current.Add(fire.thingIDNumber);
            }
            ownedFireIds = current;
            spareIds = previous;
        }
        private List<int> spareIds = new List<int>();

        private void ApplyDamagePulse(Map map)
        {
            DamageDef burnDef = BurnDamageDef;
            Thing effectiveInstigator = GetEffectiveInstigator();
            ThingDef effWeapon = weaponDef != null ? weaponDef : def;
            List<IntVec3> cells = GetAffectedCells();

            hitThisPulse.Clear();
            var cooldowns = map.GetComponent<BurnCooldowns>();
            int now = Find.TickManager.TicksGame;
            for (int i = 0; i < cells.Count; i++)
            {
                IntVec3 cell = cells[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                if (!Reached(map, cell)) continue;
                var barrier = BlastCover.Solid(map, cell) ? cell.GetEdifice(map) : null;
                // Copy cell list because TakeDamage can destroy things and mutate thingGrid lists.
                cellBuffer.Clear();
                cellBuffer.AddRange(cell.GetThingList(map));
                for (int j = 0; j < cellBuffer.Count; j++)
                {
                    Thing t = cellBuffer[j];
                    if (t == null || t.Destroyed || (barrier != null && t != barrier))
                    {
                        continue;
                    }

                    if (t is Pawn pawn)
                    {
                        if (pawn.Dead || !hitThisPulse.Add(pawn) || !cooldowns.TryHit(pawn.thingIDNumber, now, PulseIntervalTicks))
                        {
                            continue;
                        }
                        DamageInfo dinfo = new DamageInfo(burnDef, PawnPulseDamage, 0f, -1f, effectiveInstigator, null, effWeapon);
                        dinfo.SetBodyRegion(BodyPartHeight.Undefined, BodyPartDepth.Outside);
                        pawn.TakeDamage(dinfo);
                    }
                    else if (t is Building building)
                    {
                        if (!hitThisPulse.Add(building) || !cooldowns.TryHit(building.thingIDNumber, now, PulseIntervalTicks))
                        {
                            continue;
                        }
                        // DamageWorker multiplies by buildingDamageFactor (0.5) and building Flammability
                        // (min 0.05) via scaleDamageToBuildingsBasedOnFlammability on BF4P_BioferriteBurn.
                        DamageInfo binfo = new DamageInfo(burnDef, BuildingPulseDamage, 0f, -1f, effectiveInstigator, null, effWeapon);
                        building.TakeDamage(binfo);
                    }
                }
            }
        }

        private void CleanupOwnedFires(Map map)
        {
            foreach (var cell in GetAffectedCells())
            {
                if (!cell.InBounds(map)) continue;
                Fire fire = FindGroundFireAt(cell, map);
                if (fire != null && ownedFireIds.Contains(fire.thingIDNumber))
                    fire.Destroy(DestroyMode.Vanish);
            }
            ownedFireIds.Clear();
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (!cleanedUp)
            {
                cleanedUp = true;
                Map map = Map;
                if (map != null)
                {
                    CleanupOwnedFires(map);
                }
            }
            base.Destroy(mode);
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            int remaining = Mathf.Max(0, expiryTick - Find.TickManager.TicksGame);
            string extra = "BF4P_Remaining".Translate((remaining / 60f).ToString("F1"));
            return string.IsNullOrEmpty(baseStr) ? extra : baseStr + "\n" + extra;
        }
    }
}
