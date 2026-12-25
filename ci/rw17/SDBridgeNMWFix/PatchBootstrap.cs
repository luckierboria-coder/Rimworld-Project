using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using HarmonyLib;
using Verse;

namespace SDBridgeNMWFix
{
    public static class Bootstrap
    {
        private const string FakeWaterPrefix = "sd_bridges_fakeWater";
        private static int _hooked;
        private static int _applied;

        [ModuleInitializer]
        public static void ModuleInit()
        {
            if (Interlocked.Exchange(ref _hooked, 1) != 0) return;
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            Apply(null);
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            try
            {
                var asm = args != null ? args.LoadedAssembly : null;
                if (asm != null && asm.GetName().Name == "DeepSwimming")
                {
                    Apply(asm);
                }
            }
            catch { }
        }

        public static void Apply(Assembly hint)
        {
            if (Volatile.Read(ref _applied) != 0) return;
            var util = FindType("DeepSwimming.DeepSwimmingUtility", hint);
            if (util == null) return; // No More Waterwalking not loaded yet or not installed

            lock (typeof(Bootstrap))
            {
                if (_applied != 0) return;
                try
                {
                    var harmony = new Harmony("allen.sdbridge.nmwfix");
                    int count = 0;

                    var mTerrainAt = AccessTools.Method(util, "TerrainAt", new[] { typeof(Pawn) });
                    if (mTerrainAt != null)
                    {
                        harmony.Patch(mTerrainAt, postfix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.TerrainAtPostfix))));
                        count++;
                    }

                    var mIsDeep = AccessTools.Method(util, "IsDeepTerrain", new[] { typeof(TerrainDef) });
                    if (mIsDeep != null)
                    {
                        harmony.Patch(mIsDeep, postfix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.IsDeepTerrainPostfix))));
                        count++;
                    }

                    var mMatches = AccessTools.Method(util, "MatchesDeepName", new[] { typeof(TerrainDef) });
                    if (mMatches != null)
                    {
                        harmony.Patch(mMatches, postfix: new HarmonyMethod(typeof(Patches).GetMethod(nameof(Patches.IsDeepTerrainPostfix))));
                        count++;
                    }

                    if (count == 3)
                    {
                        Volatile.Write(ref _applied, 1);
                        Log.Message("[SDBridgeNMWFix] Applied 3/3 patches to No More Waterwalking (SDBridge fake water treated as land).");
                    }
                    else
                    {
                        Log.Warning("[SDBridgeNMWFix] Expected 3 No More Waterwalking targets, patched " + count + "; will retry.");
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning("[SDBridgeNMWFix] Apply failed: " + ex);
                }
            }
        }

        private static Type FindType(string fullName, Assembly hint)
        {
            if (hint != null)
            {
                try
                {
                    var t = hint.GetType(fullName, false);
                    if (t != null) return t;
                }
                catch { }
            }
            var found = AccessTools.TypeByName(fullName);
            if (found != null) return found;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    if (asm.GetName().Name == "DeepSwimming")
                    {
                        var t = asm.GetType(fullName, false);
                        if (t != null) return t;
                    }
                }
                catch { }
            }
            return null;
        }
    }

    [StaticConstructorOnStartup]
    public static class StartupFallback
    {
        static StartupFallback()
        {
            Bootstrap.Apply(null);
        }
    }

    public static class Patches
    {
        public static bool IsSDBridgeFakeWater(TerrainDef def)
        {
            if (def == null) return false;
            string name = def.defName;
            return !string.IsNullOrEmpty(name) && name.StartsWith("sd_bridges_fakeWater", StringComparison.Ordinal);
        }

        // Postfix for DeepSwimmingUtility.TerrainAt(Pawn) -> TerrainDef
        public static void TerrainAtPostfix(ref TerrainDef __result)
        {
            if (IsSDBridgeFakeWater(__result)) __result = null;
        }

        // Postfix for DeepSwimmingUtility.IsDeepTerrain(TerrainDef) -> bool
        // and DeepSwimmingUtility.MatchesDeepName(TerrainDef) -> bool
        public static void IsDeepTerrainPostfix(TerrainDef __0, ref bool __result)
        {
            if (__result && IsSDBridgeFakeWater(__0)) __result = false;
        }
    }
}
