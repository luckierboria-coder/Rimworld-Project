using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Linq;
using HarmonyLib;
using Verse;
using TrueLevels;
using UnityEngine;
using Clock=System.Diagnostics.Stopwatch;
namespace TLPerf;
internal static class Extra {
    static Options C=>Extension.cfg;
    static FieldInfo hash,cells,thin,spread;
    [ThreadStatic] static Runs scratch;
    internal static string gas,stairs,time;
    internal static long scans,back;
    static readonly long[] calls=new long[4], ticks=new long[4];
    static readonly MethodBase[] methods=new MethodBase[4];
    internal static string Summary=>string.Join("  ",new[]{"气体","楼梯","寻路","楼板传热"}.Select((n,i)=>n+" "+calls[i]+"/"+(ticks[i]*1000d/Clock.Frequency/Math.Max(1,calls[i])).ToString("F3")));
    internal static void Reset(){scans=back=0;Array.Clear(calls);Array.Clear(ticks);}
    static HarmonyMethod H(string name)=>new HarmonyMethod(typeof(Extra),name);
    internal static void Install(){
        var t=typeof(CrossLevelPathing);
        gas=Extension.Install("gas",h=>{
            var s=AccessTools.Inner(typeof(GasOnRealGround),"State");
            FieldInfo Find(string name,Type kind){
                var f=s.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                return f?.FieldType==kind?f:throw new InvalidOperationException(name);
            }
            hash=Find("fingerprint",typeof(long));cells=Find("cells",typeof(List<IntVec3>));
            thin=Find("thinNext",typeof(int));spread=Find("spreadNext",typeof(int));
            methods[0]=AccessTools.DeclaredMethod(typeof(GasOnRealGround),"LookOver",new[]{typeof(GasGrid),typeof(Map),s});
            h.Patch(methods[0],prefix:H(nameof(Check)));
        });
        stairs=Extension.Install("stairs",h=>{
            methods[1]=AccessTools.DeclaredMethod(t,"LeastFromEachEnd");
            h.Patch(methods[1],transpiler:H(nameof(Cache)));
        });
        time=Extension.Install("timing",h=>{
            methods[2]=AccessTools.DeclaredMethod(t,"TryFindPath");
            methods[3]=AccessTools.DeclaredMethod(t.Assembly.GetType("TrueLevels.LevelAir"),"EqualizeThroughFloors");
            foreach(var method in methods)if(method!=null)
                h.Patch(method,prefix:new HarmonyMethod(typeof(Extra),nameof(Start)){priority=Priority.First},postfix:H(nameof(End)));
        });
    }
    public static void Start(out long __state)=>__state=C.stats?Clock.GetTimestamp():0;
    public static void End(long __state,MethodBase __originalMethod){
        if(__state==0)return;
        int i=Array.IndexOf(methods,__originalMethod);
        if(i<0)return;
        calls[i]++;ticks[i]+=Clock.GetTimestamp()-__state;
        Meter.Flush();
    }
    public static bool Check(GasGrid __0,Map __1,object __2){
        if(!C.enabled||!C.gas)return true;
        var runs=scratch??=new Runs();
        if(C.stats)scans++;
        if(!runs.Scan(__1.terrainGrid.topGrid,GasOnRealGround.HoldsGas,i=>__0.GetDirect(i)!=0)){
            if(C.stats)back++;
            return true; // let upstream clear illegal gas and mark its meshes
        }
        if((long)hash.GetValue(__2)==runs.Fingerprint)return false;
        var list=(List<IntVec3>)cells.GetValue(__2);
        int width=__1.Size.x;
        list.Clear();
        foreach(var range in runs.ranges)
            for(int j=range.start;j<range.end;j++)list.Add(CellIndicesUtility.IndexToCell(j,width));
        Rand.PushState(Gen.HashCombineInt(__1.uniqueID,runs.count));
        try{list.Shuffle();}finally{Rand.PopState();}
        thin.SetValue(__2,0);spread.SetValue(__2,0);hash.SetValue(__2,runs.Fingerprint);
        return false;
    }
    static Func<Vector2,Vector2,float> original;
    public static float Walk(Vector2 a,Vector2 b)=>C.enabled && C.stairs ?
        Distances.Get(a.x-b.x,a.y-b.y):original(a,b);
    public static IEnumerable<CodeInstruction> Cache(IEnumerable<CodeInstruction> source){
        var walk=AccessTools.DeclaredMethod(typeof(CrossLevelPathing),"Walk",new[]{typeof(Vector2),typeof(Vector2)});
        original=walk.CreateDelegate<Func<Vector2,Vector2,float>>();
        var code=source.ToList();
        var call=code.Single(x=>x.Calls(walk));
        call.opcode=OpCodes.Call;call.operand=AccessTools.Method(typeof(Extra),nameof(Walk));
        return code;
    }
}
