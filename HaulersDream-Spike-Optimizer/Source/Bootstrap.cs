using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using HarmonyLib;
using Verse;

namespace Allen.HDSO
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        private const string Id = "allen.haulersdream.spikeoptimizer";
        private static MethodInfo getter, scale;
        private static MethodInfo begin, newAccount;
        private static readonly bool Profile = Environment.GetEnvironmentVariable("HDSO_PROFILE") == "1";
        private static readonly object ProfileLock = new object();
        private static readonly Dictionary<MethodBase,long> LastReport = new Dictionary<MethodBase,long>();
        static Bootstrap()
        {
            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                var core = assemblies.SingleOrDefault(a => a.GetName().Name == "HaulersDream.Core");
                var game = assemblies.SingleOrDefault(a => a.GetName().Name == "HaulersDream");
                if (!Matches(core, ReleaseFingerprints.Core, ReleaseFingerprints.CoreMvid) || !Matches(game, ReleaseFingerprints.Game, ReleaseFingerprints.GameMvid))
                {
                    Log.Warning("[HDSO] HD 1.25.0 release fingerprints do not match. No patches applied.");
                    return;
                }
                var harmony = new Harmony(Id);
                try { InstallRoute(harmony,core); } catch(Exception e) { Log.Warning("[HDSO] Route patch skipped: "+e.Message); }
                try { InstallBudgets(harmony,core,game); } catch(Exception e) { Log.Warning("[HDSO] Budget patch skipped: "+e.Message); }
                if (Profile) InstallProfile(harmony,game,core);
            }
            catch(Exception e) { Log.Warning("[HDSO] Initialization skipped: "+e.Message); }
        }
        private static bool Matches(Assembly a,string expected,string mvid)
        {
            if(a==null || string.IsNullOrEmpty(expected) || !Guid.TryParse(mvid,out var expectedMvid) || a.ManifestModule.ModuleVersionId!=expectedMvid) return false;
            // RimWorld can load mod assemblies from bytes, leaving Location empty. In that case
            // the release module identity is the available guard, not a full file hash.
            if(string.IsNullOrEmpty(a.Location)) { Log.Message("[HDSO] In-memory assembly: verified release MVID for "+a.GetName().Name); return true; }
            using(var sha=SHA256.Create())
            using(var file=File.OpenRead(a.Location))
                return string.Equals(BitConverter.ToString(sha.ComputeHash(file)).Replace("-",""),expected,StringComparison.OrdinalIgnoreCase);
        }
        private static bool Clean(MethodBase m)
        {
            if(m==null) return false;
            var info=Harmony.GetPatchInfo(m);
            return info==null || !info.Owners.Any();
        }
        private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(Bootstrap),name);
        private static void InstallRoute(Harmony h,Assembly core)
        {
            var type=core.GetType("HaulersDream.Core.RouteOrderPolicy",true);
            var method=AccessTools.Method(type,"ExactOrder",new[]{typeof(float[,]),typeof(int),typeof(int),typeof(List<int>)});
            if(!Clean(method) || method.ReturnType!=typeof(int[])) { Log.Warning("[HDSO] ExactOrder target missing or already patched."); return; }
            h.Patch(method,prefix:Hook(nameof(RoutePrefix)));
            Log.Message("[HDSO] ExactOrder optimized (pure arithmetic only).");
        }
        public static bool RoutePrefix(float[,] __0,int __1,int __2,List<int> __3,ref int[] __result)
        {
            try
            {
                if(!ExactRoute.TryOrder(__0,__1,__2,__3,out var answer)) return true;
                __result=answer; return false;
            }
            catch(Exception) { return true; }
        }
        private static void InstallBudgets(Harmony h,Assembly core,Assembly game)
        {
            var type=game.GetType("HaulersDream.StorageProgressWork",true);
            var account=core.GetType("HaulersDream.Core.StorageWorkAccount",true);
            getter=AccessTools.PropertyGetter(type,"Atomic");
            scale=AccessTools.Method(type,"Scale",new[]{typeof(long[]),typeof(int)});
            begin=AccessTools.Method(type,"Begin");
            newAccount=AccessTools.Method(type,"NewAccount",Type.EmptyTypes);
            var copy=AccessTools.Method(account,"Copy",new[]{typeof(long[])});
            var reserve=AccessTools.Method(account,"TryReserve");
            var ctor=AccessTools.Constructor(account,new[]{typeof(long[]),typeof(long[])});
            if(new MethodBase[]{getter,scale,begin,newAccount,copy,reserve,ctor}.Any(m=>!Clean(m)))
            { Log.Warning("[HDSO] Budget target missing or already patched; leaving original logic."); return; }
            // The reviewed consumers copy their inputs before any mutation. Only these two methods
            // get the immutable templates. Operation.CompatibilityLimit keeps its original fresh array.
            h.Patch(begin,transpiler:Hook(nameof(BudgetTranspiler)));
            h.Patch(newAccount,transpiler:Hook(nameof(BudgetTranspiler)));
        }
        public static IEnumerable<CodeInstruction> BudgetTranspiler(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod)
        {
            var codes=instructions.ToList();
            int getters=codes.Count(c=>c.Calls(getter)), scales=codes.Count(c=>c.Calls(scale));
            int expectedScales=__originalMethod==begin?1:2;
            if(getters!=2 || scales!=expectedScales)
            { Log.Warning("[HDSO] Budget IL pattern mismatch; untouched: "+__originalMethod.Name); return codes; }
            // Only replace call operands. No instruction/branch/label removal and no change to RNG,
            // budget values, reservation calls, exceptions, or the resulting token.
            var a=AccessTools.Method(typeof(BudgetVectors),nameof(BudgetVectors.Atomic));
            var s=AccessTools.Method(typeof(BudgetVectors),nameof(BudgetVectors.Scale));
            foreach(var c in codes)
            {
                if(c.Calls(getter)) c.operand=a;
                else if(c.Calls(scale)) c.operand=s;
            }
            Log.Message("[HDSO] Budget allocation optimization: "+__originalMethod.Name);
            return codes;
        }
        private static void InstallProfile(Harmony h,Assembly game,Assembly core)
        {
            // Explicit opt-in; never changes return values, exceptions or job state.
            var targets=new[]{
                "HaulersDream.BulkHaul:BuildBulkJob",
                "HaulersDream.Patch_Pawn_JobTracker_EnRoutePickup:TryEnRouteJob",
                "HaulersDream.StorageRouting:TryRouteToConsumer",
                "HaulersDream.HaulersDreamGameComponent:GameComponentTick",
                "HaulersDream.StorageProgressWork:Begin",
                "HaulersDream.Core.StorageResourceAllocator:Allocate",
                "HaulersDream.Core.RouteOrderPolicy:ExactOrder"
            };
            foreach(var item in targets)
            {
                var pair=item.Split(':');
                var type=game.GetType(pair[0])??core.GetType(pair[0]);
                if(type==null) continue;
                foreach(var m in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly))
                {
                    if(m.Name!=pair[1] || m.ContainsGenericParameters || m.IsAbstract) continue;
                    try { h.Patch(m,prefix:Hook(nameof(ProfileStart)),finalizer:Hook(nameof(ProfileEnd))); }
                    catch(Exception e) { Log.Warning("[HDSO] Profile target skipped: "+m.Name+" "+e.Message); }
                }
            }
            Log.Message("[HDSO] Optional spike logging enabled (inclusive time >= 8ms; at most one line per method per 5s).");
        }
        public static void ProfileStart(out long __state) { __state=Stopwatch.GetTimestamp(); }
        public static void ProfileEnd(MethodBase __originalMethod,long __state)
        {
            if(__state==0) return;
            try
            {
                long now=Stopwatch.GetTimestamp();
                double ms=(now-__state)*1000.0/Stopwatch.Frequency;
                if(ms<8) return;
                lock(ProfileLock)
                {
                    if(LastReport.TryGetValue(__originalMethod,out var last) && now-last<5L*Stopwatch.Frequency) return;
                    LastReport[__originalMethod]=now;
                }
                Log.Message("[HDSO spike] "+__originalMethod.DeclaringType.FullName+"."+__originalMethod.Name+" "+ms.ToString("F2")+" ms (inclusive)");
            }
            catch { /* diagnostics never interfere with HD */ }
        }
    }
}