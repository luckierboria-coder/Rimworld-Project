using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;
using Verse.AI;
using TrueLevels;
namespace TLPerf;
internal static class Dispatch {
 static Options C=>Extension.cfg;
 static bool Active=>C.enabled&&C.batch;
 static readonly ConditionalWeakTable<PathFinder,Budget<Ticket>> queues=new();
 [ThreadStatic] static PathRequest replay;
 internal static string status;
 internal static long delayed,sent,skipped,retry;
 internal static int peak;
 internal static void Reset(){delayed=sent=skipped=retry=peak=0;}
 internal static string Counts=>$"排队 {delayed}   派发 {sent}   跳过 {skipped}   失效 {retry}   峰值 {peak}";
 readonly struct Ticket {
  internal readonly PathRequest r;
  readonly Pawn p;
  readonly Job job;
  readonly Map map;
  readonly IntVec3 start,end;
  readonly int created;
  internal Ticket(PathRequest request,Pawn pawn,Map m){
   r=request;p=pawn;job=p.CurJob;map=m;start=r.Start;end=r.Target.Cell;created=r.TickStart;
  }
  internal RouteState Check(){
   if(r.Cancelled||r.ResultIsReady)return RouteState.Skip;
   bool same=r.TickStart==created && r.TraverseParms.pawn==p && r.Start==start &&
       !r.Target.HasThing && r.Target.Cell==end;
   return Guard.Decide(false,false,same,p.Spawned && p.Map==map && p.CurJob==job &&
       !p.Dead && p.Position==start && r.Target.IsValid && end.InBounds(map));
  }
 }
 internal static void Install(){
  status=Extension.Install("dispatch",h=>{
   var gate=new HarmonyMethod(typeof(Dispatch),nameof(Submit)){priority=Priority.First,before=new[]{"TrueLevels.Mod"}};
   var drain=new HarmonyMethod(typeof(Dispatch),nameof(Tick)){priority=Priority.First,before=new[]{"TrueLevels.Mod"}};
   var push=AccessTools.DeclaredMethod(typeof(PathFinder),"PushRequest",new[]{typeof(PathRequest)});
   if(push==null||push.ReturnType!=typeof(void))throw new InvalidOperationException("PushRequest signature");
   h.Patch(AccessTools.DeclaredMethod(typeof(PathFinder),"PathFinderTick"),prefix:drain);
   h.Patch(push,prefix:gate);
  });
 }
 public static bool Submit(PathFinder __instance,Map ___map,PathRequest __0){
  if(!Active || __0==null || ReferenceEquals(replay,__0) || __0.Cancelled || __0.ResultIsReady ||
     __0.customizer!=null || __0.Target.HasThing || !__0.Target.IsValid || __0.TickStart>GenTicks.TicksGame)return true;
  var pawn=__0.TraverseParms.pawn;
  if(pawn==null || !pawn.Spawned || pawn.Map!=___map || pawn.CurJob==null || pawn.Position!=__0.Start ||
     !LevelSight.OnDifferentLevels(___map,__0.Start,__0.Target.Cell,out _,out _))return true;
  var q=queues.GetValue(__instance,static _=>new Budget<Ticket>());
  if(!q.Delay(new Ticket(__0,pawn,___map),GenTicks.TicksGame,C.limit))return true;
  if(C.stats){delayed++;peak=Math.Max(peak,q.Count);}
  return false;
 }
 public static void Tick(PathFinder __instance){
  if(!queues.TryGetValue(__instance,out var q)||q.Count==0)return;
  q.Drain(GenTicks.TicksGame,C.limit,Active,static t=>{
   var s=t.Check();if(C.stats && s==RouteState.Skip)skipped++;return s;
  },(t,run)=>{
   if(!run){if(C.stats)retry++;t.r.Resolve(null);return;}
   var old=replay;
   try{replay=t.r;__instance.PushRequest(t.r);if(C.stats)sent++;}
   finally{replay=old;}
  });
  if(C.stats)Meter.Flush();
 }
}
