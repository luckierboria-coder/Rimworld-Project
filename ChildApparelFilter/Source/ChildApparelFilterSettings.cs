using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ChildApparelFilter
{
    public class ChildApparelFilterSettings : ModSettings
    {
        public bool enabled = true;
        public bool onlyColonists = false;
        public bool autoStrip = true;
        public ThingFilter allowedApparel;

        private static FieldInfo overrideRootDefField;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref onlyColonists, "onlyColonists", false);
            Scribe_Values.Look(ref autoStrip, "autoStrip", true);
            Scribe_Deep.Look(ref allowedApparel, "allowedApparel");
            EnsureFilterInitialized();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                try { allowedApparel.ResolveReferences(); } catch { }
            }
        }

        public void EnsureFilterInitialized()
        {
            if (allowedApparel == null)
            {
                allowedApparel = new ThingFilter();
                allowedApparel.SetAllowAll(null, true);
            }
            ApplyApparelScope();
        }

        public void ResetToAllowAll()
        {
            EnsureFilterInitialized();
            allowedApparel.SetAllowAll(null, true);
            ApplyApparelScope();
        }

        private void ApplyApparelScope()
        {
            try
            {
                if (overrideRootDefField == null)
                {
                    overrideRootDefField = AccessTools.Field(typeof(ThingFilter), "overrideRootDef");
                }
                if (overrideRootDefField != null)
                {
                    overrideRootDefField.SetValue(allowedApparel, ThingCategoryDefOf.Apparel);
                }
                allowedApparel.DisplayRootCategory = ThingCategoryDefOf.Apparel.treeNode;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[ChildApparelFilter] Failed to apply apparel root scope: " + ex.Message, 918273645);
            }
        }
    }
}
