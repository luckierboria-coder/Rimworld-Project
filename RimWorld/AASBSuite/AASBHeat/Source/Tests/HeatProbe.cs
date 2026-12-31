using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Loader;
using Allen.AASBHeat;
using HarmonyLib;
using AsAboveSoBelow;
class Probe{
 static void Main(string[] args){
 AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{
 foreach(var d in new[]{Path.GetDirectoryName(args[1]),args[0]+@"\Mods\Harmony\1.7\Assemblies",args[0]+@"\Mods\3776015553\1.7\Assemblies",args[0]}){
 var f=Path.Combine(d,n.Name+".dll");if(File.Exists(f))return ctx.LoadFromAssemblyPath(f);}
 return null;};
 Test();Patch();
 } static void Check(bool ok){if(!ok)throw new Exception("failed");}
 static void Test(){
 var r=new Random(45);
 for(int i=0;i<100000;i++){
  int a=r.Next(1,501),b=r.Next(1,501),f=r.Next(Math.Min(a,b)+1),holes=r.Next(10);
  float t=r.Next(-60,81),u=r.Next(-60,81),x=t,y=u;
  bool stairs=i%3==0,lo=i%7==0,hi=i%11==0;
  Exchange.Apply(ref x,ref y,a,b,lo,hi,f,holes,stairs);
  Check((!lo||x==t)&&(!hi||y==u)&&Math.Abs(x-y)<=Math.Abs(t-u)+.0001f);
  if(!lo&&!hi)Check(Math.Abs((double)a*(x-t)+(double)b*(y-u))<.02);
  double l=t,h=u;
  if(!lo&&!hi&&!stairs){double q=(u-t)*.0024*f;l+=q/a;h-=q/b;}
  double k=(stairs?.15:Math.Min(.15,holes*.03))*(h>l?.2:1);
  double delta=(l-h)*k;
  if(!lo)l-=delta*(hi?1:(double)b/(a+b));
  if(!hi)h+=delta*(lo?1:(double)a/(a+b));
  Check(Math.Abs(x-l)<.000025&&Math.Abs(y-h)<.000025);
 }
 Console.WriteLine("100000 mixed cases PASS");
 float low=30,high=10;
 Exchange.Apply(ref low,ref high,100,100,false,false,0,0,true);
 Check(low==28.5f&&high==11.5f);
 long start=GC.GetAllocatedBytesForCurrentThread();
 for(int j=0;j<1000000;j++){low=30;high=10;Exchange.Apply(ref low,ref high,100,100,false,false,100,0,false);}
 long deltaB=GC.GetAllocatedBytesForCurrentThread()-start;
 Console.WriteLine($"Floor {low} {high}, kernel alloc={deltaB}");
 }
 static void Patch(){
 System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Init).TypeHandle);
 foreach(var m in new[]{AccessTools.Method(typeof(Verse.RoomTempTracker),"ThinRoofEqualizationTempChangePerInterval"), AccessTools.Method(typeof(Verse.GenTemperature),"TryGetDirectAirTemperatureForCell",new[]{typeof(Verse.IntVec3),typeof(Verse.Map),typeof(float).MakeByRefType()})}){
 Check(Harmony.GetPatchInfo(m).Owners.Contains("allen.aasbheat"));Console.WriteLine(m.Name+" PASS");
 }
 }
}
