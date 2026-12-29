using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;
using TrueLevels;
using UnityEngine;
using Clock = System.Diagnostics.Stopwatch;

namespace TLPerf;
public sealed class Options:ModSettings {
    public bool fast=true;
    public override void ExposeData(){Scribe_Values.Look(ref fast,"reuseRegions",true);}
}
public sealed class Extension:Mod {
    internal static Options config;
    static bool installed;
    public Extension(ModContentPack content):base(content){
        config=GetSettings<Options>();
        var h=new Harmony("allen.tlperf.scan");
        try {
            var t=typeof(CrossLevelPathing);
            var ensure=AccessTools.DeclaredMethod(t,"EnsureIslands",new[]{typeof(Map),typeof(LevelPortals)});
            var flood=AccessTools.DeclaredMethod(t,"Flood",new[]{typeof(Map),typeof(Dictionary<Region,int>),typeof(bool)});
            if(ensure==null || flood==null || PatchProcessor.GetOriginalInstructions(ensure).Count(x=>x.Calls(flood))!=2)
                throw new InvalidOperationException("Unsupported True Levels pathfinder");
            h.Patch(ensure,prefix:new HarmonyMethod(typeof(Scope),nameof(Scope.Start)),finalizer:new HarmonyMethod(typeof(Scope),nameof(Scope.Finish)));
            h.Patch(flood,transpiler:new HarmonyMethod(typeof(Scope),nameof(Scope.Replace)));
            installed=true;
            Log.Message("[TLPerf] Region scan hook installed");
        } catch(Exception e){
            h.UnpatchAll(h.Id);
            Log.Warning("[TLPerf] Disabled. "+e);
        }
    }
    public override string SettingsCategory()=>"True Levels Performance";
    public override void DoSettingsWindowContents(Rect rect){
        var l=new Listing_Standard();l.Begin(rect);
        l.Label("True Levels Performance 0.1.0  /  "+(installed?"已挂接":"未挂接，请检查日志"));
        bool old=config.fast;
        l.CheckboxLabeled("重建连通区域时只枚举一次全图区域",ref config.fast);
        l.Label($"重建次数 {Scope.total}    复用次数 {Scope.reused}");
        l.Label($"最近一次 {Scope.last:F3} ms    平均 {Scope.sum/Math.Max(1,Scope.total):F3} ms");
        l.Label("从首次区域枚举到重建结束计时。未包括此前的脏区域生成。切换后自动清零。");
        if(l.ButtonText("清零统计") || old!=config.fast) Scope.Reset();
        l.End();
    }
}
internal static class Scope {
    [ThreadStatic] static Pass<Region> pass;
    [ThreadStatic] static int depth;
    [ThreadStatic] static long start;
    internal static long total,reused;
    internal static double last,sum;
    internal static void Reset(){total=reused=0;last=sum=0;}
    public static void Start(out bool __state){
        __state=true;
        depth++;
        (pass??=new Pass<Region>()).Begin(Extension.config.fast);
    }
    public static void Finish(bool __state, Exception __exception){
        if(!__state)return;
        if(--depth==0 && pass.Calls==2 && __exception==null){
            last=(Clock.GetTimestamp()-start)*1000.0/Clock.Frequency;
            total++;sum+=last;
            if(pass.Used)reused++;
        }
        pass.End();
    }
    public static IEnumerable<Region> Read(RegionGrid grid){
        if(depth!=1)return grid.AllRegions;
        if(pass.Calls==0)start=Clock.GetTimestamp();
        return pass.Read(grid,()=>grid.AllRegions);
    }
    public static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions){
        var get=AccessTools.PropertyGetter(typeof(RegionGrid),"AllRegions");
        var code=instructions.ToList();
        var call=code.Single(x=>x.Calls(get));
        call.opcode=OpCodes.Call;
        call.operand=AccessTools.Method(typeof(Scope),nameof(Read));
        return code;
    }
}
