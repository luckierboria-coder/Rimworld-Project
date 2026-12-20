using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Verse;
using RimWorld;
using RimWorld.Planet;

namespace WD_MOPE;
internal static class Production {
 internal const string Id="allen.wdmope.production";
 internal sealed record Extra(ThingDef Product,float Units);
 internal sealed record Crop(ThingDef Source,TechLevel Level,Extra Bonus);
 internal static readonly Dictionary<ThingDef,List<Crop>> Crops=new();
 internal static readonly Dictionary<ThingDef,List<Extra>> Butcher=new();
 static readonly HashSet<ThingDef> Hides=new();
 static readonly Dictionary<PawnKindDef,int> MeatPerKill=new();
 static Func<WorldObjectDef,bool> IsFarm;
 static MethodInfo yieldMethod;
 static FieldInfo meat,kind,products;
 static Type farm,hunt,compat;
 internal static string Summary=>$"crops={Crops.Count}, secondary={Crops.Values.Count(v=>v.Any(c=>c.Bonus!=null))}, butcher={Butcher.Count}, hides={Hides.Count}";
 static bool FarmOn=>Expansion.Options?.farms==true;
 static bool HuntOn=>Expansion.Options?.hunting==true;
 static Type WD(string n)=>AccessTools.TypeByName("TSA_WorldDomination."+n)??throw new TypeLoadException(n);
 internal static void Bind(){
  if(Ranch.Current==null||Ranch.Minimum==null||Ranch.Medieval==null)throw new Exception("WTL/WD API unavailable");
  farm=WD("Outpost_Farming");hunt=WD("Outpost_Hunting");compat=WD("MedievalOverhaulHuntingCompat");
  IsFarm=AccessTools.Method(WD("Outpost_Production_Utils"),"IsFarmingOutpost").CreateDelegate<Func<WorldObjectDef,bool>>();
  yieldMethod=AccessTools.Method(WD("Outpost_Baselines"),"GetAnimalYieldPerKill");
  meat=yieldMethod.ReturnType.GetField("MeatCount",AccessTools.all);
  kind=WD("HuntingAnimalOption").GetField("Kind",AccessTools.all);
  products=WD("HuntingAnimalOption").GetField("Products",AccessTools.all);
  if(meat==null||kind==null||products==null)throw new Exception("Hunting API changed");
 }
 internal static void Install(){
  var h=new Harmony(Id);
  void Attach(Type type,string method,string patch,bool before){
   var hook=new HarmonyMethod(AccessTools.Method(typeof(Production),patch));
   h.Patch(AccessTools.Method(type,method),prefix:before?hook:null,postfix:before?null:hook);
  }
  try{
   Attach(farm,"GetProducibleOptions",nameof(FarmOptions),true);
   Attach(farm,"GetDeliveryItems",nameof(FarmDelivery),false);
   Attach(compat,"TryResolveProcessedLeather",nameof(KeepHide),true);
   Attach(hunt,"GetHuntingAnimalOptionsForTile",nameof(HuntOptions),false);
   Attach(hunt,"BuildHuntingDeliveryItems",nameof(HuntDelivery),false);
  }catch{h.UnpatchAll(Id);throw;}
 }
 static T Read<T>(object obj,string field)=>obj!=null && obj.GetType().GetField(field,AccessTools.all)?.GetValue(obj) is T v?v:default;
 static Extra Parse(object obj,bool plant){
  var d=Read<ThingDef>(obj,plant?"secondaryDrop":"thingDef");
  if(d==null||d.category!=ThingCategory.Item||d.MadeFromStuff||d.IsCorpse||d.stackLimit<1||d.GetCompProperties<CompProperties_Hatcher>()!=null)return null;
  var range=Read<IntRange>(obj,plant?"secondaryDropAmountRange":"amount");
  float chance=Read<float>(obj,plant?"secondaryDropChance":"chance");
  float units=(range.min*.5f+range.max*.5f)*Math.Clamp(chance,0,1);
  return float.IsFinite(units)&&units>0?new Extra(d,units):null;
 }
 internal static void Scan(IEnumerable<ThingDef> defs){
  Crops.Clear();Butcher.Clear();Hides.Clear();MeatPerKill.Clear();
  foreach(var d in defs){
   try{
    var p=d.plant;
    if(p?.harvestedThingDef!=null && p.Sowable){
     var product=p.harvestedThingDef;
     var ext=d.modExtensions?.FirstOrDefault(e=>e?.GetType().FullName=="MedievalOverhaul.SecondaryPlantDropExtension");
     var bonus=Parse(ext,true);
     if(bonus!=null && (bonus.Product==product || Ranch.Required(bonus.Product)>TechLevel.Medieval))bonus=null;
     if(!Crops.TryGetValue(product,out var sources))Crops[product]=sources=new();
     sources.Add(new Crop(d,(TechLevel)Math.Max((int)Ranch.Required(product),(int)Ranch.Required(d)),bonus));
    }
    if(d.race==null)continue;
    var hide=d.race.leatherDef;
    var c=hide?.comps?.FirstOrDefault(x=>x?.compClass?.FullName=="MedievalOverhaul.CompGenericHide");
    if(Read<int>(c,"leatherAmount")>0 && Read<ThingDef>(c,"leatherType")!=null)Hides.Add(hide);
    var add=d.modExtensions?.FirstOrDefault(e=>e?.GetType().FullName=="MedievalOverhaul.AdditionalButcherProducts");
    if(Read<IEnumerable>(add,"butcherOptions") is IEnumerable items)
      foreach(var item in items){
       var b=Parse(item,false); if(b==null || Ranch.Required(b.Product)>TechLevel.Medieval)continue;
       if(!Butcher.TryGetValue(d,out var list))Butcher[d]=list=new();
       list.Add(b);
      }
   }catch(Exception ex){Log.Warning("[WD-MOPE] Skipped / 跳过 "+d?.defName+" "+ex.Message);}
  }
  foreach(var entries in Crops.Values)entries.Sort((a,b)=>b.Source.plant.harvestYield.CompareTo(a.Source.plant.harvestYield));
 }
 static bool Allowed(ThingDef d){
  if(d==null)return false;
  var tech=Ranch.Required(d);
  return tech<=Ranch.Current()&&Ranch.Medieval(tech);
 }
 internal static Crop Select(ThingDef product){
  if(product==null||!Crops.TryGetValue(product,out var choices))return null;
  foreach(var c in choices){
   if(c.Level>Ranch.Current()||!Ranch.Medieval(c.Level))continue;
   var research=c.Source.plant.sowResearchPrerequisites;
   if(research!=null && research.Any(r=>r!=null&&!r.IsFinished))continue;
   return c;
  }
  return null;
 }
 static bool FarmOptions(WorldObject __0,ref List<ThingDef> __result){
  if(!FarmOn||__0?.def==null||!IsFarm(__0.def)||Current.Game==null)return true;
  __result=new List<ThingDef>(Crops.Count);
  foreach(var d in Crops.Keys)if(Select(d)!=null)__result.Add(d);
  return false;
 }
 internal static int Units(float cycles,float expected){
  double q=(double)cycles*expected;
  return !double.IsFinite(q)||q<=0?0:(int)Math.Min(int.MaxValue,Math.Floor(q+0.5));
 }
 internal static void Append(List<ThingDefCountClass> list,Extra b,float cycles){
  if(b==null||!Allowed(b.Product)||list.Any(x=>x.thingDef==b.Product))return;
  int count=Units(cycles,b.Units);
  if(count>0)list.Add(new ThingDefCountClass(b.Product,count));
 }
 static void FarmDelivery(ThingDef __1,ref List<ThingDefCountClass> __result){
  if(!FarmOn||__result==null||Current.Game==null)return;
  ApplyFarm(__1,ref __result);
 }
 internal static void ApplyFarm(ThingDef __1,ref List<ThingDefCountClass> __result){
  var source=Select(__1);
  if(source==null){__result=null;return;}
  if(source.Bonus==null || source.Source.plant.harvestYield<=0)return;
  var main=__result.FirstOrDefault(x=>x.thingDef==__1);
  if(main!=null)Append(__result,source.Bonus,main.count/source.Source.plant.harvestYield);
 }
 static bool KeepHide(ThingDef __0,ref bool __result){
  if(!HuntOn||__0==null||!Hides.Contains(__0))return true;
  __result=false;return false;
 }
 static void HuntOptions(IList __result){
  if(!HuntOn||__result==null)return;
  for(int i=__result.Count-1;i>=0;i--){
   var row=__result[i];var k=kind.GetValue(row) as PawnKindDef;
   var list=products.GetValue(row) as List<ThingDef>;
   if(!Allowed(k?.race)||list==null){__result.RemoveAt(i);continue;}
   list.RemoveAll(d=>!Allowed(d));
   if(list.Count==0){__result.RemoveAt(i);continue;}
   if(list.Contains(k.race.race.meatDef) && Butcher.TryGetValue(k.race,out var extras))
    foreach(var b in extras)if(Allowed(b.Product)&&!list.Contains(b.Product))list.Add(b.Product);
  }
 }
 static void HuntDelivery(PawnKindDef __0,ref List<ThingDefCountClass> __result){
  if(!HuntOn||__result==null)return;
  if(!Allowed(__0?.race)){__result=null;return;}
  __result.RemoveAll(x=>x==null||!Allowed(x.thingDef));
  if(__result.Count==0){__result=null;return;}
  if(!Butcher.TryGetValue(__0.race,out var extras))return;
  var meatRow=__result.FirstOrDefault(x=>x.thingDef==__0.race.race.meatDef);
  if(meatRow==null)return;
  if(!MeatPerKill.TryGetValue(__0,out int units))
   MeatPerKill[__0]=units=(int)meat.GetValue(yieldMethod.Invoke(null,new object[]{__0}));
  if(units<=0)return;
  foreach(var b in extras)Append(__result,b,(float)meatRow.count/units);
 }
}




