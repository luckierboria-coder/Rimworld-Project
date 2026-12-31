using System.Collections.Generic;
using CombatExtended;
using ProjectileImpactFX;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Bioferrite4Pounder
{
    internal static class BlastCover
    {
        internal static bool Solid(Map map, IntVec3 c)
        {
            if (!c.InBounds(map)) return true;
            var b = c.GetEdifice(map);
            return b is Building_Door door ? !door.Open : b != null && b.def.fillPercent >= 1f;
        }

        internal static IntVec3 Face(Map map, IntVec3 center, Vector3 dir)
        {
            if (!Solid(map, center)) return center;
            var x = new IntVec3(-System.Math.Sign(dir.x), 0, 0);
            var z = new IntVec3(0, 0, -System.Math.Sign(dir.z));
            var step = Mathf.Abs(dir.x) >= Mathf.Abs(dir.z) ? x : z;
            if (!Solid(map, center + step)) return center + step;
            return center + x + z;
        }

        // Supercover traversal. A wall is itself a valid final target, never a transit cell.
        internal static bool Visible(Map map, IntVec3 from, IntVec3 to)
        {
            if (!to.InBounds(map) || Solid(map, from)) return false;
            int dx = to.x - from.x, dz = to.z - from.z;
            var sx = new IntVec3(System.Math.Sign(dx), 0, 0);
            var sz = new IntVec3(0, 0, System.Math.Sign(dz));
            int nx = System.Math.Abs(dx), nz = System.Math.Abs(dz);
            for (int i = 0, j = 0; i < nx || j < nz;)
            {
                int d = (2*i+1)*nz - (2*j+1)*nx;
                if (d == 0 && (Solid(map, from+sx) || Solid(map, from+sz))) return false;
                if (d <= 0) { from += sx; i++; }
                if (d >= 0) { from += sz; j++; }
                if (from != to && Solid(map, from)) return false;
            }
            return true;
        }
    }

    public class BioferriteIncendiaryProjectile : ProjectileCE
    {
        public bool detonated;


        private static readonly List<Thing> SuppressionScratch = new List<Thing>();
        private static readonly HashSet<Pawn> SuppressionDedup = new HashSet<Pawn>();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref detonated, "BF4P_detonated", false);
        }

        public override void Impact(Thing hitThing)
        {
            if (detonated || Destroyed)
            {
                return;
            }
            detonated = true;
            landed = true;

            Map map = Map;
            if (map == null)
            {
                Destroy(DestroyMode.Vanish);
                return;
            }

            ProjectilePropertiesCE props = Props;
            Vector3 explodePos = ExactPosition;

            // Multi-tile pawns and boundary collisions: center burst on target body like CE's explosive shells.
            if (hitThing is Pawn pawnTarget)
            {
                Vector3 p = pawnTarget.DrawPos;
                p.y = explodePos.y;
                ExactPosition = p;
                explodePos = p;
            }
            else
            {
                // Apply CE's cell-boundary correction so west/south shots explode on the struck cell.
                if (ShotLine.direction.x < 0f && Mathf.Approximately(explodePos.x, (int)explodePos.x))
                {
                    explodePos.x -= 0.5f;
                }
                if (ShotLine.direction.z < 0f && Mathf.Approximately(explodePos.z, (int)explodePos.z))
                {
                    explodePos.z -= 0.5f;
                }
            }

            IntVec3 center = explodePos.ToIntVec3();
            if (!center.IsValid || !center.InBounds(map))
            {
                Destroy(DestroyMode.Vanish);
                return;
            }
            Position = center;

            TerrainDef terrain = center.GetTerrain(map);
            if (!props.detonateInSpace && terrain != null && terrain.defName == "Space")
            {
                Destroy(DestroyMode.Vanish);
                return;
            }

            GenClamor.DoClamor(this, 12f, ClamorDefOf.Impact);

            if (Controller.settings.EnableExtraEffects)
            {
                ImpactFleckThrower.ThrowFleck(explodePos, center, map, props, def, hitThing, shotRotation);
            }

            DamageDef damageDef = DamageDef ?? DefDatabase<DamageDef>.GetNamedSilentFail("BF4P_BioferriteFlame") ?? DamageDefOf.Flame;
            SoundDef sound = props.soundExplode ?? damageDef.soundExplosion;
            Thing effectiveInstigator = (launcher != null && !launcher.Destroyed) ? launcher : this;
            ThingDef weaponDef = equipmentDef ?? (equipment != null ? equipment.def : null) ?? def;

            // Fixed base burst damage (15) rather than kinetic-energy-scaled DamageAmount, AP forced to 0.
            int burstDamage = Mathf.Max(1, def.projectile.GetDamageAmount((Thing)null));
            float radius = props.explosionRadius > 0f ? props.explosionRadius : 2.5f;

            var face = BlastCover.Face(map, center, ShotLine.direction);
            var exposed = new HashSet<IntVec3>();
            var heat = new HashSet<Thing>();
            var shock = new HashSet<Thing>();
            bool covered = false;
            // Snapshot before any damage can demolish cover.
            for (int x = -4; x <= 4; x++)
            for (int z = -4; z <= 4; z++)
            {
                var c = center + new IntVec3(x, 0, z);
                int dist = x*x + z*z;
                if (!c.InBounds(map) || dist > (radius+1f)*(radius+1f)) continue;
                if (dist <= radius*radius && BlastCover.Solid(map, c)) covered = true;
                if (face != center && (x*(face.x-center.x) + z*(face.z-center.z)) < 0) continue;
                if (c != center && !BlastCover.Visible(map, face, c)) continue;
                exposed.Add(c);
                if (dist > radius*radius && dist > 2) continue;
                var barrier = BlastCover.Solid(map, c) ? c.GetEdifice(map) : null;
                foreach (Thing t in c.GetThingList(map))
                {
                    if (barrier != null && t != barrier) continue;
                    if (!(t is Pawn || t is Building || t is Plant || t.def.category == ThingCategory.Item)) continue;
                    if (dist <= radius*radius) heat.Add(t);
                    if (dist <= 2) shock.Add(t);
                }
            }
            // CE 60mm incendiary pattern; use the pre-impact cover mask for fuel too.
            var fuel = DefDatabase<ThingDef>.GetNamedSilentFail("BF4P_BurningPowder");
            foreach (var c in exposed)
            {
                if (c.DistanceTo(center) > radius || BlastCover.Solid(map, c)) continue;
                var ground = c.GetTerrain(map);
                if (ground == null || ground.IsWater || ground.defName == "Space") continue;
                var contents = c.GetThingList(map);
                if (contents.Exists(t => t.def == ThingDefOf.Filth_FireFoam)) continue;
                if (fuel != null && (c == face || Rand.Chance(0.40f)) &&
                    !contents.Exists(t => t.def == fuel))
                    GenSpawn.Spawn(ThingMaker.MakeThing(fuel), c, map);
                if (covered)
                    FireUtility.TryStartFireIn(c, map, 0.6f, effectiveInstigator);
            }
            ApplyBurstSuppression(map, center, radius + 1f, props.suppressionFactor, exposed);
            if (covered)
            {
                // CE's radial propagation from inside a wall could reach both faces.
                sound?.PlayOneShot(new TargetInfo(center, map));
                foreach (Thing t in heat)
                    if (t.Spawned && !t.Destroyed)
                        t.TakeDamage(new DamageInfo(damageDef, burstDamage, 0f, -1f, effectiveInstigator, null, weaponDef));
            }
            else
            {
                GenExplosionCE.DoExplosion(
                    center: center,
                    map: map,
                    radius: radius,
                    damType: damageDef,
                    instigator: effectiveInstigator,
                    damAmount: burstDamage,
                    armorPenetration: 0f,
                    explosionSound: sound,
                    weapon: weaponDef,
                    projectile: def,
                    intendedTarget: null,
                    postExplosionSpawnThingDef: null,
                    postExplosionSpawnChance: 0f,
                    postExplosionSpawnThingCount: 1,
                    postExplosionGasType: null,
                    postExplosionGasRadiusOverride: null,
                    postExplosionGasAmount: 255,
                    applyDamageToExplosionCellsNeighbors: false,
                    preExplosionSpawnThingDef: null,
                    preExplosionSpawnChance: 0f,
                    preExplosionSpawnThingCount: 1,
                    chanceToStartFire: props.explosionChanceToStartFire,
                    damageFalloff: false,
                    direction: null,
                    ignoredThings: null,
                    doVisualEffects: true,
                    doSoundEffects: true,
                    screenShakeFactor: props.screenShakeFactor,
                    height: explodePos.y
                );
            }
            foreach (Thing t in shock)
                if (t.Spawned && !t.Destroyed)
                    t.TakeDamage(new DamageInfo(DamageDefOf.Bomb, 15f, 0f, -1f, effectiveInstigator, null, weaponDef));

            Destroy(DestroyMode.Vanish);
        }

        private void ApplyBurstSuppression(Map map, IntVec3 center, float radius, float suppressionFactor, HashSet<IntVec3> exposed)
        {
            if (suppressionFactor <= 0f)
            {
                return;
            }

            SuppressionDedup.Clear();
            int r = Mathf.CeilToInt(radius);
            float radiusSq = radius * radius;

            for (int dx = -r; dx <= r; dx++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    if (dx * dx + dz * dz > radiusSq)
                    {
                        continue;
                    }
                    IntVec3 cell = center + new IntVec3(dx, 0, dz);
                    if (!exposed.Contains(cell) || BlastCover.Solid(map, cell))
                    {
                        continue;
                    }

                    List<Thing> things = cell.GetThingList(map);
                    SuppressionScratch.Clear();
                    SuppressionScratch.AddRange(things);
                    for (int i = 0; i < SuppressionScratch.Count; i++)
                    {
                        if (SuppressionScratch[i] is Pawn p && !p.Dead && SuppressionDedup.Add(p))
                        {
                            ApplySuppression(p, 0.5f);
                        }
                    }
                }
            }
        }
    }
}
