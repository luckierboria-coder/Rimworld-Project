using UnityEngine;
using Verse;

namespace MSC.Melee
{
    public sealed class MeleeMod : Mod
    {
        public static MeleeSettings Settings { get; private set; }

        public MeleeMod(ModContentPack content) : base(content)
        {
            MeleeSettingsCatalog.EnsureRegistered();
            Settings = GetSettings<MeleeSettings>();
            MeleeBootstrap.Initialize();
        }

        public override string SettingsCategory()
        {
            return "MSC: Melee";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings?.DoWindowContents(inRect);
        }
    }
}
