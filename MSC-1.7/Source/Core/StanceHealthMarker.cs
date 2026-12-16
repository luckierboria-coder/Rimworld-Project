using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using MSC.Melee;
using MSC.Range;
using RimWorld;
using Verse;

namespace MSC.Core
{
    // Derived presentation only. No capacity, stat, pain or health modifiers.
    public sealed class Hediff_StanceMarker : Hediff
    {
        public override string LabelBase => StanceHealthMarker.Name(pawn);
        public override string TipStringExtra => StanceHealthMarker.Effects(pawn);
        public override bool ShouldRemove => !StanceHealthMarker.HasStance(pawn);
    }

    internal static class StanceHealthMarker
    {
        private static bool installed;
        private static HediffDef markerDef;
        private static Game pendingGame;
        private static readonly HashSet<Pawn> pending = new();
        private static readonly List<Pawn> processing = new();

        internal static void Queue(Pawn pawn)
        {
            if (!installed || SafeUninstall.Prepared || pawn == null) return;
            if (pendingGame != Current.Game) { pending.Clear(); pendingGame = Current.Game; }
            pending.Add(pawn);
        }

        internal static void Flush()
        {
            if (pendingGame != Current.Game) { pending.Clear(); pendingGame = Current.Game; }
            if (pending.Count == 0 || SafeUninstall.Prepared) return;
            processing.AddRange(pending);
            pending.Clear();
            try
            {
                foreach (var pawn in processing)
                {
                    try { Sync(pawn); }
                    catch (Exception e)
                    {
                        // A presentation-only failure must never interrupt pawn or map ticks.
                        installed = false;
                        Log.Error("[MSC] Stance health marker disabled after runtime error: " + e);
                        pending.Clear();
                        break;
                    }
                }
            }
            finally { processing.Clear(); }
        }

        internal static void ClearPending() { pending.Clear(); processing.Clear(); pendingGame = null; }
        internal static bool HasStance(Pawn pawn) => CombatStamina.Eligible(pawn) &&
            !pawn.Downed && CombatStamina.HasRawStance(pawn);

        internal static void Install(Harmony harmony)
        {
            // The transient marker must never introduce a missing Def into saves.
            var method = AccessTools.DeclaredMethod(typeof(HediffSet), nameof(HediffSet.ExposeData));
            if (method == null) { Log.Error("[MSC] Transient health marker disabled: save hook missing."); return; }
            harmony.Patch(method,
                prefix: new HarmonyMethod(typeof(StanceHealthMarker), nameof(BeforeExpose)),
                finalizer: new HarmonyMethod(typeof(StanceHealthMarker), nameof(AfterExpose)));
            installed = true;
        }

        public static void BeforeExpose(HediffSet __instance, out List<Hediff> __state)
        {
            __state = null;
            if (Scribe.mode != LoadSaveMode.Saving || __instance.hediffs == null) return;
            var source = __instance.hediffs;
            for (int i = 0; i < source.Count; i++)
            {
                if (!(source[i] is Hediff_StanceMarker)) continue;
                var filtered = new List<Hediff>(source.Count - 1);
                foreach (var h in source) if (!(h is Hediff_StanceMarker)) filtered.Add(h);
                __state = source;
                __instance.hediffs = filtered;
                return;
            }
        }

        public static Exception AfterExpose(HediffSet __instance, List<Hediff> __state, Exception __exception)
        {
            if (__state != null) __instance.hediffs = __state;
            return __exception;
        }

        internal static void Sync(Pawn pawn)
        {
            if (!installed || Scribe.mode != LoadSaveMode.Inactive || pawn?.health?.hediffSet == null) return;
            bool active = HasStance(pawn);
            var list = pawn.health.hediffSet.hediffs;
            Hediff_StanceMarker existing = null;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (!(list[i] is Hediff_StanceMarker marker)) continue;
                if (active && existing == null) existing = marker;
                else pawn.health.RemoveHediff(marker);
            }
            if (!active || existing != null) return;
            markerDef ??= DefDatabase<HediffDef>.GetNamedSilentFail("MSC_ActiveStanceMarker");
            if (markerDef == null) return;
            pawn.health.AddHediff(HediffMaker.MakeHediff(markerDef, pawn));
        }

        internal static void Remove(Pawn pawn)
        {
            var list = pawn?.health?.hediffSet?.hediffs;
            if (list == null) return;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i] is Hediff_StanceMarker) pawn.health.RemoveHediff(list[i]);
        }

        private static MeleeStance MeleeOf(Pawn pawn) => MeleeGameComponent.Instance?.GetStance(pawn) ?? MeleeStance.None;
        private static RangedStanceDef RangeOf(Pawn pawn) => GameComponent_RangedStanceRegistry.Instance?.GetRawStance(pawn);
        internal static string Name(Pawn pawn)
        {
            var melee = MeleeOf(pawn);
            if (melee != MeleeStance.None) return "MSC_UI_Melee".Translate() + " · " + ("MSC_Melee_" + melee).Translate();
            var range = RangeOf(pawn);
            return range == null ? (string)"MSC_Marker_Label".Translate() :
                "MSC_UI_Range".Translate() + " · " + range.defName.Translate();
        }

        internal static string Effects(Pawn pawn)
        {
            var sb = new StringBuilder();
            void Line(string key, float value, bool offset = false)
            {
                if (offset ? value == 0f : value == 1f) return;
                sb.AppendLine(key.Translate() + ": " + (offset ? value.ToString("+0.0%;-0.0%;0%") : value.ToString("0.0%")));
            }
            var melee = MeleeOf(pawn);
            if (melee != MeleeStance.None)
            {
                var settings = MeleeMod.Settings;
                float fit = MeleeWeaponMastery.GetWeaponFitCoefficient(pawn, melee);
                float V(string name) => settings?.GetValue("Stance." + melee + "." + name) ?? 0f;
                float F(float n) => 1f + (n - 1f) * fit;
                sb.AppendLine(("MSC_Melee_" + melee + "_Desc").Translate());
                Line("MSC_Marker_Parry", V("ParryOffset") * fit, true);
                if (melee != MeleeStance.Master) Line("MSC_Marker_Dodge", V("DodgeOffset") * fit, true);
                if (melee == MeleeStance.Guard || melee == MeleeStance.Offense)
                    Line("MSC_Marker_Damage", F(V("DamageFactor")));
                if (melee != MeleeStance.Master) Line("MSC_Marker_Cooldown", F(V("CooldownMultiplier")));
                if (melee == MeleeStance.Skirmish || melee == MeleeStance.Counter)
                {
                    if (pawn.equipment?.Primary?.def?.IsRangedWeapon != true) Line("MSC_Set_Move", F(V("MoveSpeedFactor")));
                    if (MeleeHarmonyPatches.RiposteRollBound) Line("MSC_Marker_Riposte", V("RiposteChanceOffset") * fit, true);
                    else sb.AppendLine("MSC_Marker_RiposteUnavailable".Translate());
                }
                if (melee == MeleeStance.Master)
                {
                    Line("MSC_Marker_Hit", V("HitChanceOffset") * fit, true);
                    Line("MSC_Marker_Crit", V("CritChanceOffset") * fit, true);
                    sb.AppendLine("MSC_Set_MasterDown".Translate() + (settings?.GetValue("Fatigue.Master.DownedRecoveryPercent") ?? 10f).ToString("0.##"));
                    sb.AppendLine("MSC_Set_MasterKill".Translate() + (settings?.GetValue("Fatigue.Master.KillRecoveryPercent") ?? 10f).ToString("0.##"));
                }
                sb.AppendLine("MSC_Marker_Fit".Translate() + ": " + fit.ToString("0.00"));
            }
            else if (RangeOf(pawn) is RangedStanceDef range)
            {
                var settings = CombatStandsRangedMod.CurrentSettings;
                sb.AppendLine((range.defName + "_Desc").Translate());
                Line("MSC_Set_Aim", settings?.GetEffect(range, "accuracy") ?? range.accuracyOffset, true);
                Line("MSC_Set_Warmup", settings?.GetEffect(range, "warmup") ?? range.warmupFactor);
                Line("MSC_Set_Sway", settings?.GetEffect(range, "sway") ?? range.swayFactor);
                if (pawn.equipment?.Primary?.def?.IsRangedWeapon == true) Line("MSC_Set_Move", settings?.GetEffect(range, "move") ?? range.moveFactor);
                if (range.defName == "MSC_Range_Master")
                {
                    sb.AppendLine("MSC_Set_MasterDown".Translate() + (settings?.masterDownRecovery ?? 10f).ToString("0.##"));
                    sb.AppendLine("MSC_Set_MasterKill".Translate() + (settings?.masterKillRecovery ?? 10f).ToString("0.##"));
                }
            }
            Line("MSC_Marker_Cost", CombatStamina.ActiveStanceCostMultiplier(pawn));
            sb.AppendLine("MSC_Marker_Note".Translate());
            return sb.ToString().TrimEnd();
        }
    }
}
