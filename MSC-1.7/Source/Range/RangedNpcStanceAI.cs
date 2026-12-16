using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using MSC.Core;
using MSC.Melee;

namespace MSC.Range
{
    // Called by the same staggered combat-only scheduler as melee AI.
    internal static class RangedNpcStanceAI
    {
        private struct Snapshot
        {
            public float pressure, closeThreat, distance, moving, weaponMass, armorMass;
            public float enemyArmor, health, stamina, skill;
        }

        internal static void Evaluate(Pawn pawn, PawnMeleeState state)
        {
            var registry = GameComponent_RangedStanceRegistry.Instance;
            if (registry == null || !CombatStamina.CanActivate(pawn)) return;
            var current = registry.GetActiveStance(pawn);
            var s = Capture(pawn);
            var hash = MeleeNpcStanceAI.BeginSnapshot(pawn, true);
            MeleeNpcStanceAI.AddSnapshot(ref hash, s.pressure); MeleeNpcStanceAI.AddSnapshot(ref hash, s.closeThreat);
            MeleeNpcStanceAI.AddSnapshot(ref hash, s.distance); MeleeNpcStanceAI.AddSnapshot(ref hash, s.moving);
            MeleeNpcStanceAI.AddSnapshot(ref hash, s.weaponMass); MeleeNpcStanceAI.AddSnapshot(ref hash, s.armorMass);
            MeleeNpcStanceAI.AddSnapshot(ref hash, s.enemyArmor); MeleeNpcStanceAI.AddSnapshot(ref hash, s.health);
            MeleeNpcStanceAI.AddSnapshot(ref hash, s.stamina); MeleeNpcStanceAI.AddSnapshot(ref hash, s.skill);
            if (!MeleeNpcStanceAI.SnapshotChanged(state, hash.ToHashCode())) return;
            var best = current;
            float currentScore = current == null ? -1f : Score(current, s);
            float bestScore = currentScore;
            foreach (var candidate in DefDatabase<RangedStanceDef>.AllDefsListForReading)
            {
                if (!registry.IsUnlocked(pawn, candidate)) continue;
                float score = Score(candidate, s);
                if (score > bestScore) { bestScore = score; best = candidate; }
            }
            if (best != null && (current == null || (best != current &&
                bestScore > currentScore + Setting("AI.SwitchAdvantageThreshold", 0.15f))))
                registry.TrySetStance(pawn, best, out _);
        }

        private static Snapshot Capture(Pawn pawn)
        {
            int enemies = 0, allies = 0, closeMelee = 0, inspected = 0;
            float enemyArmor = 0f;
            var map = pawn.Map;
            float radius = Mathf.Max(2f, Setting("AI.CombatRadius", 8f));
            int limit = Mathf.Max(4, Mathf.RoundToInt(Setting("AI.MaximumNearbyPawns", 24f)));
            float near = Mathf.Max(1f, Setting("AI.Range.CloseThreatDistance", 5f));
            foreach (var cell in GenRadial.RadialCellsAround(pawn.Position, radius, true))
            {
                if (!cell.InBounds(map)) continue;
                List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
                foreach (var thing in things)
                {
                    if (!(thing is Pawn other) || other == pawn || other.Dead || other.Downed ||
                        other.Faction == null || pawn.Faction == null) continue;
                    bool hostile = pawn.Faction.HostileTo(other.Faction);
                    if (!hostile && other.Faction != pawn.Faction && pawn.Faction.RelationKindWith(other.Faction) != FactionRelationKind.Ally) continue;
                    inspected++;
                    if (hostile)
                    {
                        enemies++;
                        if (other.equipment?.Primary?.def?.IsRangedWeapon != true &&
                            pawn.Position.DistanceTo(other.Position) <= near) closeMelee++;
                        enemyArmor += MeleeNpcStanceAI.GetArmorProtection(other);
                    }
                    else if (other.Faction == pawn.Faction ||
                        pawn.Faction.RelationKindWith(other.Faction) == FactionRelationKind.Ally) allies++;
                    if (inspected >= limit) break;
                }
                if (inspected >= limit) break;
            }
            Thing target = pawn.mindState?.enemyTarget;
            if (target == null || !target.Spawned || target.Map != map)
                target = pawn.CurJob?.targetA.Thing;
            float distRef = Mathf.Max(1f, Setting("AI.Range.DistanceReference", 20f));
            float dist = target != null && target.Spawned && target.Map == map
                ? pawn.Position.DistanceTo(target.Position) : distRef * Setting("AI.Range.UnknownDistanceFraction", 0.5f);
            float armorRef = Mathf.Max(0.1f, Setting("Stance.Skirmish.HeavyArmorMassThreshold", 10f));
            float weaponRef = Mathf.Max(0.1f, Setting("AI.Range.WeaponMassReference", 3f));
            return new Snapshot
            {
                pressure = Mathf.Clamp01(enemies / ((allies + 1f) * Mathf.Max(1f, Setting("AI.Range.PressureReference", 3f)))),
                closeThreat = Mathf.Clamp01(closeMelee / Mathf.Max(1f, Setting("AI.Range.CloseThreatCount", 2f))),
                distance = Mathf.Clamp01(dist / distRef),
                moving = pawn.pather?.Moving == true ? 1f : 0f,
                weaponMass = Mathf.Clamp01((pawn.equipment?.Primary?.GetStatValue(StatDefOf.Mass) ?? 0f) / weaponRef),
                armorMass = Mathf.Clamp01(MeleeNpcStanceAI.GetArmorMass(pawn) / armorRef),
                enemyArmor = Mathf.Clamp01(enemyArmor / Mathf.Max(1, enemies) / Mathf.Max(0.01f, Setting("AI.ArmorProtectionReference", 10f))),
                health = Mathf.Clamp01(pawn.health?.summaryHealth.SummaryHealthPercent ?? 1f),
                stamina = Mathf.Clamp01(CombatStamina.Read(pawn) / CombatStamina.Maximum),
                skill = Mathf.Clamp01((pawn.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0) / 20f)
            };
        }

        private static float Score(RangedStanceDef def, Snapshot s)
        {
            float local, weapon, armor, health, skill, distance, mobility;
            float threat = Mathf.Max(s.pressure, s.closeThreat);
            float mobile = Mathf.Lerp(1f - s.armorMass, 1f - s.weaponMass, Setting("AI.Range.MobilityWeaponMix", 0.5f));
            switch (def.defName)
            {
                case "MSC_Range_Precision":
                    local = 1f - threat; weapon = s.weaponMass; armor = s.enemyArmor;
                    health = s.health; skill = s.skill; distance = s.distance; mobility = 1f - s.moving;
                    break;
                case "MSC_Range_Rapid":
                    local = threat; weapon = 1f - s.weaponMass; armor = 1f - s.enemyArmor;
                    health = s.health; skill = 1f - s.skill; distance = 1f - s.distance; mobility = 1f - s.moving;
                    break;
                case "MSC_Range_Skirmish":
                    local = threat; weapon = 1f - s.weaponMass; armor = 1f - s.armorMass;
                    health = s.health; skill = s.skill; distance = 1f - s.distance;
                    mobility = Mathf.Max(s.moving, s.closeThreat) * mobile;
                    break;
                case "MSC_Range_Steady":
                    local = 1f - s.closeThreat; weapon = s.weaponMass; armor = s.armorMass;
                    health = 1f - s.health; skill = s.skill; distance = s.distance; mobility = 1f - s.moving;
                    break;
                case "MSC_Range_Master":
                    local = 1f - s.closeThreat * Setting("AI.Range.MasterThreatFactor", 0.5f); weapon = s.skill; armor = s.enemyArmor;
                    health = s.health; skill = s.skill; distance = 1f; mobility = 1f - s.moving;
                    break;
                default: return 0f;
            }
            float multiplier = CombatStandsRangedMod.CurrentSettings?.GetMultiplier(def) ?? def.defaultStaminaCostMultiplier;
            float stamina = 1f - Mathf.Clamp01((1f - s.stamina) * multiplier);
            float sum = 0f, total = 0f;
            void Add(string key, float value)
            {
                float w = Mathf.Max(0f, Setting(key, 1f));
                sum += Mathf.Clamp01(value) * w; total += w;
            }
            Add("AI.Weight.LocalNumbers", local);
            Add("AI.Weight.WeaponMatch", weapon);
            Add("AI.Weight.Armor", armor);
            Add("AI.Weight.Health", health);
            Add("AI.Weight.Fatigue", stamina);
            Add("AI.Range.Weight.ShootingSkill", skill);
            Add("AI.Range.Weight.Distance", distance);
            Add("AI.Range.Weight.Mobility", mobility);
            return total > 0f ? sum / total : 0f;
        }

        private static float Setting(string key, float fallback) => MeleeMod.Settings?.GetValue(key) ?? fallback;
    }
}
