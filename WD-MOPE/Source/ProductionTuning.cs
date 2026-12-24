using System;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace WD_MOPE;
internal static class ProductionTuning {
 internal const string Id="allen.wdmope.productiontuning";
 internal const float Min=0.1f,Max=4f;
 internal static void Install(){
  var type=AccessTools.TypeByName("TSA_WorldDomination.Outpost_Production_Utils")??throw new TypeLoadException("Outpost_Production_Utils");
  var target=AccessTools.Method(type,"GetEffectiveProductionOutputMultiplier")??throw new MissingMethodException(type.FullName,"GetEffectiveProductionOutputMultiplier");
  var h=new Harmony(Id);
  h.Patch(target,postfix:new HarmonyMethod(AccessTools.Method(typeof(ProductionTuning),nameof(AfterMultiplier))));
 }
 static float Clamp(float v)=>float.IsFinite(v)?Mathf.Clamp(v,Min,Max):1f;
 internal static float CategoryMultiplier(WorldObject o){
  var s=Expansion.Options;
  if(s==null)return 1f;
  return (o?.def?.defName) switch{
   "TSA_WD_Outpost_Farming"=>s.prodFarms,
   "TSA_WD_Outpost_Mining"=>s.prodMining,
   "TSA_WD_Outpost_Hunting"=>s.prodHunting,
   "TSA_WD_Outpost_Fishing"=>s.prodFishing,
   "TSA_WD_Outpost_Ranch"=>s.prodRanch,
   "WDMOPE_Sawmill"=>s.prodSawmill,
   "WDMOPE_Foundry"=>s.prodFoundry,
   "WDMOPE_Tannin"=>s.prodTannin,
   "WDMOPE_Logging"=>s.prodLogging,
   "WDMOPE_Restaurant"=>s.prodRestaurant,
   "WDMOPE_Infirmary"=>s.prodInfirmary,
   _=>s.prodOther
  };
 }
 internal static float MultiplierFor(WorldObject o){
  var s=Expansion.Options;
  if(s==null)return 1f;
  float global=Clamp(s.prodGlobal);
  if(o?.def==null)return global;
  return global*Clamp(CategoryMultiplier(o));
 }
 static void AfterMultiplier(object __0,ref float __result){
  if(!float.IsFinite(__result)||__result<=0f)return;
  float m=MultiplierFor(__0 as WorldObject);
  if(m!=1f)__result*=m;
 }
}
