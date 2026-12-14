using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace WD2FogVisuals
{
    public enum VisualMode { NoFill = 0, Translucent = 1, Original = 2 }

    public sealed class FogSettings : ModSettings
    {
        public VisualMode mode = VisualMode.NoFill;
        public override void ExposeData()
        {
            Scribe_Values.Look(ref mode, "visualMode", VisualMode.NoFill);
            if (!Enum.IsDefined(typeof(VisualMode), mode)) mode = VisualMode.NoFill;
            base.ExposeData();
        }
    }

    public sealed class FogMod : Mod
    {
        internal static FogSettings Settings;
        public FogMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<FogSettings>();
        }

        public override string SettingsCategory() => "WD2 Fog Visuals / 战争迷雾显示优化";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var list = new Listing_Standard();
            list.Begin(inRect);
            list.Label("Map terrain fill / 世界地图迷雾填色");
            DrawMode(list, VisualMode.NoFill, "无填色 / No fill (default)");
            DrawMode(list, VisualMode.Translucent, "轻度半透明 / Light translucent");
            DrawMode(list, VisualMode.Original, "WD2 原版 / Original");
            list.Gap();
            list.Label("仅修改世界地图遮罩；未知据点、旅行者、侦察、情报及选择限制不变。");
            list.Label("Only changes map fill; discovery, travelers, scouting, intelligence and selection rules are unchanged.");
            list.Label("切换后如有残留图层，请重载存档。 / Reload the save if any old overlay persists.");
            list.End();
        }

        private static void DrawMode(Listing_Standard list, VisualMode mode, string label)
        {
            string prefix = Settings.mode == mode ? "[✓] " : "[  ] ";
            if (list.ButtonText(prefix + label)) Settings.mode = mode;
        }
    }

    [StaticConstructorOnStartup]
    internal static class Patches
    {
        const string Id = "allen.wd2.fogvisuals";
        const string Ns = "TSA_WorldDomination.";
        static Type incognita;
        static Type shroud;
        static FieldInfo tileMaterial;
        static bool warnedMaterial;
        static VisualMode Mode => FogMod.Settings?.mode ?? VisualMode.NoFill;

        // Keep original material properties so the mode can be reversed without restarting.
        sealed class MaterialState
        {
            public Material Material;
            public Shader OriginalShader;
            public Color OriginalColor;
            public int OriginalQueue;
            public bool Light;
        }
        static readonly ConditionalWeakTable<object, MaterialState> states = new();

        static Patches()
        {
            var harmony = new Harmony(Id);
            try
            {
                var baseLayer = AccessTools.TypeByName(Ns + "WD_WorldLayer_FowTileBase");
                incognita = AccessTools.TypeByName(Ns + "WD_WorldLayer_FowIncognita");
                shroud = AccessTools.TypeByName(Ns + "WD_WorldLayer_FowShroud");
                var blackout = AccessTools.TypeByName(Ns + "WD_WorldLayer_FowBlackout");
                if (baseLayer == null || incognita == null || shroud == null || blackout == null)
                    throw new MissingMemberException("WD2 fog draw layers not found");
                var visible = AccessTools.DeclaredPropertyGetter(baseLayer, "Visible");
                var blackoutVisible = AccessTools.DeclaredPropertyGetter(blackout, "Visible");
                var ensureMaterial = AccessTools.DeclaredMethod(baseLayer, "EnsureMaterial", Type.EmptyTypes);
                tileMaterial = AccessTools.Field(baseLayer, "tileMat");
                if (visible?.ReturnType != typeof(bool) || blackoutVisible?.ReturnType != typeof(bool))
                    throw new MissingMemberException("WD2 fog layer Visible getter missing");
                // No-fill works without material access. If the translucent path changes upstream,
                // keep the no-fill and original modes available instead of blocking the mod.
                harmony.Patch(visible, postfix: new HarmonyMethod(typeof(Patches), nameof(TileVisible)));
                harmony.Patch(blackoutVisible, postfix: new HarmonyMethod(typeof(Patches), nameof(BlackoutVisible)));
                if (ensureMaterial != null && tileMaterial != null && tileMaterial.FieldType == typeof(Material))
                    harmony.Patch(ensureMaterial, postfix: new HarmonyMethod(typeof(Patches), nameof(MaterialReady)));
                else
                {
                    tileMaterial = null;
                    Log.Warning("[WD2 Fog Visuals] Translucent material hook unavailable; no-fill and original remain supported.");
                }
                Log.Message("[WD2 Fog Visuals] Installed visual-only WD2 fog patches.");
            }
            catch (Exception ex)
            {
                harmony.UnpatchAll(Id);
                Log.Warning("[WD2 Fog Visuals] Fog draw API not compatible: " + ex.Message);
            }
        }

        static void TileVisible(object __instance, ref bool __result)
        {
            if (!IsTarget(__instance)) return;
            if (Mode == VisualMode.NoFill)
            {
                __result = false;
                return;
            }
            if (__result) ApplyMaterial(__instance);
        }

        static void BlackoutVisible(ref bool __result)
        {
            if (Mode != VisualMode.Original) __result = false;
        }

        static void MaterialReady(object __instance) => ApplyMaterial(__instance);

        static bool IsTarget(object layer) =>
            layer != null && (incognita.IsInstanceOfType(layer) || shroud.IsInstanceOfType(layer));

        static void ApplyMaterial(object layer)
        {
            if (tileMaterial == null || !IsTarget(layer)) return;
            try
            {
                var mat = tileMaterial.GetValue(layer) as Material;
                if (mat == null) return;
                bool light = Mode == VisualMode.Translucent;
                if (!states.TryGetValue(layer, out var state) || !ReferenceEquals(state.Material, mat))
                {
                    states.Remove(layer);
                    state = new MaterialState
                    {
                        Material = mat, OriginalShader = mat.shader,
                        OriginalColor = mat.color, OriginalQueue = mat.renderQueue
                    };
                    states.Add(layer, state);
                }
                if (state.Light == light) return;
                if (light)
                {
                    // Incognita uses an opaque shader in WD2. Alpha alone does not remove its black fill.
                    mat.shader = ShaderDatabase.MetaOverlay;
                    mat.color = new Color(0f, 0f, 0f, incognita.IsInstanceOfType(layer) ? 0.30f : 0.12f);
                }
                else
                {
                    mat.shader = state.OriginalShader;
                    mat.color = state.OriginalColor;
                }
                mat.renderQueue = state.OriginalQueue;
                state.Light = light;
            }
            catch (Exception ex)
            {
                if (!warnedMaterial)
                {
                    warnedMaterial = true;
                    Log.Warning("[WD2 Fog Visuals] Cannot adjust translucent material: " + ex.Message);
                }
            }
        }
    }
}
