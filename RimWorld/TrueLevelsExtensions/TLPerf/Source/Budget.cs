using System;
using System.Collections.Generic;
namespace TLPerf;
internal enum RouteState { Skip, Retry, Run }
internal static class Guard {
 internal static RouteState Decide(bool cancelled,bool done,bool same,bool valid) =>
   cancelled||done||!same?RouteState.Skip:valid?RouteState.Run:RouteState.Retry;
}
internal sealed class Budget<T> {
 readonly Queue<(T item,int tick)> q=new();
 int tick,used;
 internal int Count=>q.Count;
 void Begin(int now){if(tick!=now){tick=now;used=0;}}
 internal bool Delay(T item,int now,int limit){
  Begin(now);
  if(q.Count==0 && used<limit){used++;return false;}
  q.Enqueue((item,now));return true;
 }
 internal void Drain(int now,int limit,bool on,Func<T,RouteState> check,Action<T,bool> execute){
  Begin(now);
  int remaining=q.Count;
  while(remaining-->0){
   var entry=q.Peek();
   if(on && now==entry.tick)break;
   var state=check(entry.item);
   if(on && state==RouteState.Run && used>=limit)break;
   q.Dequeue();
   if(state==RouteState.Skip)continue;
   if(state==RouteState.Run)used++;
   execute(entry.item,state==RouteState.Run);
  }
 }
}
