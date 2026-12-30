using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TrueLevels;
using Verse;
using UnityEngine;
using RimWorld;
using System.Diagnostics;
using E = TrueLevels.Building_Elevator;
namespace TLME;
public sealed class Extension:Mod {
 public Extension(ModContentPack mod):base(mod){
  new Harmony("allen.tlme.lift").PatchAll(typeof(Extension).Assembly);
 }
}
public sealed class HandLift:E {
 static readonly AccessTools.FieldRef<E,List<int>> QueueOf=AccessTools.FieldRefAccess<E,List<int>>("calls");
 public bool Complete=>Spawned && Base.def.defName=="TLME_Lift";
 static bool Person(Map m,IntVec3 c){
  if(!c.InBounds(m))return false;
  foreach(var t in c.GetThingList(m))
   if(t is Pawn p && p.RaceProps.Humanlike && !p.Dead && !p.Downed)return true;
  return false;
 }
 bool Occupied(E e){
  if(e!=null)foreach(var c in e.Interior)if(Person(Map,c))return true;
  return false;
 }
 bool Waiting(int floor){
  var e=SegmentOn(floor);
  return e!=null && e.FrontCells.Any(c=>Person(Map,c));
 }
 bool checkedLinks;
 protected override void Tick(){
  if(Spawned && def.defName=="TLME_Lift"){
   if(!checkedLinks){Entrance.CleanOldLinks(this);checkedLinks=true;}
   var q=QueueOf(this);
   if(q.Count>0 && !Drive.Permit(q,CarLevel,Moving,Occupied(SegmentOn(CarLevel)),Waiting))return;
  }
  base.Tick();
 }
 public override string GetInspectString(){
  if(!Complete)return "下方缺少人力木制升降梯底座";
  var b=(HandLift)Base; var q=QueueOf(b);
  var state=Moving?(b.Occupied(b.SegmentOn(CarLevel))||q.Any(b.Waiting)?"运行中":"等待人力"):"停靠";
  var step=Rotation.FacingCell;
  string side=step.x>0?"西":step.x<0?"东":step.z>0?"南":"北";
  return $"入口朝{side}\n人力升降梯  ·  {state}\n轿厢所在层 {CarLevel}    可达层 {string.Join(", ",Floors)}\n呼叫队列 {string.Join(", ",q)}";
 }
 public override IEnumerable<Gizmo> GetGizmos(){
  foreach(var g in base.GetGizmos()){
   if(g is Command_Action a && a.defaultLabel=="Call the car"){
    a.defaultLabel="拉绳召梯";a.defaultDesc="需要有人在入口或轿厢内。";
    a.action=()=>{if(Waiting(Level)||Occupied(SegmentOn(CarLevel)))Call(Level);else Messages.Message("请先派人到升降梯入口。",MessageTypeDefOf.RejectInput,false);};
   }
   yield return g;
  }
 }
 public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn){
  foreach(var o in base.GetFloatMenuOptions(selPawn)){
   if(o.Label.StartsWith("Take the elevator to level "))o.Label=o.Label.Replace("Take the elevator to level ","乘梯前往楼层 ").Replace("(no power)","(缺少底座)").Replace("(cannot reach its door)","(入口不可达)");
   yield return o;
  }
 }
}
[HarmonyPatch(typeof(E),"get_Powered")]
static class Available {
 static bool Prefix(E __instance,ref bool __result){
  if(__instance is not HandLift h)return true;
  __result=h.Complete;return false;
 }
}
[HarmonyPatch(typeof(E),"SegmentOn")]
static class Separate {
 static void Postfix(E __instance,ref E __result){
  if(__result!=null && (__instance is HandLift)!=(__result is HandLift))__result=null;
 }
}
[HarmonyPatch(typeof(E),"RunMotor")]
static class Quiet { static bool Prefix(E __instance)=>__instance is not HandLift; }
[HarmonyPatch(typeof(E),"Play")]
static class StopSound { static bool Prefix(E __instance)=>__instance is not HandLift; }




