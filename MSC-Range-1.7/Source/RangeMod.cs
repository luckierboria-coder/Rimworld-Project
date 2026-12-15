using UnityEngine;
using Verse;

namespace MSC.Range
{
    public sealed class RangeMod : Mod
    {
        public static RangeSettings Settings { get; private set; }

        public RangeMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<RangeSettings>();
            Log.Message("[MSC: Range] Mod initialized.");
        }

        public override string SettingsCategory() => "MSC: Range";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings?.DoWindowContents(inRect);
        }
    }
}
