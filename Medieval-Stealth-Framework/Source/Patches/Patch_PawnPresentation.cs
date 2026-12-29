using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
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
        // RimRef exposes the native cull element as a nonpublic type. Resolve
        // it once and close a typed adapter; no publicizer or per-cell reflection.
        private static Action<object, List<Thing>> apply;
        private static int detailsIndex;

        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(DynamicDrawManager), "ComputeCulledThings");

        private static bool Prepare()
        {
            try
            {
                var method = TargetMethod();
                if (method == null ||
                    AccessTools.Field(typeof(DynamicDrawManager), "drawThings")?.FieldType != typeof(List<Thing>))
                    throw new MissingMemberException("Cull method or drawThings");
                var parameters = method.GetParameters();
                detailsIndex = Array.FindIndex(parameters, p => p.Name == "details" &&
                    p.ParameterType.IsGenericType &&
                    p.ParameterType.GetGenericTypeDefinition() == typeof(NativeArray<>));
                if (detailsIndex < 0) throw new MissingMemberException("Native cull details");
                var element = parameters[detailsIndex].ParameterType.GetGenericArguments()[0];
                var factory = typeof(Patch_HostilePawnCull).GetMethod(nameof(BuildAdapter),
                    BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(element);
                apply = (Action<object, List<Thing>>)factory.Invoke(null, null);
                return true;
            }
            catch (Exception error)
            {
                Log.Warning("[MFSF] Optional Pawn cull adapter unavailable: " + error.GetBaseException().Message);
                return false;
            }
        }

        private static Action<object, List<Thing>> BuildAdapter<T>() where T : struct
        {
            var draw = AccessTools.Field(typeof(T), "shouldDraw");
            var shadow = AccessTools.Field(typeof(T), "shouldDrawShadow");
            if (draw?.FieldType != typeof(bool) || shadow?.FieldType != typeof(bool))
                throw new MissingFieldException("Native cull flags");
            // Compile once against the runtime struct. NativeArray<T> remains
            // typed inside the loop; only its outer wrapper is boxed by Harmony.
            var read = new DynamicMethod("MFSF_CullFlags", typeof(bool), new[] { typeof(T) },
                typeof(Patch_HostilePawnCull).Module, true);
            var il = read.GetILGenerator();
            il.Emit(OpCodes.Ldarga_S, (byte)0); il.Emit(OpCodes.Ldfld, draw);
            il.Emit(OpCodes.Ldarga_S, (byte)0); il.Emit(OpCodes.Ldfld, shadow);
            il.Emit(OpCodes.Or); il.Emit(OpCodes.Ret);
            var hasDraw = (Func<T, bool>)read.CreateDelegate(typeof(Func<T, bool>));

            var write = new DynamicMethod("MFSF_ClearCullFlags", typeof(T), new[] { typeof(T) },
                typeof(Patch_HostilePawnCull).Module, true);
            il = write.GetILGenerator();
            il.Emit(OpCodes.Ldarga_S, (byte)0); il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Stfld, draw);
            il.Emit(OpCodes.Ldarga_S, (byte)0); il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Stfld, shadow);
            il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ret);
            var clearDraw = (Func<T, T>)write.CreateDelegate(typeof(Func<T, T>));

            return (boxed, things) =>
            {
                var details = (NativeArray<T>)boxed;
                if (!details.IsCreated || things == null) return;
                int count = Math.Min(details.Length, things.Count);
                for (int i = 0; i < count; i++)
                {
                    // Only Pawns, Fire and Corpses participate in fog
                    // concealment; other non-Pawn things keep native culling.
                    var thing = things[i];
                    if (thing is not Fire && thing is not Corpse && thing is not Pawn) continue;
                    var item = details[i];
                    if (!hasDraw(item) || PawnPresentationPolicy.Allows(thing)) continue;
                    details[i] = clearDraw(item);
                }
            };
        }

        private static void Postfix(object[] __args, List<Thing> ___drawThings)
        {
            if (!PawnPresentationPolicy.Enabled || apply == null ||
                __args == null || (uint)detailsIndex >= (uint)__args.Length) return;
            var component = Find.CurrentMap != null ? MSFSightMapComponent.Get(Find.CurrentMap) : null;
            if (component == null)
            {
                apply(__args[detailsIndex], ___drawThings);
                return;
            }
            using var timing = component.Diagnostics.Measure(PerfPhase.PresentationCull);
            apply(__args[detailsIndex], ___drawThings);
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
                if (candidate is not Thing thing || PawnPresentationPolicy.Allows(thing))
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
            __0 is not Thing thing || PawnPresentationPolicy.Allows(thing);
    }
}
