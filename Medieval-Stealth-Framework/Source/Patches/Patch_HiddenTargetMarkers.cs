using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld.Planet;
using Verse;

namespace MedievalStealth.Patches
{
    internal static class HiddenTargetMarkers
    {
        internal static bool Enabled =>
            MedievalStealthMod.Config.ExperimentalHiddenTargetMarkers &&
            PawnPresentationPolicy.Enabled;

        internal static bool Allows(Thing thing)
        {
            if (!Enabled || thing is not Pawn pawn || !pawn.Spawned || pawn.Dead ||
                pawn.Map == null || pawn.Map != Find.CurrentMap) return true;
            return !TargetMarkerPolicy.Suppress(true, true, PawnPresentationPolicy.Allows(pawn));
        }

        // Only named drawing/highlighting methods with a concrete, typed
        // first argument. Never patch target navigation or shared target data.
        private static readonly (string Type, string Method)[] drawMethods =
        {
            ("Verse.GenDraw", "DrawTargetHighlight"),
            ("Verse.TargetHighlighter", "Highlight"),
            ("RimWorld.TargetHighlighter", "Highlight")
        };

        internal static IEnumerable<MethodBase> Candidates(Type firstArgument)
        {
            var seen = new HashSet<MethodBase>();
            foreach (var entry in drawMethods)
            {
                var type = AccessTools.TypeByName(entry.Type);
                if (type == null || type.Assembly != typeof(Pawn).Assembly) continue;
                foreach (var method in AccessTools.GetDeclaredMethods(type))
                {
                    if (method.Name != entry.Method || !method.IsStatic ||
                        method.IsAbstract || method.ContainsGenericParameters ||
                        method.ReturnType != typeof(void)) continue;
                    var args = method.GetParameters();
                    if (args.Length == 0 || args[0].ParameterType != firstArgument) continue;
                    if (seen.Add(method)) yield return method;
                }
            }
        }

        internal static bool Available(Type argument)
        {
            foreach (var unused in Candidates(argument)) return true;
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Patch_HiddenLocalTargetMarker
    {
        private static bool Prepare() => HiddenTargetMarkers.Available(typeof(LocalTargetInfo));
        private static IEnumerable<MethodBase> TargetMethods() =>
            HiddenTargetMarkers.Candidates(typeof(LocalTargetInfo));

        private static bool Prefix(LocalTargetInfo __0) =>
            !HiddenTargetMarkers.Enabled || HiddenTargetMarkers.Allows(__0.Thing);
    }

    [HarmonyPatch]
    internal static class Patch_HiddenGlobalTargetMarker
    {
        private static bool Prepare() => HiddenTargetMarkers.Available(typeof(GlobalTargetInfo));
        private static IEnumerable<MethodBase> TargetMethods() =>
            HiddenTargetMarkers.Candidates(typeof(GlobalTargetInfo));

        private static bool Prefix(GlobalTargetInfo __0) =>
            !HiddenTargetMarkers.Enabled || HiddenTargetMarkers.Allows(__0.Thing);
    }

    [HarmonyPatch]
    internal static class Patch_HiddenThingTargetMarker
    {
        private static bool Prepare() => HiddenTargetMarkers.Available(typeof(Thing));
        private static IEnumerable<MethodBase> TargetMethods() =>
            HiddenTargetMarkers.Candidates(typeof(Thing));

        private static bool Prefix(Thing __0) => HiddenTargetMarkers.Allows(__0);
    }
}
