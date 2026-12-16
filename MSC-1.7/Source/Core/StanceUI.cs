using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MSC.Core
{
    internal static class StanceUI
    {
        // Reuse loaded vanilla/CE/MO textures; never redistribute artwork.
        // Resolve lazily after Def initialization, once per stance, not per Pawn.
        private static readonly Dictionary<string, Texture2D> icons = new();
        private static Texture2D Texture(string path) => ContentFinder<Texture2D>.Get(path, false);
        private static Texture2D DefIcon(string name)
        {
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
            var icon = def?.uiIcon;
            return icon != null && icon != BaseContent.BadTex ? icon : null;
        }
        public static Texture2D IconFor(string key)
        {
            if (icons.TryGetValue(key, out var icon)) return icon;
            icon = key switch
            {
                "MSC_Melee_Guard" => DefIcon("DankPyon_ShieldHeater") ?? Texture("Things/Apparel/Shield/CE_Shield"),
                "MSC_Melee_Offense" => Texture("UI/Commands/AttackMelee") ?? Texture("UI/Icons/melee"),
                "MSC_Melee_Skirmish" => Texture("UI/Icons/move"),
                "MSC_Melee_Counter" => DefIcon("DankPyon_MeleeWeapon_FencingSword") ?? Texture("UI/Icons/melee"),
                "MSC_Melee_Master" => Texture("UI/Icons/PassionMajor"),
                "MSC_Range_Precision" => Texture("UI/Buttons/AimedShot"),
                "MSC_Range_Rapid" => Texture("UI/Buttons/Snapshot"),
                "MSC_Range_Skirmish" => Texture("UI/Icons/move"),
                "MSC_Range_Steady" => DefIcon("DankPyon_CrossbowHeavy") ?? Texture("UI/Buttons/AimedShotSingle"),
                "MSC_Range_Master" => Texture("UI/Icons/PassionMajor"),
                _ => null
            };
            // CE/MO assets may change across versions or be absent. Use the
            // original attack icon, then the engine's non-null missing texture.
            if (icon == null || icon == BaseContent.BadTex)
                icon = Texture(key.StartsWith("MSC_Melee_", System.StringComparison.Ordinal)
                    ? "UI/Commands/AttackMelee" : "UI/Commands/Attack") ?? BaseContent.BadTex;
            icons[key] = icon;
            return icon;
        }
        public static string StaminaText(float stamina, float maximum)
            => "MSC_UI_Stamina".Translate() + ": " + stamina.ToString("0.0") + " / " + maximum.ToString("0.0");
        public static string Description(string key, float stamina, float maximum, bool active)
            => (string)(key + "_Desc").Translate() + "\n\n" + StaminaText(stamina, maximum) +
                "\n" + (active ? "MSC_UI_Deactivate".Translate() : "MSC_UI_Activate".Translate());
    }
}
