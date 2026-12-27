using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;
using RimWorld;

namespace Allen.WD {
[StaticConstructorOnStartup]
public static class Boot {
 static Boot(){
  try { Academy.Install(); Log.Message("[WD Academy 12] 每日全科教学已启用，每项分配经验的 1/2。"); }
  catch(Exception ex){Log.Error("[WD Academy 12] "+ex);}
 }
}
public static class Academy {
 static Func<Pawn,SkillDef,float,bool> teach;
 static MethodInfo apply;
 static readonly string[] names={"Shooting","Melee","Construction","Mining","Cooking","Plants","Animals","Crafting","Artistic","Medicine","Social","Intellectual"};
 static SkillDef[] subjects;
 public static void Install(){
  var type=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="TSA_WorldDomination").GetType("TSA_WorldDomination.Outpost_Academy",true);
  apply=AccessTools.Method(type,"ApplyXpToPawn",new[]{typeof(Pawn),typeof(SkillDef),typeof(float)});
  teach=apply.CreateDelegate<Func<Pawn,SkillDef,float,bool>>();
  new Harmony("allen.wd.academy12").Patch(AccessTools.Method(type,"TryCompleteProductionCycle"),transpiler:new HarmonyMethod(typeof(Academy),nameof(Rewrite)));
 }
 static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions){
  var codes=instructions.ToList();
  var call=codes.Single(i=>i.Calls(apply));
  call.operand=AccessTools.Method(typeof(Academy),nameof(TeachAll));
  return codes;
 }
 static bool TeachAll(Pawn pawn,SkillDef selected,float xp){
  if(pawn?.skills==null || !(xp>0))return false;
  subjects ??= names.Select(n=>DefDatabase<SkillDef>.GetNamed(n)).ToArray();
  bool changed=false;
  foreach(var skill in subjects)changed |= teach(pawn,skill,xp/2f);
  return changed;
 }
}
}
