using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace IR_GoodwillBounds;

public class Settings : ModSettings {
 public bool enabled=true;
 public int minGoodwill=-100;
 public int maxGoodwill=100;
 public override void ExposeData(){
  Scribe_Values.Look(ref enabled,"enabled",true);
  Scribe_Values.Look(ref minGoodwill,"minGoodwill",-100);
  Scribe_Values.Look(ref maxGoodwill,"maxGoodwill",100);
 }
}

public class BoundsMod : Mod {
 internal static Settings Options;
 string minBuf,maxBuf;
 public BoundsMod(ModContentPack p):base(p){Options=GetSettings<Settings>();}
 public override string SettingsCategory()=>"IRGB_Category".Translate();
 public override void DoSettingsWindowContents(Rect rect){
  var list=new Listing_Standard(); list.Begin(rect);
  list.CheckboxLabeled("IRGB_Enable".Translate(),ref Options.enabled);
  if(minBuf==null)minBuf=Options.minGoodwill.ToString();
  if(maxBuf==null)maxBuf=Options.maxGoodwill.ToString();
  list.TextFieldNumericLabeled("IRGB_Min".Translate(),ref Options.minGoodwill,ref minBuf,-1000000f,1000000f);
  list.TextFieldNumericLabeled("IRGB_Max".Translate(),ref Options.maxGoodwill,ref maxBuf,-1000000f,1000000f);
  if(Options.minGoodwill>Options.maxGoodwill){
   Options.minGoodwill=Options.maxGoodwill;
   minBuf=Options.minGoodwill.ToString();
  }
  list.Label("IRGB_Info".Translate(Options.minGoodwill,Options.maxGoodwill));
  if(list.ButtonText("IRGB_Reset".Translate())){
   Options.minGoodwill=-100; Options.maxGoodwill=100;
   minBuf="-100"; maxBuf="100";
  }
  list.End();
  GoodwillBounds.ClampAllIfChanged();
 }
 public override void WriteSettings(){
  base.WriteSettings();
  GoodwillBounds.ClampAllIfChanged();
 }
}

public class BoundsGameComponent : GameComponent {
 public BoundsGameComponent(Game game):base(game){}
 public override void GameComponentTick(){
  if(Find.TickManager!=null && Find.TickManager.TicksGame%250==0) GoodwillBounds.ClampAll();
 }
}

[StaticConstructorOnStartup]
internal static class Start {
 static Start(){
  LongEventHandler.ExecuteWhenFinished(()=>{
   try{GoodwillBounds.Install();Log.Message("[IR-GoodwillBounds] Patches installed / 好感度上下限补丁已加载");}
   catch(Exception e){Log.Error("[IR-GoodwillBounds] Install failed / 补丁加载失败 "+e);}
  });
 }
}

internal static class GoodwillBounds {
 internal const string Id="allen.irgoodwillbounds";
 static readonly FieldInfo RelationsField=AccessTools.Field(typeof(Faction),"relations");
 static int appliedMin=int.MinValue,appliedMax=int.MaxValue;

 static bool Active{
  get{ var s=BoundsMod.Options; return s!=null&&s.enabled; }
 }
 public static int MinGoodwill{
  get{
   var s=BoundsMod.Options;
   if(s==null||!s.enabled)return int.MinValue;
   return Math.Min(s.minGoodwill,s.maxGoodwill);
  }
 }
 public static int MaxGoodwill{
  get{
   var s=BoundsMod.Options;
   if(s==null||!s.enabled)return int.MaxValue;
   return Math.Max(s.minGoodwill,s.maxGoodwill);
  }
 }
 internal static int Clamp(int v){
  var s=BoundsMod.Options;
  if(s==null||!s.enabled)return v;
  int min=Math.Min(s.minGoodwill,s.maxGoodwill);
  int max=Math.Max(s.minGoodwill,s.maxGoodwill);
  return v<min?min:(v>max?max:v);
 }

 internal static void ClampPair(Faction a,Faction b){
  if(!Active||a==null||b==null||a==b)return;
  var r=a.RelationWith(b,true);
  if(r!=null)r.baseGoodwill=Clamp(r.baseGoodwill);
  var rev=b.RelationWith(a,true);
  if(rev!=null)rev.baseGoodwill=Clamp(rev.baseGoodwill);
 }
 internal static void ClampFaction(Faction f){
  if(!Active||f==null||RelationsField==null)return;
  if(RelationsField.GetValue(f) is List<FactionRelation> list)
   for(int i=0;i<list.Count;i++){
    var r=list[i];
    if(r!=null)r.baseGoodwill=Clamp(r.baseGoodwill);
   }
 }
 internal static void ClampAll(){
  if(!Active||Current.Game==null)return;
  var fm=Find.FactionManager;
  if(fm==null)return;
  var list=fm.AllFactionsListForReading;
  for(int i=0;i<list.Count;i++)ClampFaction(list[i]);
 }
 internal static void ClampAllIfChanged(){
  if(!Active){appliedMin=int.MinValue;appliedMax=int.MaxValue;return;}
  int min=MinGoodwill,max=MaxGoodwill;
  if(min==appliedMin&&max==appliedMax)return;
  appliedMin=min;appliedMax=max;
  ClampAll();
 }

 internal static void Install(){
  var h=new Harmony(Id);
  var m=AccessTools.Method(typeof(Faction),nameof(Faction.TryAffectGoodwillWith))??throw new MissingMethodException("Faction.TryAffectGoodwillWith");
  h.Patch(m,transpiler:new HarmonyMethod(typeof(GoodwillBounds),nameof(ReplaceClampBounds)),postfix:new HarmonyMethod(typeof(GoodwillBounds),nameof(PostTryAffect)));
  m=AccessTools.Method(typeof(Faction),nameof(Faction.ChangeGoodwill_Debug))??throw new MissingMethodException("Faction.ChangeGoodwill_Debug");
  h.Patch(m,transpiler:new HarmonyMethod(typeof(GoodwillBounds),nameof(ReplaceClampBounds)),postfix:new HarmonyMethod(typeof(GoodwillBounds),nameof(PostChangeDebug)));
  m=AccessTools.Method(typeof(Faction),nameof(Faction.TryMakeInitialRelationsWith));
  if(m!=null)h.Patch(m,postfix:new HarmonyMethod(typeof(GoodwillBounds),nameof(PostPair)));
  m=AccessTools.Method(typeof(Faction),nameof(Faction.SetRelation));
  if(m!=null)h.Patch(m,postfix:new HarmonyMethod(typeof(GoodwillBounds),nameof(PostSetRelation)));
  m=AccessTools.Method(typeof(Faction),nameof(Faction.ExposeData));
  if(m!=null)h.Patch(m,postfix:new HarmonyMethod(typeof(GoodwillBounds),nameof(PostExpose)));
  m=AccessTools.Method(typeof(GoodwillSituationManager),nameof(GoodwillSituationManager.GetMaxGoodwill));
  if(m!=null)h.Patch(m,postfix:new HarmonyMethod(typeof(GoodwillBounds),nameof(PostGetMax)));
  m=AccessTools.Method(typeof(Faction),nameof(Faction.IsPlayerGoodwillMinimum));
  if(m!=null)h.Patch(m,postfix:new HarmonyMethod(typeof(GoodwillBounds),nameof(PostIsMinimum)));
  m=AccessTools.Method(typeof(Game),nameof(Game.FinalizeInit));
  if(m!=null)h.Patch(m,postfix:new HarmonyMethod(typeof(GoodwillBounds),nameof(PostGameInit)));
 }

 static bool IsConst(CodeInstruction ci,int v){
  if(ci==null)return false;
  if(ci.LoadsConstant((long)v))return true;
  if(ci.operand==null||!ci.opcode.Name.StartsWith("ldc.i4",StringComparison.Ordinal))return false;
  try{return Convert.ToInt64(ci.operand)==v;}catch{return false;}
 }
 static IEnumerable<CodeInstruction> ReplaceClampBounds(IEnumerable<CodeInstruction> instructions){
  var list=instructions.ToList();
  var minGetter=AccessTools.PropertyGetter(typeof(GoodwillBounds),nameof(MinGoodwill));
  var maxGetter=AccessTools.PropertyGetter(typeof(GoodwillBounds),nameof(MaxGoodwill));
  if(minGetter==null||maxGetter==null)return list;
  for(int i=2;i<list.Count;i++){
   var ci=list[i];
   if(ci.opcode!=OpCodes.Call||ci.operand is not MethodInfo mi)continue;
   if(mi.DeclaringType!=typeof(Mathf)||mi.Name!=nameof(Mathf.Clamp))continue;
   var ps=mi.GetParameters();
   if(ps.Length!=3||ps[0].ParameterType!=typeof(int))continue;
   var a=list[i-2]; var b=list[i-1];
   bool vanilla=IsConst(a,-100)&&IsConst(b,100);
   bool infinity=IsConst(a,int.MinValue)&&IsConst(b,int.MaxValue);
   if(!vanilla&&!infinity)continue;
   a.opcode=OpCodes.Call; a.operand=minGetter;
   b.opcode=OpCodes.Call; b.operand=maxGetter;
  }
  return list;
 }

 static void PostTryAffect(Faction __instance,Faction __0)=>ClampPair(__instance,__0);
 static void PostChangeDebug(Faction __instance,Faction __0)=>ClampPair(__instance,__0);
 static void PostPair(Faction __instance,Faction __0)=>ClampPair(__instance,__0);
 static void PostSetRelation(Faction __instance,FactionRelation __0)=>ClampPair(__instance,__0?.other);
 static void PostExpose(Faction __instance)=>ClampFaction(__instance);
 static void PostGetMax(ref int __result){
  var s=BoundsMod.Options;
  if(s!=null&&s.enabled)__result=MaxGoodwill;
 }
 static void PostIsMinimum(Faction __instance,ref bool __result){
  var s=BoundsMod.Options;
  if(s==null||!s.enabled||__instance?.def==null)return;
  if(__instance.def.permanentEnemy){__result=true;return;}
  __result=__instance.PlayerGoodwill<=MinGoodwill;
 }
 static void PostGameInit(Game __instance){
  if(__instance?.components==null)return;
  for(int i=0;i<__instance.components.Count;i++)if(__instance.components[i] is BoundsGameComponent)return;
  __instance.components.Add(new BoundsGameComponent(__instance));
 }
}
