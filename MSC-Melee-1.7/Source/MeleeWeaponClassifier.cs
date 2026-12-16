using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MSC.Melee
{
    public static class MeleeWeaponClassifier
    {
        private static readonly Dictionary<string, MeleeWeaponCategory> categoryByDefName =
            new Dictionary<string, MeleeWeaponCategory>();
        private static readonly HashSet<string> parryCapableDefNames = new HashSet<string>();
        private static bool scheduled;
        private static bool ready;

        public static bool Ready => ready;

        public static void Schedule()
        {
            if (scheduled)
                return;

            scheduled = true;
            LongEventHandler.ExecuteWhenFinished(RegisterMappings);
        }

        private static void RegisterMappings()
        {
            categoryByDefName.Clear();
            parryCapableDefNames.Clear();

            foreach (MeleeWeaponCategoryDef categoryDef in DefDatabase<MeleeWeaponCategoryDef>.AllDefsListForReading)
            {
                if (categoryDef.weaponDefNames != null)
                {
                    foreach (string defName in categoryDef.weaponDefNames)
                    {
                        if (string.IsNullOrEmpty(defName))
                            continue;

                        if (categoryByDefName.TryGetValue(defName, out MeleeWeaponCategory existing) &&
                            existing != categoryDef.category)
                        {
                            Log.Warning("[MSC: Melee] Conflicting weapon category mapping for " + defName +
                                "; keeping " + existing + " and ignoring " + categoryDef.category + ".");
                            continue;
                        }

                        categoryByDefName[defName] = categoryDef.category;
                    }
                }

                if (categoryDef.parryCapableWeaponDefNames != null)
                {
                    foreach (string defName in categoryDef.parryCapableWeaponDefNames)
                    {
                        if (!string.IsNullOrEmpty(defName))
                            parryCapableDefNames.Add(defName);
                    }
                }
            }

            ready = true;
            Log.Message("[MSC: Melee] Registered " + categoryByDefName.Count +
                " weapon DefName mappings and " + parryCapableDefNames.Count + " parry-capable weapons.");
        }

        public static MeleeWeaponCategory GetCategory(ThingDef weaponDef)
        {
            if (weaponDef == null)
                return MeleeWeaponCategory.Unarmed;

            if (categoryByDefName.TryGetValue(weaponDef.defName, out MeleeWeaponCategory category))
                return category;

            return weaponDef.IsMeleeWeapon ? MeleeWeaponCategory.Other : MeleeWeaponCategory.Unarmed;
        }

        public static MeleeWeaponCategory GetCategoryForPawn(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                return MeleeWeaponCategory.Unarmed;

            ThingWithComps primary = pawn.equipment?.Primary;
            if (primary == null || primary.def == null)
                return MeleeWeaponCategory.Unarmed;

            // Explicit DefName mappings take precedence, including hybrid/thrown weapons
            // whose Def may not set IsMeleeWeapon despite also having a melee role.
            return GetCategory(primary.def);
        }

        public static MeleeWeaponCategory GetCategoryForThing(Thing thing)
        {
            if (thing == null || thing is Pawn)
                return MeleeWeaponCategory.Unarmed;

            if (thing.def != null && categoryByDefName.TryGetValue(thing.def.defName, out MeleeWeaponCategory mapped))
                return mapped;

            if (thing.def != null && thing.def.IsMeleeWeapon)
                return MeleeWeaponCategory.Other;

            // CE may use an apparel shield as the parry object.
            if (thing is Apparel)
                return MeleeWeaponCategory.Other;

            return MeleeWeaponCategory.Other;
        }

        public static bool IsParryCapable(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                return false;

            ThingWithComps primary = pawn.equipment?.Primary;
            if (primary == null || primary.def == null)
                return true; // Unarmed parrying uses the Unarmed mastery category.

            if (parryCapableDefNames.Contains(primary.def.defName))
                return true;

            return !primary.def.IsMeleeWeapon; // A ranged primary leaves the Pawn using unarmed parries.
        }
    }
}
