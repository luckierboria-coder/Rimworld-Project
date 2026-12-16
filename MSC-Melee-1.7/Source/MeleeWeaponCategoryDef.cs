using System.Collections.Generic;
using Verse;

namespace MSC.Melee
{
    public sealed class MeleeWeaponCategoryDef : Def
    {
        public MeleeWeaponCategory category;
        public List<string> weaponDefNames = new List<string>();
        public List<string> parryCapableWeaponDefNames = new List<string>();
    }
}
