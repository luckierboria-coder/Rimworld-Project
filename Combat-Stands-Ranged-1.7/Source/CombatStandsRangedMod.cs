using UnityEngine;
using Verse;

namespace Allen.CombatStandsRanged
{
    public sealed class CombatStandsRangedMod : Mod
    {
        private static CombatStandsRangedMod instance;

        public static CombatStandsRangedSettings CurrentSettings =>
            instance?.GetSettings<CombatStandsRangedSettings>();

        public CombatStandsRangedMod(ModContentPack content) : base(content)
        {
            instance = this;
            GetSettings<CombatStandsRangedSettings>();
            Log.Message("[Combat Stands: Ranged] M0 framework loaded.");
        }

        public override string SettingsCategory()
        {
            return "Combat Stands: Ranged";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            CurrentSettings?.DoSettingsWindowContents(inRect);
        }
    }
}
