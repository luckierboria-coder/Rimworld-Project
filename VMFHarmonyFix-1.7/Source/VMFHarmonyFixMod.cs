using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VMFHarmonyFix
{
    /// <summary>
    /// Loaded immediately before OELS.VehicleMapFramework.
    /// Fixes three VMF Harmony patch failures without touching any VMF files:
    ///  1. ColonistBar.CheckRecacheEntries: CQF already replaced Find.get_Maps before VMF's
    ///     transpiler runs, so VMF cannot match and InsertAfterAndAdvance throws. We defer the
    ///     CQF transpiler until after VMF has patched, then re-apply it with Priority.Last.
    ///  2. WorkGiver_HaulToInventory.PotentialWorkThingsGlobal: VMF thinks PUAH Continued 0.6.0
    ///     is legacy PUAH and looks for ThingPositionComparer:rootCell (NRE). We intercept only
    ///     VMF's PickUpAndHaul category and apply only patches whose targets exist.
    ///  3. ThingPositionComparer.Compare: target type no longer exists in PUAH 0.6.0. Skipped
    ///     cleanly; a 0.6.0-compatible Thing.Position -> PositionOnBaseMap transpiler is applied
    ///     to PotentialWorkThingsGlobal instead.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        internal const string HarmonyId = "allen.vmf.harmonyfix";
        internal static readonly Harmony HarmonyInst = new Harmony(HarmonyId);
        private const string LogPrefix = "[VMFHarmonyFix] ";
        private const string PuahCategory = "VMF_Patches_PickUpAndHaul";
        private const string VmfPatchNamespace = "VehicleMapFramework.VMF_HarmonyPatches.";

        static Bootstrap()
        {
            try
            {
                Log.Message(LogPrefix + "bootstrap start (expected load order: immediately before OELS.VehicleMapFramework).");
                Type vmfHarmonyType = AccessTools.TypeByName(VmfPatchNamespace + "VMF_Harmony");
                if (vmfHarmonyType == null)
                {
                    Log.Message(LogPrefix + "VehicleMapFramework is not loaded; nothing to do.");
                    return;
                }

                InstallPatchCategoryPrefix(vmfHarmonyType);
                CqfColonistBarDeferral.Install(HarmonyInst);
                LongEventHandler.ExecuteWhenFinished(LogFinalState);
                Log.Message(LogPrefix + "bootstrap complete.");
            }
            catch (Exception ex)
            {
                Log.Error(LogPrefix + "bootstrap failed: " + ex);
            }
        }

        private static void InstallPatchCategoryPrefix(Type vmfHarmonyType)
        {
            MethodInfo patchCategory = AccessTools.Method(vmfHarmonyType, "PatchCategory", new[] { typeof(string) }, null);
            if (patchCategory == null)
            {
                Log.Warning(LogPrefix + "VMF_Harmony.PatchCategory(string) not found; PUAH interception disabled.");
                return;
            }

            MethodInfo prefix = typeof(Bootstrap).GetMethod(nameof(PatchCategoryPrefix), BindingFlags.Static | BindingFlags.NonPublic);
            HarmonyInst.Patch(patchCategory, prefix: new HarmonyMethod(prefix));
            Log.Message(LogPrefix + "installed PatchCategory prefix on VMF_Harmony.");
        }

        // Runs when VMF_Harmony.PatchCategory(category) is called from VMF's Patches_PUAH cctor.
        private static bool PatchCategoryPrefix(string category)
        {
            if (category != PuahCategory)
            {
                return true;
            }

            try
            {
                PuahCompat.Apply();
            }
            catch (Exception ex)
            {
                Log.Error(LogPrefix + "PUAH compat apply failed: " + ex);
            }

            // The category is fully handled (or intentionally skipped); never let VMF run its
            // legacy PUAH patch classes against an incompatible PUAH build.
            return false;
        }

        private static void LogFinalState()
        {
            try
            {
                MethodInfo recache = AccessTools.Method(typeof(ColonistBar), "CheckRecacheEntries", null, null);
                HarmonyLib.Patches recacheInfo = recache == null ? null : HarmonyLib.Harmony.GetPatchInfo(recache);
                int transpilers = recacheInfo?.Transpilers?.Count ?? 0;
                Log.Message(LogPrefix + "post-load check: ColonistBar.CheckRecacheEntries transpilers=" + transpilers);

                Type workGiver = AccessTools.TypeByName("PickUpAndHaul.WorkGiver_HaulToInventory");
                MethodInfo potential = workGiver == null ? null : AccessTools.Method(workGiver, "PotentialWorkThingsGlobal", new[] { typeof(Pawn) }, null);
                HarmonyLib.Patches potentialInfo = potential == null ? null : HarmonyLib.Harmony.GetPatchInfo(potential);
                int potentialTranspilers = potentialInfo?.Transpilers?.Count ?? 0;
                Log.Message(LogPrefix + "post-load check: PotentialWorkThingsGlobal transpilers=" + potentialTranspilers);
            }
            catch (Exception ex)
            {
                Log.Warning(LogPrefix + "post-load check failed: " + ex.Message);
            }
        }
    }

    internal static class CqfColonistBarDeferral
    {
        private const string LogPrefix = "[VMFHarmonyFix] ";
        private const string CqfPatchType = "QuestEditor_Library.Patch_CompositeMapColonistBar";

        public static void Install(Harmony harmony)
        {
            MethodInfo target = AccessTools.Method(typeof(ColonistBar), "CheckRecacheEntries", null, null);
            if (target == null)
            {
                Log.Warning(LogPrefix + "ColonistBar.CheckRecacheEntries not found.");
                return;
            }

            HarmonyLib.Patches info = HarmonyLib.Harmony.GetPatchInfo(target);
            MethodInfo cqfTranspiler = null;
            if (info?.Transpilers != null)
            {
                foreach (HarmonyLib.Patch patch in info.Transpilers)
                {
                    MethodInfo pm = patch.PatchMethod;
                    if (pm != null && pm.DeclaringType?.FullName == CqfPatchType && pm.Name == "Transpiler")
                    {
                        cqfTranspiler = pm;
                        break;
                    }
                }
            }

            if (cqfTranspiler == null)
            {
                Log.Message(LogPrefix + "CQF ColonistBar transpiler not present at bootstrap; no deferral needed.");
                return;
            }

            // CQF ran earlier in mod order and replaced call Find.get_Maps with call MapsForColonistBar.
            // Temporarily remove it so VMF's transpiler matches the vanilla IL, then re-apply it after
            // VMF (Priority.Last) so it runs last and rewrites the call VMF already decorated.
            harmony.Unpatch(target, cqfTranspiler);
            Log.Message(LogPrefix + "temporarily removed CQF transpiler from ColonistBar.CheckRecacheEntries for VMF.");

            LongEventHandler.ExecuteWhenFinished(delegate
            {
                try
                {
                    harmony.Patch(target, transpiler: new HarmonyMethod(cqfTranspiler) { priority = Priority.Last });
                    Log.Message(LogPrefix + "re-applied CQF transpiler on ColonistBar.CheckRecacheEntries with Priority.Last.");
                }
                catch (Exception ex)
                {
                    Log.Error(LogPrefix + "failed to re-apply CQF transpiler: " + ex);
                }
            });
        }
    }

    internal static class PuahCompat
    {
        private const string LogPrefix = "[VMFHarmonyFix] ";
        private const string VmfPatchNamespace = "VehicleMapFramework.VMF_HarmonyPatches.";
        private static bool applied;
        private static MethodInfo positionOnBaseMapGetter;

        public static void Apply()
        {
            if (applied)
            {
                return;
            }

            applied = true;

            Type workGiver = AccessTools.TypeByName("PickUpAndHaul.WorkGiver_HaulToInventory");
            if (workGiver == null)
            {
                Log.Message(LogPrefix + "PickUpAndHaul not loaded; skipping PUAH compat.");
                return;
            }

            Type vmfHarmonyType = AccessTools.TypeByName(VmfPatchNamespace + "VMF_Harmony");
            Harmony vmfHarmony = vmfHarmonyType == null ? null : AccessTools.Field(vmfHarmonyType, "Instance")?.GetValue(null) as Harmony;
            if (vmfHarmony == null)
            {
                Log.Warning(LogPrefix + "VMF_Harmony.Instance unavailable; skipping PUAH compat.");
                return;
            }

            Type legacyComparer = AccessTools.TypeByName("PickUpAndHaul.WorkGiver_HaulToInventory+ThingPositionComparer");
            bool hasRootCell = legacyComparer != null && AccessTools.Field(legacyComparer, "rootCell") != null;
            bool hasSortedHaulables = AccessTools.Method(workGiver, "SortedHaulables", null, null) != null;
            bool hasReverseComparer = AccessTools.TypeByName("PickUpAndHaul.WorkGiver_HaulToInventory+ReverseThingPositionComparer") != null;
            MethodInfo potential = AccessTools.Method(workGiver, "PotentialWorkThingsGlobal", new[] { typeof(Pawn) }, null);
            bool hasJobOnThing = AccessTools.Method(workGiver, "JobOnThing", null, null) != null;
            bool hasAllocate = AccessTools.Method(workGiver, "AllocateThingAtCell", null, null) != null;
            bool hasStackable = AccessTools.Method(workGiver, "Stackable", null, null) != null;
            Type jobDriver = AccessTools.TypeByName("PickUpAndHaul.JobDriver_HaulToInventory");
            bool hasTryMake = jobDriver != null && AccessTools.Method(jobDriver, "TryMakePreToilReservations", null, null) != null;

            Log.Message(LogPrefix + "PUAH layout: legacyComparer=" + (legacyComparer != null) +
                        " rootCell=" + hasRootCell +
                        " SortedHaulables=" + hasSortedHaulables +
                        " ReverseComparer=" + hasReverseComparer +
                        " PotentialWorkThingsGlobal=" + (potential != null) +
                        " JobOnThing=" + hasJobOnThing +
                        " AllocateThingAtCell=" + hasAllocate +
                        " Stackable=" + hasStackable +
                        " TryMakePreToilReservations=" + hasTryMake);

            // Sorting-related VMF patches: only apply the variants whose targets really exist.
            if (legacyComparer != null)
            {
                ApplyVmfPatchClass(vmfHarmony, "Patch_ThingPositionComparer_Compare");
            }

            if (potential != null)
            {
                if (legacyComparer != null && hasRootCell)
                {
                    ApplyVmfPatchClass(vmfHarmony, "Patch_WorkGiver_HaulToInventory_PotentialWorkThingsGlobal");
                }
                else if (!hasSortedHaulables && !hasReverseComparer)
                {
                    // PUAH Continued 0.6.0 rewrote PotentialWorkThingsGlobal: no ThingPositionComparer,
                    // no SortedHaulables/ReverseThingPositionComparer. Replace Thing.Position with
                    // VMF's PositionOnBaseMap directly so sorting still works on vehicle maps.
                    ApplyBaseMapPositionTranspiler(potential);
                }
            }

            if (hasSortedHaulables)
            {
                ApplyVmfPatchClass(vmfHarmony, "Patch_WorkGiver_HaulToInventory_SortedHaulables");
            }

            if (hasReverseComparer)
            {
                ApplyVmfPatchClass(vmfHarmony, "Patch_ReverseThingPositionComparer_Compare");
            }

            // Patch classes that still match PUAH 0.6.0 member names (these applied cleanly in the
            // 2026-12-22 log, so they are kept exactly as VMF would have applied them).
            if (hasJobOnThing)
            {
                ApplyVmfPatchClass(vmfHarmony, "Patch_WorkGiver_HaulToInventory_JobOnThing");
            }

            if (hasAllocate)
            {
                ApplyVmfPatchClass(vmfHarmony, "Patch_WorkGiver_HaulToInventory_AllocateThingAtCell");
            }

            if (hasStackable)
            {
                ApplyVmfPatchClass(vmfHarmony, "Patch_WorkGiver_HaulToInventory_Stackable");
            }

            if (hasTryMake)
            {
                ApplyVmfPatchClass(vmfHarmony, "Patch_JobDriver_HaulToInventory_TryMakePreToilReservations");
            }
        }

        private static void ApplyVmfPatchClass(Harmony vmfHarmony, string typeName)
        {
            Type type = AccessTools.TypeByName(VmfPatchNamespace + typeName);
            if (type == null)
            {
                Log.Warning(LogPrefix + "VMF patch class not found: " + typeName);
                return;
            }

            try
            {
                var processor = vmfHarmony.CreateClassProcessor(type);
                // Mirror VMF_Harmony.PatchCategory's AdjustPatchLevel(processor) so VMF's own
                // PatchLevel filtering behaves the same as in its normal code path.
                Type vmfHarmonyType = AccessTools.TypeByName(VmfPatchNamespace + "VMF_Harmony");
                MethodInfo adjust = vmfHarmonyType == null ? null : AccessTools.Method(vmfHarmonyType, "AdjustPatchLevel", null, null);
                adjust?.Invoke(null, new object[] { processor });
                processor.Patch();
                Log.Message(LogPrefix + "applied VMF patch class " + typeName);
            }
            catch (Exception ex)
            {
                Log.Error(LogPrefix + "VMF patch class " + typeName + " failed: " + ex);
            }
        }

        private static void ApplyBaseMapPositionTranspiler(MethodInfo target)
        {
            Type cacheType = AccessTools.TypeByName("VehicleMapFramework.MethodInfoCache");
            object cache = cacheType == null ? null : AccessTools.Method(cacheType, "get_CachedMethodInfo", null, null)?.Invoke(null, null);
            positionOnBaseMapGetter = cache == null ? null : AccessTools.Field(cacheType, "m_PositionOnBaseMap")?.GetValue(cache) as MethodInfo;
            if (positionOnBaseMapGetter == null)
            {
                Log.Warning(LogPrefix + "VMF PositionOnBaseMap method unavailable; 0.6.0 PotentialWorkThingsGlobal adaptation skipped.");
                return;
            }

            MethodInfo transpiler = typeof(PuahCompat).GetMethod(nameof(PotentialWorkThingsGlobalTranspiler), BindingFlags.Static | BindingFlags.NonPublic);
            Bootstrap.HarmonyInst.Patch(target, transpiler: new HarmonyMethod(transpiler) { priority = Priority.Normal });
            Log.Message(LogPrefix + "installed PositionOnBaseMap transpiler for PUAH 0.6.0 PotentialWorkThingsGlobal.");
        }

        private static IEnumerable<CodeInstruction> PotentialWorkThingsGlobalTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            int replaced = 0;
            foreach (CodeInstruction ins in instructions)
            {
                if (ins.operand is MethodInfo mi && mi.DeclaringType == typeof(Thing) && mi.Name == "get_Position")
                {
                    ins.opcode = OpCodes.Call;
                    ins.operand = positionOnBaseMapGetter;
                    replaced++;
                }

                yield return ins;
            }

            Log.Message(LogPrefix + "PotentialWorkThingsGlobal: replaced Thing.Position with PositionOnBaseMap x" + replaced + ".");
        }
    }
}
