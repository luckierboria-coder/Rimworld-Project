using UnityEngine;
using Verse;
using MSC.Core;

namespace MSC.Range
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
            CombatStamina.Depleted += pawn => GameComponent_RangedStanceRegistry.Instance?.ClearStance(pawn);
            Log.Message("[MSC: Range] M0 framework loaded.");
        }

        public override string SettingsCategory()
        {
            return "MSC: Range";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            CurrentSettings?.DoSettingsWindowContents(inRect);
        }
    }
}
