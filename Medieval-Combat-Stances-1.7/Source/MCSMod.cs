using UnityEngine;
using Verse;

namespace MedievalCombatStances
{
    public sealed class MCSMod : Mod
    {
        public static MCSSettings Settings { get; private set; }

        public MCSMod(ModContentPack content) : base(content)
        {
            MCSSettingsCatalog.EnsureRegistered();
            Settings = GetSettings<MCSSettings>();
            MCSBootstrap.Initialize();
        }

        public override string SettingsCategory()
        {
            return "Medieval Combat Stances";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings?.DoWindowContents(inRect);
        }
    }
}
