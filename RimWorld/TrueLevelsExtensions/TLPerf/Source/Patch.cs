using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;
using TrueLevels;
using UnityEngine;
using Clock=System.Diagnostics.Stopwatch;
using E=TrueLevels.Building_Elevator;

namespace TLPerf;
public sealed class Options:ModSettings {
    public bool redraw=false,trim=false; public int frames=6; public bool batch=false; public int limit=12; public bool heat=false,idle=false; public bool incremental=false,verify=false; public bool gas=false,stairs=false; public bool enabled=true,fast=true,paths=true,lifts=true,stats=false,logs=false;
    public override void ExposeData(){
        Scribe_Values.Look(ref redraw,"redraw",false); Scribe_Values.Look(ref trim,"trim",false); Scribe_Values.Look(ref frames,"frames",6); frames=Math.Clamp(frames,2,12); Scribe_Values.Look(ref batch,"batch",false); Scribe_Values.Look(ref limit,"limit",12); limit=Math.Clamp(limit,1,64); Scribe_Values.Look(ref heat,"floorOffset",false); Scribe_Values.Look(ref idle,"idleCar",false); Scribe_Values.Look(ref incremental,"incremental",false); Scribe_Values.Look(ref verify,"verifyIndex",false); Scribe_Values.Look(ref gas,"gasRuns",false); Scribe_Values.Look(ref stairs,"stairsTable",false); Scribe_Values.Look(ref enabled,"enabled",true);
        Scribe_Values.Look(ref fast,"reuseRegions",true);
        Scribe_Values.Look(ref paths,"pruneEndpoints",true);
        Scribe_Values.Look(ref lifts,"liftBase",true);
        Scribe_Values.Look(ref stats,"collectStats",false);
        Scribe_Values.Look(ref logs,"logSummary",false);
    }
}
public sealed class Extension:Mod {
    internal static Options cfg;
    static string regions,paths,lifts;
    internal static string Install(string key,Action<Harmony> apply){
        var h=new Harmony("allen.tlperf."+key);
        try { apply(h); return "已挂接"; }
        catch(Exception ex){
            h.UnpatchAll(h.Id);
            var reason=ex.GetBaseException().Message;
            if(cfg.logs)Log.Warning("[TLPerf] "+key+" disabled: "+reason);
            return "不可用 "+reason.Substring(0,Math.Min(reason.Length,48));
        }
    }
    static HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(Scope),name);
    public Extension(ModContentPack content):base(content){
        cfg=GetSettings<Options>();
        var t=typeof(CrossLevelPathing);
        regions=Install("scan",h=>{
            var ensure=AccessTools.DeclaredMethod(t,"EnsureIslands",new[]{typeof(Map),typeof(LevelPortals)});
            var flood=AccessTools.DeclaredMethod(t,"Flood",new[]{typeof(Map),typeof(Dictionary<Region,int>),typeof(bool)});
            if(ensure==null || flood==null || PatchProcessor.GetOriginalInstructions(ensure).Count(x=>x.Calls(flood))!=2)
                throw new InvalidOperationException("Unsupported pathfinder");
            h.Patch(ensure,prefix:Hook(nameof(Scope.Start)),finalizer:Hook(nameof(Scope.Finish)));
            h.Patch(flood,transpiler:Hook(nameof(Scope.Replace)));
        });
        paths=Install("paths",h=>h.Patch(AccessTools.DeclaredMethod(t,"Remaining"),
            transpiler:Hook(nameof(Scope.Prune))));
        lifts=Install("lifts",h=>{
            h.Patch(AccessTools.PropertyGetter(typeof(E),"Base"),prefix:Hook(nameof(Scope.Base)));
            h.Patch(AccessTools.PropertyGetter(typeof(E),"IsBase"),prefix:Hook(nameof(Scope.IsBottom)));
        });
        Index.Install();Extra.Install();LocalHooks.Install();Dispatch.Install();Display.Install(); Meter.Reset(); Report();
    }
    static void Report(){
        if(cfg.logs)Log.Message($"[TLPerf 0.7.0] index={cfg.incremental}/{Index.status} verify={cfg.verify} heat={cfg.heat} idle={cfg.idle} batch={cfg.batch}/{cfg.limit} redraw={cfg.redraw}/{cfg.frames} trim={cfg.trim} master={cfg.enabled} regions={cfg.fast}/{regions} paths={cfg.paths}/{paths} lifts={cfg.lifts}/{lifts} gas={cfg.gas}/{Extra.gas} stairs={cfg.stairs}/{Extra.stairs} stats={cfg.stats}");
    }
    Vector2 scroll;
    public override string SettingsCategory()=>"True Levels Performance";
    public override void DoSettingsWindowContents(Rect rect){
        var view=new Rect(0,0,rect.width-24f,1250f);
        Widgets.BeginScrollView(rect,ref scroll,view);
        var l=new Listing_Standard();l.Begin(view);
        l.Label("True Levels Performance    0.7.0");
        var before=(cfg.enabled,cfg.fast,cfg.paths,cfg.lifts,cfg.gas,cfg.stairs,cfg.incremental,cfg.verify,cfg.heat,cfg.idle,cfg.batch,cfg.limit,cfg.redraw,cfg.trim,cfg.frames,cfg.stats,cfg.logs);
        l.CheckboxLabeled("优化总开关（不影响统计、日志及各单项设置）",ref cfg.enabled);
        l.CheckboxLabeled("重建时复用区域列表  ·  "+regions,ref cfg.fast);
        l.CheckboxLabeled("跳过无收益的楼梯端点距离计算  ·  "+paths,ref cfg.paths);
        l.CheckboxLabeled("简化电梯底座查找  ·  "+lifts,ref cfg.lifts);
        l.CheckboxLabeled("增量区域索引（实验） · "+Index.status,ref cfg.incremental);
        l.CheckboxLabeled("每次对照原扫描（仅验证用）",ref cfg.verify);
        l.CheckboxLabeled("楼板传热坐标复用 · "+LocalHooks.warmth,ref cfg.heat);
        l.CheckboxLabeled("空闲升降梯井道检查复用 · "+LocalHooks.idle,ref cfg.idle);
        l.CheckboxLabeled("跨层固定格请求分批（实验） · "+Dispatch.status,ref cfg.batch);
        l.Label($"每张地图每 Tick 的请求限额 {cfg.limit}");
        cfg.limit=Math.Clamp((int)Math.Round(l.Slider(cfg.limit,1f,64f)),1,64);
        l.CheckboxLabeled("静止镜头延长下层画面复用 · "+Display.frames,ref cfg.redraw);
        l.Label($"下层重绘间隔 {cfg.frames} 帧（不低于 True Levels 设置）");
        cfg.frames=Math.Clamp((int)Math.Round(l.Slider(cfg.frames,2f,12f)),2,12);
        l.CheckboxLabeled("回收闲置下层快照 · "+Display.memory,ref cfg.trim);
        l.CheckboxLabeled("气体地形分段扫描  ·  "+Extra.gas,ref cfg.gas);
        l.CheckboxLabeled("楼梯端点距离表  ·  "+Extra.stairs,ref cfg.stairs);
        l.CheckboxLabeled("采集性能统计 · "+Extra.time,ref cfg.stats);
        l.CheckboxLabeled("输出 TLPerf 日志（设置变更及限频统计）",ref cfg.logs);
        if(before!=(cfg.enabled,cfg.fast,cfg.paths,cfg.lifts,cfg.gas,cfg.stairs,cfg.incremental,cfg.verify,cfg.heat,cfg.idle,cfg.batch,cfg.limit,cfg.redraw,cfg.trim,cfg.frames,cfg.stats,cfg.logs)){
            Display.Rearm();Index.Drop();LocalHooks.Invalidate();Meter.Reset();Report();
        }
        if(cfg.stats){
            l.Label($"重建 {Meter.total} 次，复用 {Meter.reused} 次，平均 {Meter.Average:F3} ms");
            l.Label($"底座快速查询 {Meter.lift} 次，端点比较 {Meter.ends} 次");
            l.Label("计时从首次枚举到重建结束。设置变更自动清零。");
            l.Label("次数/均值 ms  "+Extra.Summary); l.Label($"气体扫描 {Extra.scans} 次，回退 {Extra.back} 次");
            l.Label($"索引复用 {Index.hits}  校验 {Index.checks}  停用 {Index.errors}");
            l.Label($"楼板坐标复用 {LocalHooks.heatHits} 次，空梯检查复用 {LocalHooks.liftHits} 次");
            l.Label(Dispatch.Counts);l.Label(Display.Counts);
            if(l.ButtonText("清零统计")){Meter.Reset();Index.hits=Index.checks=0;}
        }
        l.Label("统计和日志均开启时，每 60 秒最多输出一次活动摘要。");
        l.End();Widgets.EndScrollView();
    }
}
internal static class Meter {
    internal static long total,reused,lift,ends,next;
    internal static double sum;
    internal static double Average=>sum/Math.Max(1,total);
    internal static void Reset(){Display.Reset();Dispatch.Reset();LocalHooks.heatHits=LocalHooks.liftHits=0;Extra.Reset();total=reused=lift=ends=0;sum=0;next=Clock.GetTimestamp()+60*Clock.Frequency;}
    internal static void Flush(){
        if(!Extension.cfg.logs || !Extension.cfg.stats)return;
        long now=Clock.GetTimestamp();
        if(!Rules.Due(Extension.cfg.logs,Extension.cfg.stats,now,next))return;
        next=now+60*Clock.Frequency;
        Log.Message($"[TLPerf] index={Index.hits}/{Index.checks}/{Index.errors} heat_hits={LocalHooks.heatHits} idle_hits={LocalHooks.liftHits} {Dispatch.Counts} {Display.Counts} rebuilds={total} reuse={reused} avg_ms={Average:F3} endpoint_checks={ends} lift_fast={lift} gas_fallback={Extra.back} {Extra.Summary}");
    }
}
internal static class Scope {
    [ThreadStatic] static Pass<Region> pass;
    [ThreadStatic] static int depth;
    [ThreadStatic] static long start;
    [ThreadStatic] static Map current;
    static Options C=>Extension.cfg;
    public static void Start(Map __0,out bool __state){
        __state=depth>0 || Index.Active || C.stats || (C.enabled && C.fast);
        if(!__state)return;
        if(depth++==0)current=__0;
        (pass??=new Pass<Region>()).Begin(C.enabled && C.fast);
    }
    public static void Finish(bool __state,Exception __exception){
        if(!__state)return;
        bool record=--depth==0 && C.stats && pass.Calls==2 && __exception==null;
        if(record){
            Meter.total++;Meter.sum+=(Clock.GetTimestamp()-start)*1000.0/Clock.Frequency;
            if(pass.Used)Meter.reused++;
        }
        if(depth==0)current=null;
        pass.End();
        if(record)Meter.Flush();
    }
    public static IEnumerable<Region> Read(RegionGrid grid){
        if(depth!=1)return grid.AllRegions;
        if(C.stats && pass.Calls==0)start=Clock.GetTimestamp();
        return pass.Read(grid,()=>Index.Read(current,grid));
    }
    public static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions){
        var get=AccessTools.PropertyGetter(typeof(RegionGrid),"AllRegions");
        var code=instructions.ToList();
        var call=code.Single(x=>x.Calls(get));
        call.opcode=OpCodes.Call;
        call.operand=AccessTools.Method(typeof(Scope),nameof(Read));
        return code;
    }
    public static bool Base(E __instance,ref E __result){
        if(!C.enabled || !C.lifts || !__instance.Spawned)return true;
        __result=Rules.Bottom(__instance,__instance.Level,static (car,level)=>car.SegmentOn(level));
        if(C.stats){Meter.lift++;Meter.Flush();}
        return false;
    }
    public static bool IsBottom(E __instance,ref bool __result){
        if(!C.enabled || !C.lifts || !__instance.Spawned)return true;
        __result=__instance.SegmentOn(__instance.Level-1)==null;
        if(C.stats){Meter.lift++;Meter.Flush();}
        return false;
    }
    public static float Bound(float best){
        if(C.stats && (++Meter.ends & 1023)==0)Meter.Flush();
        return Rules.Limit(C.enabled && C.paths,best);
    }
    // Match only the endLeast[i] < MaxValue check immediately preceding
    // best = Min(best, Walk(...) + endLeast[i]). Fail closed on changed IL.
    public static IEnumerable<CodeInstruction> Prune(IEnumerable<CodeInstruction> instructions){
        var a=instructions.ToList();
        var cost=AccessTools.Field(typeof(CrossLevelPathing),"endLeast");
        var min=AccessTools.Method(typeof(Math),"Min",new[]{typeof(float),typeof(float)});
        var walk=AccessTools.Method(typeof(CrossLevelPathing),"Walk");
        int i=Enumerable.Range(3,a.Count-6).Single(k=>a[k].opcode==OpCodes.Ldc_R4 &&
            a[k].operand is float f && f==float.MaxValue && a[k-1].opcode==OpCodes.Ldelem_R4 &&
            a[k-3].LoadsField(cost) && (a[k+1].opcode==OpCodes.Bge_Un_S || a[k+1].opcode==OpCodes.Bge_Un)
            && a[k+2].IsLdloc());
        var arg=a[i+2];
        int j=a.FindIndex(i+3,x=>x.Calls(min));
        if(j<0 || j+1>=a.Count || !a[j+1].IsStloc() || arg.LocalIndex()!=a[j+1].LocalIndex()
            || !a.Skip(i+3).Take(j-i-3).Any(x=>x.Calls(walk)))throw new InvalidOperationException("Unexpected bound");
        a[i].opcode=arg.opcode;a[i].operand=arg.operand;
        a.Insert(i+1,new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Scope),nameof(Bound))));
        return a;
    }
}






