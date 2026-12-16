using Verse;

namespace MSC.Melee
{
    public sealed class MeleeWeaponMasteryRecord : IExposable
    {
        public MeleeWeaponCategory category;
        public int level = 1;
        public float experience;

        public MeleeWeaponMasteryRecord()
        {
        }

        public MeleeWeaponMasteryRecord(MeleeWeaponCategory category)
        {
            this.category = category;
            level = 1;
            experience = 0f;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref category, "category", MeleeWeaponCategory.Other);
            Scribe_Values.Look(ref level, "level", 1);
            Scribe_Values.Look(ref experience, "experience", 0f);
        }
    }
}
