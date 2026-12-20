using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using UnityEngine;

namespace WD_MOPE;
public class Settings : ModSettings {
 public bool enabled=true;
 public bool farms=true,hunting=true,voeBalance=true;
 public override void ExposeData(){
  Scribe_Values.Look(ref enabled,"dynamicRanch",true);
  Scribe_Values.Look(ref farms,"dynamicFarms",true);
  Scribe_Values.Look(ref hunting,"dynamicHunting",true);
  Scribe_Values.Look(ref voeBalance,"voeBalance",true);
 }
}
public class Expansion : Mod {
 internal static Settings Options;
 public Expansion(ModContentPack p):base(p){Options=GetSettings<Settings>();}
 public override string SettingsCategory()=>"WD-MOPE";
 public override void DoSettingsWindowContents(Rect rect){
  var list=new Listing_Standard(); list.Begin(rect);
  list.CheckboxLabeled("WDMOPE_Ranch".Translate(),ref Options.enabled);
  list.CheckboxLabeled("WDMOPE_Farms".Translate(),ref Options.farms);
  list.CheckboxLabeled("WDMOPE_Hunt".Translate(),ref Options.hunting);
  list.CheckboxLabeled("WDMOPE_VoeBalance".Translate(),ref Options.voeBalance);
  list.Label("WDMOPE_M2Info".Translate());
  list.Label("WDMOPE_Info".Translate()); list.End();
 }
}
[StaticConstructorOnStartup]
internal static class Start {
 static Start(){LongEventHandler.ExecuteWhenFinished(()=>{
  try{Ranch.Bind(); Ranch.Scan(DefDatabase<ThingDef>.AllDefsListForReading); Ranch.Install();
   Log.Message("[WD-MOPE] M3 ranch and workshop filter ready / 牧场与加工筛选已就绪. Candidates / 候选数 "+Ranch.Products.Count);}
  catch(Exception e){Log.Error("[WD-MOPE] Ranch/workshop filters failed / 牧场与加工筛选失败 "+e);}
  try{Production.Bind();Production.Scan(DefDatabase<ThingDef>.AllDefsListForReading);Production.Install();
   Log.Message("[WD-MOPE] M2 ready / 农场及狩猎已就绪 "+Production.Summary);}
  catch(Exception e){Log.Error("[WD-MOPE] M2 disabled / 农场及狩猎扩展未启用 "+e);}
  try{VoeBalance.Bind();VoeBalance.Scan(DefDatabase<ThingDef>.AllDefsListForReading);VoeBalance.Install();Log.Message("[WD-MOPE] VOE balance ready / VOE 产量平衡已就绪");}catch(Exception e){Log.Error("[WD-MOPE] VOE balance failed "+e);}
 });}
}
public static class Ranch {
 internal const string Id="allen.wdmope.ranch";
 internal static Func<TechLevel> Current;
 internal static Func<ThingDef,TechLevel> Minimum;
 internal static Func<TechLevel,bool> Medieval;
 internal static MethodInfo Target;
 internal static Type Option;
 internal static FieldInfo Item,Amount,Skill,Scaling;
 internal sealed record Entry(ThingDef Def,int Skill,float Rate,TechLevel Min);
 internal static readonly Dictionary<string,Entry> Products=new(StringComparer.Ordinal);
 static Type TypeOf(string name)=>AccessTools.TypeByName(name)??throw new TypeLoadException(name);
 public static void Bind(){
  var util=TypeOf("TSA_WorldDomination.Outpost_Production_Utils");
  Target=AccessTools.Method(util,"GetProductionOptions");
  Option=TypeOf("TSA_WorldDomination.ProductionOption");
  if(Target.ReturnType!=typeof(List<>).MakeGenericType(Option)||!Target.IsStatic||Target.GetParameters().Length!=1||!typeof(WorldObject).IsAssignableFrom(Target.GetParameters()[0].ParameterType))throw new Exception("WD API");
  Item=AccessTools.Field(Option,"thingDef"); Amount=AccessTools.Field(Option,"amountPerSkillLevel");
  Skill=AccessTools.Field(Option,"minSkillLevel"); Scaling=AccessTools.Field(Option,"scalingSkill");
  if(Item.FieldType!=typeof(string)||Amount.FieldType!=typeof(float)||Skill.FieldType!=typeof(int)||Scaling.FieldType!=typeof(string))throw new Exception("WD option API");
  Research=Option.GetField("requiredResearch",AccessTools.all)??throw new MissingFieldException("requiredResearch");
  Current=AccessTools.PropertyGetter(TypeOf("WorldTechLevel.WorldTechLevel"),"Current").CreateDelegate<Func<TechLevel>>();
  Minimum=AccessTools.GetDeclaredMethods(TypeOf("WorldTechLevel.TechLevelUtility")).Single(x=>x.IsGenericMethodDefinition&&x.Name=="MinRequiredTechLevel").MakeGenericMethod(typeof(ThingDef)).CreateDelegate<Func<ThingDef,TechLevel>>();
  Medieval=AccessTools.Method(TypeOf("TSA_WorldDomination.WdMedievalMode"),"IsAllowed",new[]{typeof(TechLevel)}).CreateDelegate<Func<TechLevel,bool>>();
 }
 public static void Install(){
  var post=AccessTools.Method(typeof(Ranch),nameof(After)).MakeGenericMethod(Option);
  var h=new Harmony(Id);
  var allowed=AccessTools.Method(TypeOf("TSA_WorldDomination.WdMedievalMode"),"IsOutpostAllowed");
  h.Patch(Target,postfix:new HarmonyMethod(post));
  h.Patch(allowed,postfix:new HarmonyMethod(AccessTools.Method(typeof(Ranch),nameof(Found))));
 }
 static bool WorkshopDef(WorldObjectDef d)=>d?.defName is "WDMOPE_Sawmill" or "WDMOPE_Foundry" or "WDMOPE_Tannin" or "WDMOPE_Logging" or "WDMOPE_Restaurant" or "WDMOPE_Infirmary";
 static void Found(WorldObjectDef __0,ref bool __result){
  if(!__result||!WorkshopDef(__0)||CurrentGame()==null)return;
  if(Current()<TechLevel.Medieval){__result=false;return;}
  
 }
 internal static TechLevel Required(ThingDef d)=>(TechLevel)Math.Max((int)d.techLevel,(int)Minimum(d));
 internal static void Scan(IEnumerable<ThingDef> defs){
  Products.Clear();
  foreach(var animal in defs){try{
   var race=animal.race;
   if(race==null || !race.Animal || !race.IsFlesh || race.Insect || race.IsMechanoid || race.Humanlike)continue;
   int difficulty=Math.Clamp((int)Math.Round(animal.GetStatValueAbstract(StatDefOf.Wildness)*6),0,6);
   var source=Required(animal);
   void Add(ThingDef d,int skill,int cap){
    if(d==null||d.category!=ThingCategory.Item||d.MadeFromStuff||d.IsCorpse||d.stackLimit<1||d.GetCompProperties<CompProperties_Hatcher>()!=null)return;
    var level=(TechLevel)Math.Max((int)source,(int)Required(d));
    if(level>TechLevel.Medieval)return;
    float value=d.BaseMarketValue;
    if(!float.IsFinite(value)||value<=0)return;
    var rate=Math.Min(cap,Math.Max(0.1f,20f/value));
    var entry=new Entry(d,Math.Min(20,skill+difficulty),rate,level);
    if(!Products.TryGetValue(d.defName,out var old)||level<old.Min||level==old.Min&&(entry.Skill<old.Skill||entry.Skill==old.Skill&&rate<old.Rate)) Products[d.defName]=entry;
   }
   if(animal.comps!=null)foreach(var c in animal.comps){
    if(c is CompProperties_Milkable milk && milk.milkAmount>0 && milk.milkIntervalDays>0) Add(milk.milkDef,2,20);
    if(c is CompProperties_Shearable wool && wool.woolAmount>0) Add(wool.woolDef,4,18);
    if(c is CompProperties_EggLayer egg && egg.eggLayIntervalDays>0 && egg.eggCountRange.max>0 && egg.eggProgressUnfertilizedMax>=1f) Add(egg.eggUnfertilizedDef,2,20);
   }
   if(race.hasMeat)Add(race.meatDef,6,12);
   var hide=race.leatherDef;
   var props=hide?.comps?.FirstOrDefault(c=>c?.compClass?.FullName=="MedievalOverhaul.CompGenericHide");
   if(props!=null && AccessTools.Field(props.GetType(),"leatherAmount")?.GetValue(props) is int n && n>0 && AccessTools.Field(props.GetType(),"leatherType")?.GetValue(props) is ThingDef)Add(hide,6,8);
   }catch(Exception ex){Log.Warning("[WD-MOPE] Skipped / 已跳过 "+animal?.defName+" "+ex.Message);}
  }
 }
 static class Cache<T>{
  internal static List<T> Source,Result;
  internal static int Count;
  internal static TechLevel Level;
  internal static bool Mode, Balance;
  internal static System.WeakReference<Game> Game;
 }
 internal static List<T> Workshop<T>(List<T> source,TechLevel limit,Func<string,ThingDef> lookup,Func<string,bool> unlocked){
  var result=new List<T>();
  if(limit<TechLevel.Medieval)return result;
  foreach(var row in source){
   if(row==null||Item.GetValue(row) is not string name||lookup(name) is not ThingDef d)continue;
   var tech=Required(d);
   if(tech>TechLevel.Medieval||tech>limit||!Medieval(tech))continue;
   if(Research.GetValue(row) is string project&&!string.IsNullOrEmpty(project)&&!unlocked(project))continue;
   result.Add(row);
  }
  return result;
 }
 static FieldInfo Research;
 static void After<T>(WorldObject __0,ref List<T> __result){
  if(WorkshopDef(__0?.def)){
   if(__result!=null)__result=Workshop(__result,CurrentGame()==null?TechLevel.Undefined:Current(),
    DefDatabase<ThingDef>.GetNamedSilentFail,id=>DefDatabase<ResearchProjectDef>.GetNamedSilentFail(id)?.IsFinished==true);
   return;
  }
  if(__0?.def?.defName!="TSA_WD_Outpost_Ranch"||__result==null||Expansion.Options?.enabled!=true||CurrentGame()==null)return;
  var level=Current(); bool mode=Medieval(TechLevel.Industrial);
  if(Cache<T>.Source!=__result||Cache<T>.Count!=__result.Count||Cache<T>.Level!=level||Cache<T>.Mode!=mode||Cache<T>.Balance!=VoeBalance.Enabled||Cache<T>.Game==null||!Cache<T>.Game.TryGetTarget(out var owner)||owner!=CurrentGame()){
   var result=Build(__result,level,DefDatabase<ThingDef>.GetNamedSilentFail);
   Cache<T>.Result=result;Cache<T>.Source=__result;Cache<T>.Count=__result.Count;Cache<T>.Level=level;Cache<T>.Mode=mode;Cache<T>.Balance=VoeBalance.Enabled;Cache<T>.Game=new System.WeakReference<Game>(CurrentGame());
  }
  __result=Cache<T>.Result;
 }
 static Game CurrentGame()=>Verse.Current.Game;
 internal static List<T> Build<T>(List<T> original,TechLevel limit,Func<string,ThingDef> lookup){
  var result=new List<T>(); var seen=new HashSet<string>(StringComparer.Ordinal);
  foreach(var o in original){
   if(o==null)continue;
   var name=(string)Item.GetValue(o); if(string.IsNullOrEmpty(name))continue;
   var d=lookup(name); if(d==null)continue;
   var tech=Required(d);
   if(tech<=limit && Medieval(tech)){ var old=(float)Amount.GetValue(o);var rate=VoeBalance.RanchRate(d,old);if(rate!=old){var copy=(T)AccessTools.Method(typeof(object),"MemberwiseClone").Invoke(o,null);Amount.SetValue(copy,rate);result.Add(copy);}else result.Add(o);seen.Add(name);}
  }
  foreach(var e in Products.Values.OrderBy(x=>x.Def.defName,StringComparer.Ordinal)){
   if(e.Min>limit||!Medieval(e.Min)||!seen.Add(e.Def.defName))continue;
   var o=(T)Activator.CreateInstance(Option);
   Item.SetValue(o,e.Def.defName);Amount.SetValue(o,VoeBalance.RanchRate(e.Def,e.Rate));Skill.SetValue(o,e.Skill);Scaling.SetValue(o,"Animals");result.Add(o);
  }
  return result;
 }
}








