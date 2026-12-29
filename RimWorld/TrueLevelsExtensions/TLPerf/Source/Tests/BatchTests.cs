using System;
using System.Linq;
using System.Collections.Generic;
using TLPerf;
internal static class BatchTests {
 internal static void Run(Action<bool> check){
  foreach(int limit in new[]{1,4,12,32,64}){
   var q=new Budget<int>();var seen=new List<int>();
   int peak=0,last=0;
   for(int i=0;i<200;i++)if(!q.Delay(i,0,limit))seen.Add(i);
   for(int tick=0;tick<=201;tick++){
    q.Drain(tick,limit,true,_=>RouteState.Run,(i,r)=>seen.Add(i));
    peak=Math.Max(peak,seen.Count-last);last=seen.Count;
    check(peak<=limit);
    if(q.Count==0){check(tick==199/limit);Console.WriteLine($"200 / limit {limit}: peak={peak}, last tick={tick}");break;}
   }
   check(seen.SequenceEqual(Enumerable.Range(0,200)));
  }
  for(int i=0;i<16;i++){
   var s=Guard.Decide((i&1)!=0,(i&2)!=0,(i&4)!=0,(i&8)!=0);
   check(s==((i&7)!=4?RouteState.Skip:i==4?RouteState.Retry:RouteState.Run));
  }
  var queue=new Budget<int>();
  for(int i=0;i<7;i++)queue.Delay(i,1,1);
  var calls=new List<int>();
  queue.Drain(2,1,true,i=>i==1?RouteState.Skip:i==2?RouteState.Retry:RouteState.Run,(i,r)=>calls.Add(r?i:-i));
  check(calls.SequenceEqual(new[]{-2,3}));
  check(queue.Delay(7,2,1));
  queue.Drain(2,1,false,i=>RouteState.Run,(i,r)=>calls.Add(i));
  check(queue.Count==0 && calls.SequenceEqual(new[]{-2,3,4,5,6,7}));
  var a=new Budget<int>();var b=new Budget<int>();
  check(!a.Delay(1,1,1)&&a.Delay(2,1,1)&&!b.Delay(3,1,1));
  a.Drain(2,1,true,i=>RouteState.Run,(i,r)=>check(a.Delay(4,2,1)));
  check(a.Count==1);
 }
}
