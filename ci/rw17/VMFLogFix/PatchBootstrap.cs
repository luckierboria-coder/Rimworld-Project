using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;

namespace VMFLogFix
{
    public static class Bootstrap
    {
        private static int _applied;

        [ModuleInitializer]
        public static void ModuleInit()
        {
            Apply();
        }

        public static void Apply()
        {
            if (Interlocked.CompareExchange(ref _applied, 1, 0) != 0) return;
            try
            {
                var harmony = new Harmony("allen.vmf.logfix");
                int count = 0;

                // 1 & 2: Broken transpilers -> Harmony prefix returns original instructions unchanged.
                count += ReplaceTranspiler(harmony, "VehicleMapFramework.VMF_HarmonyPatches.Patch_ColonistBar_CheckRecacheEntries");
                count += ReplaceTranspiler(harmony, "VehicleMapFramework.VMF_HarmonyPatches.Patch_WorkGiver_HaulToInventory_PotentialWorkThingsGlobal");

                // 3 & 4: Comparer nested classes removed in installed Pick Up And Haul fork -> skip via Prepare=false.
                count += SkipPrepare(harmony, "VehicleMapFramework.VMF_HarmonyPatches.Patch_ThingPositionComparer_Compare");
                count += SkipPrepare(harmony, "VehicleMapFramework.VMF_HarmonyPatches.Patch_ReverseThingPositionComparer_Compare");

                Log.Message("[VMFLogFix] Applied " + count + "/4 patches to VehicleMapFramework.");
            }
            catch (Exception ex)
            {
                Interlocked.Exchange(ref _applied, 0);
                Log.Warning("[VMFLogFix] Bootstrap failed (will retry via StaticConstructorOnStartup if not applied): " + ex);
            }
        }

        private static Type FindType(string fullName)
        {
            var t = AccessTools.TypeByName(fullName);
            if (t != null) return t;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    if (asm.GetName().Name == "VehicleMapFramework")
                    {
                        t = asm.GetType(fullName, false);
                        if (t != null) return t;
                    }
                }
                catch { }
            }
            var loaded = Assembly.Load(new AssemblyName("VehicleMapFramework"));
            return loaded.GetType(fullName, true);
        }

        private static int ReplaceTranspiler(Harmony harmony, string typeFullName)
        {
            var type = FindType(typeFullName);
            var method = AccessTools.Method(type, "Transpiler");
            if (method == null)
            {
                Log.Warning("[VMFLogFix] Transpiler method not found on " + typeFullName);
                return 0;
            }
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.IdentityTranspilerPrefix))));
            return 1;
        }

        private static int SkipPrepare(Harmony harmony, string typeFullName)
        {
            var type = FindType(typeFullName);
            var method = AccessTools.Method(type, "Prepare");
            if (method == null)
            {
                // No Prepare method: only log, do not error.
                Log.Warning("[VMFLogFix] Prepare method not found on " + typeFullName + " (skipped)");
                return 0;
            }
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.PrepareFalsePrefix))));
            return 1;
        }
    }

    [StaticConstructorOnStartup]
    public static class StartupFallback
    {
        static StartupFallback()
        {
            Bootstrap.Apply();
        }
    }

    public static class Patches
    {
        // Prefix skips broken original transpiler and hands Harmony the unchanged instruction list.
        public static bool IdentityTranspilerPrefix(IEnumerable<CodeInstruction> __0, ref IEnumerable<CodeInstruction> __result)
        {
            __result = __0;
            return false;
        }

        // Prefix sets Prepare result to false and skips original Prepare -> Harmony skips the patch class cleanly.
        public static bool PrepareFalsePrefix(ref bool __result)
        {
            __result = false;
            return false;
        }
    }
}
