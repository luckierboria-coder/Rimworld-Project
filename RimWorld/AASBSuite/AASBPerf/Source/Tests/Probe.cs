using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Loader;
using Allen.AASBPerf;
using HarmonyLib;
using AsAboveSoBelow;
class Probe{
 static void Main(string[] args){
 AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{
 foreach(var d in new[]{Path.GetDirectoryName(args[1]),args[0]+@"\Mods\Harmony\1.7\Assemblies",args[0]+@"\Mods\3776015553\1.7\Assemblies",args[0]}){
 var f=Path.Combine(d,n.Name+".dll");if(File.Exists(f))return ctx.LoadFromAssemblyPath(f);}
 return null;};
 Test();Patch();
 }
 static void Test(){
 Random r=new(17);Grid grid=new();var list=new List<(int x,int z)>();
 for(int i=0;i<100;i++){
 list.Clear();grid.Clear();for(int k=0;k<i*2;k++){var p=(r.Next(300),r.Next(400));list.Add(p);grid.Add(p.Item1,p.Item2);}
 for(int k=0;k<1000;k++){
 int x=r.Next(300),z=r.Next(400);if(grid.Near(x,z)!=list.Exists(p=>(x-p.x)*(x-p.x)+(z-p.z)*(z-p.z)<=64))throw new Exception("radius");
 }}
 grid.Clear();grid.Add(16,16);if(!grid.Near(8,16)||grid.Near(8,17))throw new Exception();
 var bits=new ulong[96];
 for(int i=0;i<100000;i++){
 Array.Clear(bits);for(int k=0;k<i%20;k++)bits[r.Next(96)]|=1UL<<r.Next(64);
 int a=r.Next(192),b=Math.Min(191,a+r.Next(20)),c=r.Next(32),d=r.Next(c,32);
 bool ok=Grid.Query(bits,3,a,b,c,d,out bool found);
 if(ok!=(a/64==b/64))throw new Exception("fallback");
 if(!ok)continue;
 bool brute=false;for(int z=c;z<=d;z++)for(int x=a;x<=b;x++)brute|=(bits[z*3+x/64]&(1UL<<x))!=0;
 if(brute!=found)throw new Exception("mask");
 }
 Console.WriteLine("Grid=100000+2 Mask=100000 PASS");
 }
 static void Bench(){
 var t=typeof(ABStackedReach);
 void Set(string field,object val)=>AccessTools.Field(t,field).SetValue(null,val);
 var mask=new ulong[320*5];Set("reached",new[]{mask});Set("words",5);Set("maskX0",0);Set("maskX1",299);Set("maskZ0",0);Set("maskZ1",299);
 ABStackedReach.Rect[0]=new Verse.CellRect(0,0,300,300);
 var test=(Func<int,Verse.CellRect,bool>)AccessTools.Method(t,"AnyReached").CreateDelegate(typeof(Func<int,Verse.CellRect,bool>));
 var rects=new Verse.CellRect[16];
 for(int i=0;i<16;i++)rects[i]=new Verse.CellRect(i*17,2,17,17);
 foreach(int pct in new[]{0,5,100}){var rnd=new Random(33);Array.Clear(mask);for(int k=0;k<mask.Length*64;k++)if(rnd.Next(100)<pct)mask[k/64]|=1UL<<k;Console.Write(pct+"% ");for(int i=0;i<4;i++){
 int n=0;var sw=System.Diagnostics.Stopwatch.StartNew();
 for(int j=0;j<1000000;j++)if(test(0,rects[j&15]))n++;
 Console.Write($" {sw.ElapsedMilliseconds}ms/{n}");
 }
 Console.WriteLine();}
 }
 static void Patch(){
 AccessTools.Field(typeof(Entry),"O").SetValue(null,new Options());
 Bench();
 var h=new Harmony("probe");
 foreach(var item in new[]{(typeof(ABStuckWatchdog),"Tick","Begin","WatchIL","End"),(typeof(ABBandComponents),"Flood",null,"FloodIL",null),(typeof(ABCombatV2),"OwnsPair","Shots",null,null),(typeof(ABStackedReach),"AnyReached","Draw",null,null)}){
 HarmonyMethod F(string s)=>s==null?null:new HarmonyMethod(typeof(Hooks),s);
 var method=AccessTools.Method(item.Item1,item.Item2);
 h.Patch(method,F(item.Item3),F(item.Item5),F(item.Item4));Console.WriteLine(item.Item2+" patched");if(item.Item2=="AnyReached")Bench();
 }
 }
}


