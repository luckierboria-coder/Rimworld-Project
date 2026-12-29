using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;
using MSC.Core;
using RimWorld;

namespace MSC.Melee
{
    internal static class MeleeNpcStanceAI
    {
        private static StatDef ceArmor;
        private static bool armorResolved;
        private static int cachedRevision = -1, cachedInterval = 30;
        private static float cachedSnapshotStep = 0.025f;
        private struct CombatSnapshot
        {
            public float threat;
            public float multiEnemy;
            public float enemyMeleeRatio;
            public float enemyHeavyRatio;
            public float enemyArmorFactor;
            public float ownHeavyWeapon;
            public float ownHeavyArmor;
            public float health;
            public float fatigue;
            public float meleeSkill;
        }

        public static void OnPawnTick(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null ||
                pawn.RaceProps == null || !pawn.RaceProps.Humanlike ||
                Find.TickManager == null)
                return;

            int tick = Find.TickManager.TicksGame;
            if (cachedRevision != MeleeSettings.Revision)
            {
                cachedRevision = MeleeSettings.Revision;
                cachedInterval = Mathf.Max(1, Mathf.RoundToInt(Setting("AI.EvaluationIntervalTicks", 30f)));
                cachedSnapshotStep = Mathf.Max(0.001f, Setting("AI.SnapshotStep", 0.025f));
            }
            int interval = cachedInterval;
            if ((tick + pawn.thingIDNumber) % interval != 0)
                return;

            // Reconstruct transient markers outside Pawn.Tick (including after loading).
            if (CombatStamina.HasRawStance(pawn)) StanceHealthMarker.Queue(pawn);

            // Reuse existing staggered scheduler for depleted player and NPC pools.
            // Combat events mark themselves even if the native AI has no enemy target.
            bool hasRecoveryRecord = CombatStamina.HasRecoveryRecord(pawn);
            if (pawn.Faction == Faction.OfPlayer)
            {
                if (hasRecoveryRecord && IsInCombat(pawn)) CombatStamina.MarkCombat(pawn, interval);
                else if (hasRecoveryRecord) CombatStamina.Read(pawn);
                return;
            }
            bool inCombat = IsInCombat(pawn);
            if (hasRecoveryRecord)
            {
                if (inCombat) CombatStamina.MarkCombat(pawn, interval);
                else CombatStamina.Read(pawn);
            }

            MeleeGameComponent component = MeleeGameComponent.Instance;
            if (component == null)
                return;

            PawnMeleeState state = component.GetState(pawn);
            if (MeleeMod.Settings == null || !MeleeMod.Settings.EnableNpcAutoStance)
            {
                CancelCurrentStance(component, state);
                global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?.ClearStance(pawn);
                return;
            }

            if (!inCombat)
            {
                CancelCurrentStance(component, state);
                global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?.ClearStance(pawn);
                return;
            }

            state ??= component.GetState(pawn, true);
            if (state == null) return;
            var range = global::MSC.Range.GameComponent_RangedStanceRegistry.Instance;
            bool hasStance = state.stance != MeleeStance.None || range?.GetActiveStance(pawn) != null;
            float remaining = CombatStamina.Read(pawn);
            float maximum = CombatStamina.Maximum;
            float reserve = StaminaMath.ReserveThreshold(maximum, CombatStamina.AttackMinimum, Setting("AI.ReserveFraction", 0.35f));
            float resume = StaminaMath.ResumeThreshold(maximum, reserve, Setting("AI.ResumeGapFraction", 0.15f), CombatStamina.ActivationMinimum);
            if (StaminaMath.ShouldConserve(hasStance, remaining, reserve, resume))
            {
                CancelCurrentStance(component, state);
                range?.ClearStance(pawn);
                state.aiHasSnapshot = false;
                return;
            }

            if (pawn.equipment?.Primary?.def?.IsRangedWeapon == true &&
                pawn.CurJob?.def != JobDefOf.AttackMelee)
            {
                if (state.stance != MeleeStance.None) CancelCurrentStance(component, state);
                global::MSC.Range.RangedNpcStanceAI.Evaluate(pawn, state);
                return;
            }
            global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?.ClearStance(pawn);
            if (!CombatStamina.CanActivate(pawn)) return;

            Evaluate(component, pawn, state);
        }

        public static bool IsInCombat(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null)
                return false;

            if (pawn.InAggroMentalState)
                return true;

            if (Find.TickManager == null)
                return false;

            int tick = Find.TickManager.TicksGame;
            int memory = Mathf.Max(0, Mathf.RoundToInt(Setting("AI.CombatMemoryTicks", 180f)));
            Thing enemy = pawn.mindState?.enemyTarget;
            if (enemy != null && enemy.Spawned && enemy.Map == pawn.Map &&
                tick - pawn.mindState.lastEngageTargetTick <= memory)
                return true;

            Job job = pawn.CurJob;
            return job != null &&
                (job.def == JobDefOf.AttackMelee || job.def == JobDefOf.AttackStatic);
        }

        private static void Evaluate(MeleeGameComponent component, Pawn pawn, PawnMeleeState state)
        {
            CombatSnapshot snapshot = CaptureSnapshot(pawn, state);
            var hash = BeginSnapshot(pawn, false);
            AddSnapshot(ref hash, snapshot.threat); AddSnapshot(ref hash, snapshot.multiEnemy);
            AddSnapshot(ref hash, snapshot.enemyMeleeRatio); AddSnapshot(ref hash, snapshot.enemyHeavyRatio);
            AddSnapshot(ref hash, snapshot.enemyArmorFactor); AddSnapshot(ref hash, snapshot.ownHeavyWeapon);
            AddSnapshot(ref hash, snapshot.ownHeavyArmor); AddSnapshot(ref hash, snapshot.health);
            AddSnapshot(ref hash, snapshot.fatigue); AddSnapshot(ref hash, snapshot.meleeSkill);
            if (!SnapshotChanged(state, hash.ToHashCode())) return;
            MeleeStance current = state.stance;
            float currentScore = current == MeleeStance.None ? -1f : Score(pawn, current, snapshot);
            MeleeStance best = current;
            float bestScore = currentScore;

            for (int i = (int)MeleeStance.Guard; i <= (int)MeleeStance.Master; i++)
            {
                MeleeStance candidate = (MeleeStance)i;
                if (!MeleeStanceController.IsUnlocked(pawn, candidate))
                    continue;

                float score = Score(pawn, candidate, snapshot);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            if (best == MeleeStance.None)
                return;

            float advantage = Setting("AI.SwitchAdvantageThreshold", 0.15f);
            if (current == MeleeStance.None || (best != current && bestScore > currentScore + advantage))
            {
                state.stance = best;
                component.NotifyStateChanged(state);
            }
        }

        private static CombatSnapshot CaptureSnapshot(Pawn pawn, PawnMeleeState state)
        {
            int allies = 0;
            int enemies = 0;
            int enemyMelee = 0;
            int enemyHeavy = 0;
            int inspectedPawns = 0;
            float enemyArmorMass = 0f;

            Map map = pawn.Map;
            float radius = Mathf.Max(2f, Setting("AI.CombatRadius", 8f));
            int maxNearby = Mathf.Max(4, Mathf.RoundToInt(Setting("AI.MaximumNearbyPawns", 24f)));
            float heavyWeaponThreshold = Mathf.Max(0.1f, Setting("Stance.Skirmish.HeavyWeaponMassThreshold", 3f));

            foreach (IntVec3 cell in GenRadial.RadialCellsAround(pawn.Position, radius, true))
            {
                if (!cell.InBounds(map))
                    continue;

                List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
                for (int i = 0; i < things.Count; i++)
                {
                    Pawn other = things[i] as Pawn;
                    if (other == null || other == pawn || other.Dead || other.Downed ||
                        other.RaceProps == null || !other.RaceProps.Humanlike ||
                        other.Faction == null || pawn.Faction == null)
                        continue;

                    bool hostile = pawn.Faction.HostileTo(other.Faction);
                    if (!hostile && other.Faction != pawn.Faction && pawn.Faction.RelationKindWith(other.Faction) != FactionRelationKind.Ally) continue;
                    inspectedPawns++;
                    if (hostile)
                    {
                        enemies++;
                        ThingWithComps weapon = other.equipment?.Primary;
                        bool hasMeleeWeapon = weapon == null || weapon.def == null || weapon.def.IsMeleeWeapon;
                        if (hasMeleeWeapon)
                            enemyMelee++;

                        if (weapon != null && weapon.def != null && weapon.def.IsMeleeWeapon &&
                            weapon.GetStatValue(StatDefOf.Mass) >= heavyWeaponThreshold)
                            enemyHeavy++;

                        enemyArmorMass += GetArmorProtection(other);
                    }
                    else if (other.Faction == pawn.Faction || pawn.Faction.RelationKindWith(other.Faction) == FactionRelationKind.Ally)
                        allies++;

                    if (inspectedPawns >= maxNearby)
                        break;
                }

                if (inspectedPawns >= maxNearby)
                    break;
            }

            float enemyDenominator = Mathf.Max(1, enemies);
            float ownWeaponMass = GetWeaponMass(pawn);
            float ownArmorMass = GetArmorMass(pawn);
            float armorThreshold = Mathf.Max(0.1f, Setting("Stance.Skirmish.HeavyArmorMassThreshold", 10f));
            float armorProtectionRef = Mathf.Max(0.01f, Setting("AI.ArmorProtectionReference", 10f));
            float maximumStamina = CombatStamina.Maximum;
            float health = pawn.health == null ? 1f : pawn.health.summaryHealth.SummaryHealthPercent;
            int meleeSkill = pawn.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0;

            return new CombatSnapshot
            {
                threat = Mathf.Clamp01((enemies / (float)(allies + 1)) / Mathf.Max(0.01f, Setting("AI.PressureReference", 3f))),
                multiEnemy = Mathf.Clamp01((enemies - 1) / Mathf.Max(0.01f, Setting("AI.GroupThreatReference", 3f))),
                enemyMeleeRatio = enemyMelee / enemyDenominator,
                enemyHeavyRatio = enemyHeavy / enemyDenominator,
                enemyArmorFactor = Mathf.Clamp01((enemyArmorMass / enemyDenominator) / armorProtectionRef),
                ownHeavyWeapon = Mathf.Clamp01(ownWeaponMass / heavyWeaponThreshold),
                ownHeavyArmor = Mathf.Clamp01(ownArmorMass / armorThreshold),
                health = Mathf.Clamp01(health),
                fatigue = Mathf.Clamp01(1f - CombatStamina.Read(pawn) / maximumStamina),
                meleeSkill = Mathf.Clamp01(meleeSkill / 20f)
            };
        }

        private static float Score(Pawn pawn, MeleeStance stance, CombatSnapshot s)
        {
            float local;
            float weapon;
            float armor;
            float health;
            float fatigueMultiplier = Mathf.Max(Setting("Fatigue.Multiplier." + stance, 1.25f), global::MSC.Range.GameComponent_RangedStanceRegistry.Instance?.GetActiveStanceCostMultiplier(pawn) ?? 1f);
            float fatigue = 1f - Mathf.Clamp01(s.fatigue * fatigueMultiplier);
            float skill;
            switch (stance)
            {
                case MeleeStance.Guard:
                    local = s.threat;
                    weapon = s.enemyMeleeRatio;
                    armor = s.enemyArmorFactor;
                    health = 1f - s.health;
                    skill = s.meleeSkill * Setting("AI.GuardSkillFactor", 0.35f);
                    break;
                case MeleeStance.Offense:
                    local = 1f - s.threat;
                    weapon = s.ownHeavyWeapon;
                    armor = 1f - s.ownHeavyArmor;
                    health = s.health;
                    skill = s.meleeSkill;
                    break;
                case MeleeStance.Skirmish:
                    local = Mathf.Lerp(s.multiEnemy, s.threat, Setting("AI.SkirmishThreatMix", 0.65f));
                    weapon = 1f - s.ownHeavyWeapon;
                    armor = 1f - s.ownHeavyArmor;
                    health = s.health;
                    skill = s.meleeSkill;
                    break;
                case MeleeStance.Counter:
                    local = s.threat;
                    weapon = Mathf.Lerp(s.enemyHeavyRatio, s.enemyMeleeRatio, Setting("AI.CounterWeaponMix", 0.6f));
                    armor = s.enemyArmorFactor;
                    health = 1f - s.health;
                    skill = s.meleeSkill * Setting("AI.CounterSkillFactor", 0.7f);
                    break;
                case MeleeStance.Master:
                    local = 1f - s.threat * Setting("AI.MasterThreatFactor", 0.5f);
                    weapon = s.meleeSkill;
                    armor = 1f - s.ownHeavyArmor;
                    health = s.health;
                    skill = s.meleeSkill;
                    break;
                default:
                    return 0f;
            }

            float fit = Mathf.Clamp01(MeleeWeaponMastery.GetWeaponFitCoefficient(pawn, stance) / Mathf.Max(0.01f, Setting("AI.WeaponFitReference", 2f)));
            float wLocal = Setting("AI.Weight.LocalNumbers", 1f);
            float wWeapon = Setting("AI.Weight.WeaponMatch", 1f);
            float wArmor = Setting("AI.Weight.Armor", 1f);
            float wHealth = Setting("AI.Weight.Health", 1f);
            float wFatigue = Setting("AI.Weight.Fatigue", 1f);
            float wSkill = Setting("AI.Weight.MeleeSkill", 1f);
            float wFit = Setting("AI.Weight.WeaponFit", 1f);
            float totalWeight = wLocal + wWeapon + wArmor + wHealth + wFatigue + wSkill + wFit;
            if (totalWeight <= 0.0001f)
                return 0f;

            float weighted =
                local * wLocal +
                weapon * wWeapon +
                armor * wArmor +
                health * wHealth +
                fatigue * wFatigue +
                skill * wSkill +
                fit * wFit;

            return Mathf.Clamp01(weighted / totalWeight);
        }

        private static float GetWeaponMass(Pawn pawn)
        {
            ThingWithComps weapon = pawn.equipment?.Primary;
            if (weapon == null || weapon.def == null || !weapon.def.IsMeleeWeapon)
                return 0f;
            return weapon.GetStatValue(StatDefOf.Mass);
        }

        // Dynamic snapshots: bounded sampling, only score again when relevant inputs change.
        internal static HashCode BeginSnapshot(Pawn pawn, bool ranged)
        {
            var hash = new HashCode();
            hash.Add(ranged); hash.Add(pawn.equipment?.Primary?.thingIDNumber ?? 0);
            hash.Add(pawn.mindState?.enemyTarget?.thingIDNumber ?? 0);
            hash.Add(pawn.CurJob?.targetA.Thing?.thingIDNumber ?? 0);
            hash.Add(MeleeSettings.Revision); hash.Add(global::MSC.Range.CombatStandsRangedSettings.Revision);
            return hash;
        }
        internal static void AddSnapshot(ref HashCode hash, float value)
        {
            hash.Add(Mathf.RoundToInt(value / cachedSnapshotStep));
        }
        internal static bool SnapshotChanged(PawnMeleeState state, int fingerprint)
        {
            if (state.aiHasSnapshot && state.aiSnapshot == fingerprint) return false;
            state.aiHasSnapshot = true; state.aiSnapshot = fingerprint; return true;
        }
        internal static float GetArmorProtection(Pawn pawn)
        {
            if (pawn == null) return 0f;
            if (!armorResolved)
            {
                armorResolved = true;
                ceArmor = DefDatabase<StatDef>.GetNamedSilentFail("AverageSharpArmor");
                if (ceArmor == null) Log.Warning("[MSC] CE AverageSharpArmor unavailable; AI armor protection input left neutral.");
            }
            if (ceArmor == null || pawn.apparel == null) return 0f;
            var state = MeleeGameComponent.Instance?.GetState(pawn);
            int tick = Find.TickManager?.TicksGame ?? -1;
            if (state != null && tick >= 0 && state.armorProtectionTick == tick) return state.armorProtectionCached;
            float value = Mathf.Max(0f, pawn.GetStatValue(ceArmor));
            if (state != null && tick >= 0) { state.armorProtectionTick = tick; state.armorProtectionCached = value; }
            return value;
        }

        internal static float GetArmorMass(Pawn pawn)
        {
            if (pawn?.apparel?.WornApparel == null)
                return 0f;

            // Only cache existing state; never allocate a stance record for a nearby target.
            var state = MeleeGameComponent.Instance?.GetState(pawn);
            int tick = Find.TickManager?.TicksGame ?? -1;
            if (state != null && tick >= 0 && state.armorMassTick == tick) return state.armorMassCached;
            float mass = 0f;
            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                bool isArmor =
                    apparel.GetStatValue(StatDefOf.ArmorRating_Sharp) > 0f ||
                    apparel.GetStatValue(StatDefOf.ArmorRating_Blunt) > 0f ||
                    apparel.GetStatValue(StatDefOf.ArmorRating_Heat) > 0f;
                if (isArmor)
                    mass += apparel.GetStatValue(StatDefOf.Mass);
            }
            if (state != null && tick >= 0) { state.armorMassTick = tick; state.armorMassCached = mass; }
            return mass;
        }

        private static void CancelCurrentStance(MeleeGameComponent component, PawnMeleeState state)
        {
            if (state == null) return;
            state.aiHasSnapshot = false;
            if (state.stance == MeleeStance.None) return;
            state.stance = MeleeStance.None;
            component.NotifyStateChanged(state);
        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
