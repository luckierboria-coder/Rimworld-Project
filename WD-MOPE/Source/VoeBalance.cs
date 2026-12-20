using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using UnityEngine;

namespace WD_MOPE;
internal static class VoeBalance {
 internal const string Id="allen.wdmope.voebalance";
 internal const float Period=20f/15f;
 static readonly Dictionary<ThingDef,float> Ores=new();
 static readonly Dictionary<ThingDef,float> RanchRates=new();
 static Func<WorldObject,float> Fertility;
 static Type WD(string n)=>AccessTools.TypeByName("TSA_WorldDomination."+n)??throw new TypeLoadException(n);
 internal static float CropRate(float grow,float harvest)=>grow>0&&harvest>0?Mathf.FloorToInt(45f/grow*harvest)*Period:0;
 internal static float MiningRate(int hp,int yield,bool rock,int blocks=1){
  int strikes=hp/(rock?80:40);
  if(strikes<=0||yield<=0||blocks<=0)return 0;
  return Mathf.RoundToInt(30000f/(strikes*156.25f)*yield*blocks*15f/50f)*Period/10f;
 }
 internal static float HuntRate(int yield,float commonality)=>yield>0&&commonality>0?2f*(int)(0.25f*yield*Mathf.CeilToInt(commonality/15f))*Period:0;
 internal static float FishRate=>20f*60000f/7500f*(1f-0.33f)*6f/10f;
 internal static float HerdCapacity(float body){
  float[] x={0.2f,0.3f,0.75f,1f,2.4f,4f,6f};
  float[] y={22,18,12,7,5,3,1};
  if(body<=x[0])return y[0];
  for(int i=1;i<x.Length;i++)if(body<=x[i])return Mathf.Lerp(y[i-1],y[i],(body-x[i-1])/(x[i]-x[i-1]));
  return y[^1];
 }
 // Expected litter size uses the piecewise linear density, avoiding gameplay RNG.
 internal static float MeanLitter(SimpleCurve curve){
  if(curve==null||curve.Points.Count==0)return 1;
  var points=curve.Points;
  if(points.Count==1)return Math.Max(1,points[0].x);
  double mass=0,moment=0;
  for(int i=1;i<points.Count;i++){
   var a=points[i-1];var b=points[i];double dx=b.x-a.x,u=Math.Max(0,a.y),v=Math.Max(0,b.y);
   if(dx<=0)continue;
   mass+=dx*(u+v)/2;
   moment+=dx*(a.x*(2*u+v)+b.x*(u+2*v))/6;
  }
  return mass>0?(float)Math.Max(1,moment/mass):1;
 }
 internal static float SlaughterRate(float herd,float interval,float litter,float adultDays){
  return interval>0&&adultDays>0?Mathf.Ceil(herd*0.5f)/interval*litter*15f/adultDays:0;
 }
 internal static void Scan(IEnumerable<ThingDef> defs){
  Ores.Clear(); RanchRates.Clear();
  void Add(ThingDef d,float rate){if(d!=null&&float.IsFinite(rate)&&rate>0&&(!RanchRates.TryGetValue(d,out float old)||rate>old))RanchRates[d]=rate;}
  foreach(var d in defs){try{
   var b=d.building;
   if(b?.mineableThing!=null && b.mineableYield>0){
    var product=b.mineableThing;int blocks=1;
    if(b.isNaturalRock){var row=product.butcherProducts?.FirstOrDefault();if(row!=null){product=row.thingDef;blocks=row.count;}else continue;}
    if(product!=null){float rate=MiningRate(d.BaseMaxHitPoints,b.mineableYield,b.isNaturalRock,blocks);if(rate>0&&(!Ores.TryGetValue(product,out float old)||rate>old))Ores[product]=rate;}
   }
   if(d.race?.Animal!=true||d.comps==null||!d.race.IsFlesh||d.race.Insect||Ranch.Required(d)>TechLevel.Medieval)continue;
   // Full VOE herd supported by 20 cumulative Animals points, including two baseline animals.
   float herd=Mathf.Ceil(HerdCapacity(d.race.baseBodySize))+2;
   foreach(var c in d.comps){
    if(c is CompProperties_Milkable m&&m.milkIntervalDays>0)Add(m.milkDef,herd*m.milkAmount/m.milkIntervalDays*(m.milkFemaleOnly?0.5f:1f));
    if(c is CompProperties_Shearable w&&w.shearIntervalDays>0)Add(w.woolDef,herd*w.woolAmount/w.shearIntervalDays);
    if(c is CompProperties_EggLayer e&&e.eggLayIntervalDays>0)Add(e.eggUnfertilizedDef,herd*(e.eggCountRange.min+e.eggCountRange.max)*0.5f/e.eggLayIntervalDays*(e.eggLayFemaleOnly?0.5f:1f));
   }
   var egg=d.GetCompProperties<CompProperties_EggLayer>();
   bool laying=egg!=null&&egg.eggLayIntervalDays>0&&egg.eggFertilizationCountMax>0;
   float birthDays=laying?egg.eggLayIntervalDays:d.race.gestationPeriodDays;
   float litter=laying?Math.Min(egg.eggFertilizationCountMax,(egg.eggCountRange.min+egg.eggCountRange.max)*0.5f):MeanLitter(d.race.litterSizeCurve);
   float adultDays=(d.race.lifeStageAges?.LastOrDefault()?.minAge??0)*60;
   float slaughter=SlaughterRate(herd,birthDays,litter,adultDays);
   if(slaughter>0){
    if(d.race.hasMeat)Add(d.race.meatDef,slaughter*d.GetStatValueAbstract(StatDefOf.MeatAmount));
    var hide=d.race.leatherDef;
    // Unprocessed MO hides retain the same item identity as the ranch extension.
    if(hide?.comps?.Any(h=>h?.compClass?.FullName=="MedievalOverhaul.CompGenericHide")==true)
     Add(hide,slaughter*d.GetStatValueAbstract(StatDefOf.LeatherAmount));
   }
  }catch(Exception e){Log.Warning("[WD-MOPE] VOE balance skipped "+d?.defName+": "+e.Message);}
  }
 }
 internal static bool Enabled=>Expansion.Options?.voeBalance==true;
 internal static float RanchRate(ThingDef d,float fallback)=>Enabled&&d!=null&&RanchRates.TryGetValue(d,out float rate)?rate:fallback;
 internal static void Bind(){
  var u=WD("Outpost_Production_Utils");
  var method=AccessTools.Method(u,"GetFarmingTileProductionFactor");
  // Contravariant delegates cannot bind a narrower WorldObject subtype, so keep invocation scoped.
  Fertility=o=>(float)method.Invoke(null,new object[]{o});
 }
 internal static void Install(){
  var h=new Harmony(Id);
  void Post(string type,string method,string hook){
   var target=AccessTools.Method(WD(type),method)??throw new MissingMethodException(type,method);
   h.Patch(target,postfix:new HarmonyMethod(AccessTools.Method(typeof(VoeBalance),hook)));
  }
  try{
   Post("Outpost_Farming","GetOutputPerSkillPoint",nameof(Farm));
   Post("Outpost_Baselines","GetMiningBaselinePerSkill",nameof(Mine));
   Post("Outpost_Baselines","GetAnimalBaselineUnitsPerSkillForProduct",nameof(Hunt));
   Post("Outpost_Fishing","GetFishBaselineUnitsPerSkill",nameof(Fish));
   Post("Outpost_Fishing","GetFishPerSkillAtTile",nameof(FishTile));
  }catch{h.UnpatchAll(Id);throw;}
 }
 static void Farm(WorldObject __0,ThingDef __1,ref float __result){
  if(!Enabled||__0==null||__1==null||Current.Game==null||__result<=0)return;
  var plant=Production.Select(__1)?.Source?.plant;
  if(plant!=null&&plant.growDays>0)__result=CropRate(plant.growDays,plant.harvestYield)*Fertility(__0);
 }
 static void Mine(ThingDef __0,ref float __result){
  if(!Enabled||__0==null||!Ores.TryGetValue(__0,out float rate))return;
  if(__0.defName=="DankPyon_PlasteelOre")rate*=0.1f;
  __result=rate;
 }
 static void Hunt(PawnKindDef __0,int __1,BiomeDef __2,ref float __result){
  if(!Enabled||__0==null||__2==null||__1<=0)return;
  float common=__2.CommonalityOfAnimal(__0);
  if(common>0)__result=HuntRate(__1,common);
 }
 static void Fish(ThingDef __0,ref float __result){if(Enabled&&__0!=null&&__result>0)__result=FishRate;}
 static void FishTile(ThingDef __0,float __2,ref float __result){if(Enabled&&__0!=null&&__result>0)__result=FishRate*__2;}
}




