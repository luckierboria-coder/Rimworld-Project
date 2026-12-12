using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace MedievalStealth.Patches
{
    // Only presentation call stacks are scoped. GenUI can also be called
    // during actual command selection, so never filter its global results.
    internal static class PresentationQueryScope
    {
        [ThreadStatic] private static int depth;
        internal static bool Active => depth > 0 && PawnPresentationPolicy.Enabled;
        internal static void Enter(out int previous)
        {
            previous = depth;
            if (PawnPresentationPolicy.Enabled) depth++;
        }
        internal static void Restore(int previous) => depth = previous;

        internal static IEnumerable<Thing> VisibleThings(IEnumerable<Thing> values)
        {
            foreach (var thing in values)
                if (PawnPresentationPolicy.Allows(thing)) yield return thing;
        }

        internal static IEnumerable<LocalTargetInfo> VisibleTargets(IEnumerable<LocalTargetInfo> values)
        {
            foreach (var target in values)
                if (PawnPresentationPolicy.Allows(target.Thing)) yield return target;
        }
    }

    [HarmonyPatch]
    internal static class Patch_PresentationQueryScope
    {
        private static readonly List<MethodBase> methods = new List<MethodBase>();

        private static bool Prepare()
        {
            methods.Clear();
            Add("RimWorld.MouseoverReadout", "MouseoverReadoutOnGUI");
            Add("Verse.MouseoverReadout", "MouseoverReadoutOnGUI");
            Add("RimWorld.Targeter", "TargeterOnGUI");
            Add("Verse.Targeter", "TargeterOnGUI");
            if (methods.Count > 0) return true;
            Log.Warning("[MFSF] No supported mouseover/target preview GUI scope found.");
            return false;
        }

        private static void Add(string typeName, string name)
        {
            var type = AccessTools.TypeByName(typeName);
            if (type == null) return;
            var method = AccessTools.Method(type, name, Type.EmptyTypes);
            if (method is MethodInfo info && info.ReturnType == typeof(void) &&
                !methods.Contains(method)) methods.Add(method);
        }

        private static IEnumerable<MethodBase> TargetMethods() => methods;
        private static void Prefix(out int __state) => PresentationQueryScope.Enter(out __state);
        private static Exception Finalizer(Exception __exception, int __state)
        {
            PresentationQueryScope.Restore(__state);
            return __exception;
        }
    }

    // Exact result-type adapters; never mutate lists owned by vanilla or mods.
    // If an overload changes shape, skip it instead of guessing a signature.
    internal static class PresentationQueryTargets
    {
        internal static IEnumerable<MethodBase> For(string name, Type result)
        {
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(GenUI)))
                if (method.Name == name && method.ReturnType == result) yield return method;
        }
        internal static bool Exists(string name, Type result)
        {
            foreach (var unused in For(name, result)) return true;
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Patch_PresentationThingList
    {
        private static bool Prepare() => PresentationQueryTargets.Exists("ThingsUnderMouse", typeof(List<Thing>));
        private static IEnumerable<MethodBase> TargetMethods() =>
            PresentationQueryTargets.For("ThingsUnderMouse", typeof(List<Thing>));

        private static void Postfix(ref List<Thing> __result)
        {
            if (!PresentationQueryScope.Active || __result == null) return;
            for (int i = 0; i < __result.Count; i++)
            {
                if (PawnPresentationPolicy.Allows(__result[i])) continue;
                __result = new List<Thing>(PresentationQueryScope.VisibleThings(__result));
                return;
            }
        }
    }

    [HarmonyPatch]
    internal static class Patch_PresentationThingEnumerable
    {
        private static bool Prepare() => PresentationQueryTargets.Exists("ThingsUnderMouse", typeof(IEnumerable<Thing>));
        private static IEnumerable<MethodBase> TargetMethods() =>
            PresentationQueryTargets.For("ThingsUnderMouse", typeof(IEnumerable<Thing>));

        private static void Postfix(ref IEnumerable<Thing> __result)
        {
            if (PresentationQueryScope.Active && __result != null)
                __result = new List<Thing>(PresentationQueryScope.VisibleThings(__result));
        }
    }

    [HarmonyPatch]
    internal static class Patch_PresentationTargetList
    {
        private static bool Prepare() => PresentationQueryTargets.Exists("TargetsAt", typeof(List<LocalTargetInfo>));
        private static IEnumerable<MethodBase> TargetMethods() =>
            PresentationQueryTargets.For("TargetsAt", typeof(List<LocalTargetInfo>));

        private static void Postfix(ref List<LocalTargetInfo> __result)
        {
            if (!PresentationQueryScope.Active || __result == null) return;
            for (int i = 0; i < __result.Count; i++)
            {
                if (PawnPresentationPolicy.Allows(__result[i].Thing)) continue;
                __result = new List<LocalTargetInfo>(PresentationQueryScope.VisibleTargets(__result));
                return;
            }
        }
    }

    [HarmonyPatch]
    internal static class Patch_PresentationTargetEnumerable
    {
        private static bool Prepare() => PresentationQueryTargets.Exists("TargetsAt", typeof(IEnumerable<LocalTargetInfo>));
        private static IEnumerable<MethodBase> TargetMethods() =>
            PresentationQueryTargets.For("TargetsAt", typeof(IEnumerable<LocalTargetInfo>));

        private static void Postfix(ref IEnumerable<LocalTargetInfo> __result)
        {
            if (PresentationQueryScope.Active && __result != null)
                __result = new List<LocalTargetInfo>(PresentationQueryScope.VisibleTargets(__result));
        }
    }
}
