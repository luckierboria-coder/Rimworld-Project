using UnityEngine;
using Verse;

namespace MSC.Core
{
    internal static class StanceUI
    {
        // Original game fallback until approved final icon assets are available.
        private static Texture2D fallback;
        private static bool loaded;
        public static Texture2D Icon
        {
            get
            {
                if (!loaded) { loaded = true; fallback = ContentFinder<Texture2D>.Get("UI/Commands/Attack", false); }
                return fallback;
            }
        }
        public static string StaminaText(float stamina, float maximum)
            => "MSC_UI_Stamina".Translate() + ": " + stamina.ToString("0.0") + " / " + maximum.ToString("0.0");
        public static string Description(string key, float stamina, float maximum, bool active)
            => (string)(key + "_Desc").Translate() + "\n\n" + StaminaText(stamina, maximum) +
                "\n" + (active ? "MSC_UI_Deactivate".Translate() : "MSC_UI_Activate".Translate());
    }
}
