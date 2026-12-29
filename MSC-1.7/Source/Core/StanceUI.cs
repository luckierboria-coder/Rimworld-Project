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
        private static Texture2D Texture(string path)
        {
            var tex = ContentFinder<Texture2D>.Get(path, false);
            return tex == BaseContent.BadTex ? null : tex;
        }
        private static Texture2D DefIcon(string name)
        {
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
            var icon = def?.uiIcon;
            return icon != null && icon != BaseContent.BadTex ? icon : null;
        }
        public static Texture2D IconFor(string key)
        {
            if (icons.TryGetValue(key, out var icon)) return icon;
            // CE texture paths audited against bc750382. MO weapon DefNames
            // are taken from our existing compatibility mapping.
            icon = key switch
            {
                "MSC_Melee_Guard" => Texture("Things/Apparel/Shield/CE_Shield"),
                "MSC_Melee_Offense" => Texture("UI/Icons/melee") ?? DefIcon("DankPyon_MeleeWeapon_Greatsword"),
                "MSC_Melee_Skirmish" => Texture("UI/Icons/move"),
                "MSC_Melee_Counter" => DefIcon("DankPyon_MeleeWeapon_FencingSword") ?? DefIcon("MeleeWeapon_Knife"),
                "MSC_Melee_Master" => DefIcon("DankPyon_MeleeWeapon_NobleSword") ?? DefIcon("MeleeWeapon_LongSword"),
                "MSC_Range_Precision" => Texture("UI/Buttons/AimedShot"),
                "MSC_Range_Rapid" => Texture("UI/Buttons/Snapshot"),
                "MSC_Range_Skirmish" => Texture("UI/Buttons/SnapshotBurst") ?? Texture("UI/Icons/arrowUp"),
                "MSC_Range_Steady" => Texture("UI/Buttons/open_bipod") ?? Texture("Things/Mote/Mote_HunkerDownIcon"),
                "MSC_Range_Master" => Texture("UI/Icons/ranged") ?? Texture("UI/Buttons/AimedShotBurst"),
                _ => null
            };
            if (icon == null)
                icon = Texture(key.StartsWith("MSC_Melee_", System.StringComparison.Ordinal)
                    ? "UI/Icons/melee" : "UI/Icons/ranged") ?? BaseContent.BadTex;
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
