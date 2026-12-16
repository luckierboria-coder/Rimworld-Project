using UnityEngine;
using Verse;
using RimWorld;

namespace MSC.Melee
{
    public static class MeleeWeaponMastery
    {
        public static void RecordHit(Pawn pawn, Thing weaponOverride = null)
        {
            AddExperience(pawn, CategoryForEvent(pawn, weaponOverride), Setting("Mastery.XP.Hit", 10f));
        }

        public static void RecordMiss(Pawn pawn)
        {
            AddExperience(pawn, MeleeWeaponClassifier.GetCategoryForPawn(pawn), Setting("Mastery.XP.Miss", 2f));
        }

        public static void RecordParry(Pawn defender, Thing parryThing)
        {
            MeleeWeaponCategory category = parryThing == null
                ? MeleeWeaponClassifier.GetCategoryForPawn(defender)
                : MeleeWeaponClassifier.GetCategoryForThing(parryThing);

            AddExperience(defender, category, Setting("Mastery.XP.Parry", 1f));
        }

        public static void InitializeGeneratedPawn(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                return;

            MeleeGameComponent component = MeleeGameComponent.Instance;
            if (component == null)
                return;

            PawnMeleeState state = component.GetState(pawn, true);
            if (state.HasMasteryData)
                return;

            MeleeWeaponCategory primaryCategory = MeleeWeaponClassifier.GetCategoryForPawn(pawn);
            int meleeSkill = pawn.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0;

            float skillScale = Setting("Mastery.Spawn.MeleeSkillScale", 0.40f);
            int randomSpread = Mathf.Max(0, Mathf.RoundToInt(Setting("Mastery.Spawn.RandomSpread", 1f)));
            int maximumStartingLevel = Mathf.Clamp(
                Mathf.RoundToInt(Setting("Mastery.Spawn.MaximumStartingLevel", 8f)), 1, 10);

            int skillBasedLevel = 1 + Mathf.RoundToInt(meleeSkill * skillScale);
            int randomOffset = randomSpread > 0 ? Rand.RangeInclusive(-randomSpread, randomSpread) : 0;
            int startingLevel = Mathf.Clamp(skillBasedLevel + randomOffset, 1, maximumStartingLevel);

            state.SetMasteryLevel(primaryCategory, startingLevel);
        }

        public static string GetMasteryProgressText(Pawn pawn, MeleeWeaponCategory category)
        {
            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(pawn);
            int level = state?.GetMasteryLevel(category) ?? 1;
            int maximum = Mathf.Clamp(Mathf.RoundToInt(Setting("Mastery.MaximumLevel", 10f)), 1, 10);
            if (level >= maximum)
                return "Lv." + level + " MAX";

            float xp = state?.GetMasteryExperience(category) ?? 0f;
            float required = Mathf.Max(1f, Setting("Mastery.XP.BaseNextLevel", 100f)) *
                Mathf.Pow(Mathf.Max(1f, Setting("Mastery.XP.GrowthFactor", 1.5f)), level - 1);
            return "Lv." + level + " " + xp.ToString("0") + "/" + required.ToString("0");
        }

        public static MeleeWeaponCategory GetCurrentCategory(Pawn pawn)
        {
            return MeleeWeaponClassifier.GetCategoryForPawn(pawn);
        }

        public static int GetCurrentLevel(Pawn pawn)
        {
            if (pawn == null)
                return 1;

            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(pawn);
            return state?.GetMasteryLevel(GetCurrentCategory(pawn)) ?? 1;
        }

        public static float GetWeaponFitCoefficient(Pawn pawn, MeleeStance stance)
        {
            if (pawn == null || stance == MeleeStance.None)
                return 1f;

            MeleeWeaponCategory category = GetCurrentCategory(pawn);
            string key = "WeaponFit." + category + "." + stance;
            float fit = Mathf.Max(0f, Setting(key, 1f));

            if (stance == MeleeStance.Skirmish)
            {
                ThingWithComps weapon = pawn.equipment?.Primary;
                if (weapon != null && weapon.def != null && weapon.def.IsMeleeWeapon)
                {
                    float weaponMass = weapon.GetStatValue(StatDefOf.Mass);
                    float threshold = Setting("Stance.Skirmish.HeavyWeaponMassThreshold", 3f);
                    if (weaponMass >= threshold)
                        fit *= Setting("Stance.Skirmish.HeavyWeaponFactor", 0.80f);
                }

                if (pawn.apparel?.WornApparel != null)
                {
                    float apparelMass = 0f;
                    foreach (Apparel apparel in pawn.apparel.WornApparel)
                    {
                        bool isArmor = apparel.GetStatValue(StatDefOf.ArmorRating_Sharp) > 0f ||
                            apparel.GetStatValue(StatDefOf.ArmorRating_Blunt) > 0f ||
                            apparel.GetStatValue(StatDefOf.ArmorRating_Heat) > 0f;
                        if (isArmor)
                            apparelMass += apparel.GetStatValue(StatDefOf.Mass);
                    }

                    float armorThreshold = Setting("Stance.Skirmish.HeavyArmorMassThreshold", 10f);
                    if (apparelMass >= armorThreshold)
                        fit *= Setting("Stance.Skirmish.HeavyArmorFactor", 0.80f);
                }
            }

            return Mathf.Max(0f, fit);
        }

        private static MeleeWeaponCategory CategoryForEvent(Pawn pawn, Thing weaponOverride)
        {
            return weaponOverride == null
                ? MeleeWeaponClassifier.GetCategoryForPawn(pawn)
                : MeleeWeaponClassifier.GetCategoryForThing(weaponOverride);
        }

        private static void AddExperience(Pawn pawn, MeleeWeaponCategory category, float amount)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike || amount <= 0f)
                return;

            MeleeGameComponent.Instance?.GetState(pawn, true)?.AddMasteryExperience(category, amount);
        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
