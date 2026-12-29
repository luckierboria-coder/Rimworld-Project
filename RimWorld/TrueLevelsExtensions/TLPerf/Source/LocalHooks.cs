using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;
using TrueLevels;
using E=TrueLevels.Building_Elevator;
namespace TLPerf;
internal static class LocalHooks {
    static Options C=>Extension.cfg;
    internal static string warmth,idle;
    internal static long heatHits,liftHits;
    static long revision;
    static readonly ConditionalWeakTable<E,IdleStamp> stamps=new();
    [ThreadStatic] static Band band;
    [ThreadStatic] static Map owner;
    static HarmonyMethod H(string name)=>new HarmonyMethod(typeof(LocalHooks),name);
    internal static void Install(){
        warmth=Extension.Install("heat",h=>{
            var t=typeof(E).Assembly.GetType("TrueLevels.LevelAir",true);
            h.Patch(AccessTools.DeclaredMethod(t,"FindStacks"),prefix:H(nameof(Begin)),
                transpiler:H(nameof(Replace)),finalizer:H(nameof(End)));
        });
        idle=Extension.Install("idle",h=>{
            foreach(string name in new[]{"SpawnSetup","DeSpawn"})
                h.Patch(AccessTools.DeclaredMethod(typeof(E),name),prefix:H(nameof(Invalidate)),finalizer:H(nameof(Invalidate)));
            h.Patch(AccessTools.DeclaredMethod(typeof(E),"CarIsOnAFloorOfThis"),
                prefix:H(nameof(Check)),postfix:H(nameof(Record)));
        });
    }
    public static void Begin(Map __0){owner=C.enabled&&C.heat?__0:null;band=default;}
    public static void End(){owner=null;band=default;}
    public static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> source){
        var code=source.ToList();
        var shift=AccessTools.Method(typeof(LevelCells),"TryShift");
        var op=code.Single(x=>x.Calls(shift));
        op.opcode=OpCodes.Call;op.operand=AccessTools.Method(typeof(LocalHooks),nameof(Project));
        return code;
    }
    public static bool Project(IntVec3 c,Map m,int delta,out IntVec3 to){
        if(owner==null || owner!=m || delta!=1)return c.TryShift(m,delta,out to);
        if(band.Try(c.z,out int z)){
            if(C.stats)heatHits++;
            to=new IntVec3(c.x,0,z);return true;
        }
        if(!c.TryShift(m,delta,out to))return false;
        var layout=MapLevels.LayoutOf(m);
        if(layout!=null && layout.TryGetLevelOfZ(c.z,out int level)){
            layout.BandRows(level,out int lo,out int hi);
            band.Save(lo,hi,to.z-c.z);
        }
        return true;
    }
    public static void Invalidate(){revision++;}
    public static bool Check(E __instance,int ___carLevel,List<int> ___calls,ref bool __result,out IdleStamp __state){
        __state=null;
        if(!C.enabled || !C.idle || !__instance.Spawned || ___calls==null || ___calls.Count!=0)return true;
        var s=stamps.GetValue(__instance,static _=>new IdleStamp());
        if(!s.Hit(___carLevel,revision,Find.TickManager.TicksGame)){__state=s;return true;}
        if(C.stats)liftHits++;
        __result=true;
        return false;
    }
    public static void Record(IdleStamp __state,int ___carLevel,bool __result){
        __state?.Save(___carLevel,revision,Find.TickManager.TicksGame,__result);
    }
}
