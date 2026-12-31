using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using AsAboveSoBelow;
using RimWorld;
using Verse;
using UnityEngine;
[assembly: AssemblyVersion("0.5.0.0")]
namespace Allen.AASBPerf;

public sealed class Options:ModSettings {
 public bool watch=true,region=true,shots=true,draw=false,log=false;
 public override void ExposeData(){
  Scribe_Values.Look(ref watch,"watch",true);
  Scribe_Values.Look(ref region,"region",true);
  Scribe_Values.Look(ref shots,"shots",true);
  Scribe_Values.Look(ref draw,"draw",false);
  Scribe_Values.Look(ref log,"log",false);
 }
}
public sealed class Entry:Mod {
 internal static Options O;
 public Entry(ModContentPack pack):base(pack){ O=GetSettings<Options>(); }
 public override string SettingsCategory()=>"AASBPerf 0.5";
 public override void DoSettingsWindowContents(Rect rect){
  var l=new Listing_Standard();l.Begin(rect);
  l.Label(Hooks.status);
  l.CheckboxLabeled("卡住检测：玩家短路与单次扫描空间索引",ref O.watch);
  l.CheckboxLabeled("区域重建：批量初始化连通分组（重启生效）",ref O.region);
  l.CheckboxLabeled("远程战斗：提前排除同层目标（含 CE）",ref O.shots);
  l.CheckboxLabeled("下层渲染：封闭楼层快速查询（实验，重启生效）",ref O.draw);
  l.CheckboxLabeled("启用命中计数和每 3600 tick 日志",ref O.log);
  if(Hooks.enabled && l.ButtonText("输出 AASB 寻路、渲染和补丁统计到日志")) Hooks.Report();
  l.End();
 }
}
[StaticConstructorOnStartup]
public static class Boot {static Boot(){Hooks.Start();}}
public static class Hooks {
 internal static string status="AASBPerf 未启用";
 internal static bool enabled;
 static long player,indexed,shotHits,maskHits,fills;
 static Harmony h=new Harmony("allen.aasbperf");
 static HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(Hooks),name);
 public static void Start(){
  if(typeof(ABBands).Module.ModuleVersionId.ToString()!="e4f08b0d-c93a-4bf0-953d-ac2ef50caf89"){
   status="AASB 构建不同，已跳过优化";Log.Warning("[AASBPerf] "+status);return;
  }
  enabled=true;status="已挂接：";
  Add(typeof(ABStuckWatchdog),"Tick","检测",nameof(Begin),nameof(WatchIL),nameof(End));
  if(Entry.O.region)Add(typeof(ABBandComponents),"Flood","区域",null,nameof(FloodIL));
  Add(typeof(ABCombatV2),"OwnsPair","战斗",nameof(Shots));
  if(Entry.O.draw)Add(typeof(ABStackedReach),"AnyReached","渲染",nameof(Draw));
  Log.Message("[AASBPerf 0.5] "+status);
 }
 static void Add(Type type,string name,string label,string pre=null,string il=null,string post=null){
  try{
   var m=AccessTools.Method(type,name)??throw new MissingMethodException(name);
   h.Patch(m,prefix:pre==null?null:Hook(pre),postfix:post==null?null:Hook(post),transpiler:il==null?null:Hook(il));
   status+=label+" ";
  }catch(Exception e){Log.Warning("[AASBPerf] "+label+" 跳过 "+e);}
 }
 internal static void Report(){
  try{Log.Message($"[AASBPerf 0.5] {status} player={player}, indexed={indexed}, fills={fills}, sameBand={shotHits}, mask={maskHits}\n"+ABPerfStats.PathReport()+"\n"+ABPerfStats.RenderReport());}
  catch(Exception e){Log.Warning("[AASBPerf] "+e.Message);}
 }
 static readonly List<KeyValuePair<Building_Door,Building_Door>> pairs=new();
 static readonly Grid grid=new();
 static Map owner;
 static bool usable;
 static void Begin(){
  owner=null;usable=false;
  if(Entry.O.log && Find.TickManager!=null && Find.TickManager.TicksGame%3600==0)Report();
 }
 static void End(){owner=null;pairs.Clear();}
 public static IEnumerable<CodeInstruction> WatchIL(IEnumerable<CodeInstruction> instructions){
  var c=new List<CodeInstruction>(instructions);
  int i=c.FindIndex(x=>x.Calls(AccessTools.Method(typeof(ABWormhole),"NearAnyAnchor")));
  if(i<3 || !c[i-3].IsLdloc() || !c[i-2].Calls(AccessTools.PropertyGetter(typeof(Thing),"Position")) || c[i-1].opcode!=OpCodes.Ldc_I4_8 || c[i].labels.Count!=0 || c[i+1].opcode.FlowControl!=FlowControl.Cond_Branch || !Equals(c[i-3].operand,c[i+2].operand))throw new InvalidOperationException("Watch IL");
  c[i].operand=AccessTools.Method(typeof(Hooks),nameof(Near));
  c.Insert(i,new CodeInstruction(c[i-3].opcode,c[i-3].operand));
  return c;
 }
 static bool Near(Map map,IntVec3 cell,int radius,Pawn pawn){
  if(!Entry.O.watch||radius!=8)return ABWormhole.NearAnyAnchor(map,cell,radius);
  if(pawn.Faction==Faction.OfPlayer){if(Entry.O.log)player++;return true;}
  if(owner!=map){
   owner=map;usable=false;
   int count=ABWormhole.PairCount(map);
   if(count>=16){
    pairs.Clear();ABWormhole.CollectPairs(map,pairs);
    if(pairs.Count==count){
     grid.Clear();
     foreach(var p in pairs){var a=p.Key.Position;var b=p.Value.Position;grid.Add(a.x,a.z);grid.Add(b.x,b.z);}
     usable=true;
    }
   }
  }
  if(!usable)return ABWormhole.NearAnyAnchor(map,cell,radius);
  if(Entry.O.log)indexed++;
  return grid.Near(cell.x,cell.z);
 }
 public static IEnumerable<CodeInstruction> FloodIL(IEnumerable<CodeInstruction> instructions){
  var c=new List<CodeInstruction>(instructions);
  var ops="ldc.i4.0 stloc.s br.s nop ldarg.2 ldloc.s ldc.i4.m1 stelem.i4 nop ldloc.s ldc.i4.1 add stloc.s ldloc.s ldarg.2 ldlen conv.i4 clt stloc.s ldloc.s brtrue.s".Split(' ');
  int i=4;
  if(c.Count<27||c[3].opcode!=OpCodes.Stloc_0||!c[26].Calls(AccessTools.Method(typeof(List<int>),"Clear")))throw new InvalidOperationException("Flood start");
  for(int j=0;j<ops.Length;j++){
   var x=c[i+j];
   if(x.opcode.Name!=ops[j]||x.blocks.Count!=0)throw new InvalidOperationException("Flood IL "+j);
  }
  // Keep the original labels. Only remove a self-contained initialization loop.
  for(int j=i;j<i+ops.Length;j++){
   foreach(var label in c[j].labels)
    for(int k=0;k<c.Count;k++)
     if((k<i||k>=i+ops.Length)&&(Equals(c[k].operand,label)||c[k].operand is Label[] ls&&Array.IndexOf(ls,label)>=0))throw new InvalidOperationException("External jump");
   c[j].opcode=OpCodes.Nop;c[j].operand=null;
  }
  c[i].opcode=OpCodes.Ldarg_2;c[i+1].opcode=OpCodes.Call;c[i+1].operand=AccessTools.Method(typeof(Hooks),nameof(Fill));
  return c;
 }
 static void Fill(int[] a){Array.Fill(a,-1);if(Entry.O.log)fills++;}
 static bool Shots(Verb __0,IntVec3 __1,LocalTargetInfo __2,ref bool __result){
  if(!Entry.O.shots||__0?.caster is not Thing t||!t.Spawned||!__2.IsValid)return true;
  var m=t.Map;
  if(m==null||(__2.HasThing&&__2.Thing.Map!=m))return true;
  var b=ABBands.CompOf(m);
  if(b==null||!b.Banded||b.BandOf(__1)!=b.BandOf(__2.Cell))return true;
  if(Entry.O.log)shotHits++;
  __result=false;return false;
 }
 static bool Draw(int __0,CellRect __1,ref bool __result,ulong[][] ___reached,int[] ___reachedMinZ,int ___maskX0,int ___maskX1,int ___maskZ0,int ___maskZ1,int ___words){
  if(___reached==null||(uint)__0>=(uint)___reached.Length||(uint)__0>=(uint)ABStackedReach.Rect.Length||!ABStackedReach.Rect[__0].Overlaps(__1))return true;
  int z=___reachedMinZ[__0];
  if(!Grid.Query(___reached[__0],___words,Math.Max(__1.minX,___maskX0),Math.Min(__1.maxX,___maskX1),Math.Max(__1.minZ-z,___maskZ0),Math.Min(__1.maxZ-z,___maskZ1),out bool found))return true;
  __result=found;if(Entry.O.log)maskHits++;return false;
 }
}


