using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Unity.Collections;
using UnityEngine;
using Verse;

namespace MedievalStealth.Patches
{
    // Presentation only. Do not patch ThingGrid, target discovery, job search,
    // reservation, visibility stats or health. The cull hook is after the
    // native cull job completes, before draw/pre-draw/shadow dispatch.
    [HarmonyPatch]
    internal static class Patch_HostilePawnCull
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(DynamicDrawManager), "ComputeCulledThings");

        private static bool Prepare()
        {
            var method = TargetMethod();
            if (method != null &&
                Array.Exists(method.GetParameters(), p => p.Name == "details" &&
                    p.ParameterType == typeof(NativeArray<DynamicDrawManager.ThingCullDetails>)) &&
                AccessTools.Field(typeof(DynamicDrawManager), "drawThings")?.FieldType == typeof(List<Thing>))
                return true;
            Log.Warning("[MFSF] Optional Pawn cull adapter unavailable. Concealment preview is incomplete.");
            return false;
        }

        private static void Postfix(NativeArray<DynamicDrawManager.ThingCullDetails> details,
            List<Thing> ___drawThings)
        {
            if (!PawnPresentationPolicy.Enabled || !details.IsCreated || ___drawThings == null) return;
            int count = Math.Min(details.Length, ___drawThings.Count);
            for (int i = 0; i < count; i++)
            {
                var item = details[i];
                if ((!item.shouldDraw && !item.shouldDrawShadow) ||
                    ___drawThings[i] is not Pawn pawn || PawnPresentationPolicy.Allows(pawn)) continue;
                item.shouldDraw = false;
                item.shouldDrawShadow = false;
                details[i] = item;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.DrawGUIOverlay))]
    internal static class Patch_HostilePawnOverlay
    {
        private static bool Prefix(Pawn __instance) => PawnPresentationPolicy.Allows(__instance);
    }

    [HarmonyPatch]
    internal static class Patch_HostilePawnLabel
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(GenMapUI), "DrawThingLabel", new[] { typeof(Thing), typeof(string), typeof(Color) });
        private static bool Prepare() => TargetMethod() != null;
        private static bool Prefix(Thing __0) => PawnPresentationPolicy.Allows(__0);
    }

    [HarmonyPatch]
    internal static class Patch_HostilePawnSilhouette
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(SilhouetteUtility), "ShouldDrawSilhouette", new[] { typeof(Thing) });
        private static bool Prepare() => TargetMethod() != null;
        private static void Postfix(Thing __0, ref bool __result)
        {
            if (__result && !PawnPresentationPolicy.Allows(__0)) __result = false;
        }
    }

    [HarmonyPatch]
    internal static class Patch_HostilePawnMouseSelection
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(Selector), "SelectableObjectsUnderMouse");
        private static bool Prepare() =>
            TargetMethod() is MethodInfo method && method.ReturnType == typeof(IEnumerable<object>);

        private static void Postfix(ref IEnumerable<object> __result)
        {
            if (PawnPresentationPolicy.Enabled && __result != null)
                __result = VisibleCandidates(__result);
        }

        private static IEnumerable<object> VisibleCandidates(IEnumerable<object> candidates)
        {
            foreach (var candidate in candidates)
                if (candidate is not Pawn pawn || PawnPresentationPolicy.Allows(pawn))
                    yield return candidate;
        }
    }

    [HarmonyPatch]
    internal static class Patch_HostilePawnSelection
    {
        private static MethodBase TargetMethod() => AccessTools.Method(typeof(Selector), "SelectInternal");
        private static bool Prepare()
        {
            var method = TargetMethod();
            return method != null && method.GetParameters().Length > 0 &&
                method.GetParameters()[0].ParameterType == typeof(object);
        }
        private static bool Prefix(object __0) =>
            __0 is not Pawn pawn || PawnPresentationPolicy.Allows(pawn);
    }
}
