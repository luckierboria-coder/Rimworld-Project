using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace GeopoliticalWarfare.Integration;

// Build 05, not automatically installed. Anchors verified against exact RimPacts 1.7 binary.
internal static class DirectOrderHooks
{
    private static MethodInfo Own(string name)=>typeof(DirectOrderHooks).GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic)!;
    private static int Single(List<CodeInstruction> il,Func<CodeInstruction,bool> test)
    {
        var matches=il.Select((c,i)=>(c,i)).Where(x=>test(x.c)).Select(x=>x.i).ToArray();
        if(matches.Length!=1)throw new InvalidOperationException("Unexpected IL anchor count.");
        return matches[0];
    }
    private static bool NamedCall(CodeInstruction c,string owner,string name)
        =>(c.opcode==OpCodes.Call||c.opcode==OpCodes.Callvirt)&&c.operand is MethodInfo m
          &&m.DeclaringType?.FullName==owner&&m.Name==name;
    private static void Insert(List<CodeInstruction> il,int at,List<CodeInstruction> added)
    {
        if(il[at].blocks.Count!=0)throw new InvalidOperationException("Unexpected EH boundary.");
        added[0].labels.AddRange(il[at].labels);il[at].labels.Clear();
        il.InsertRange(at,added);
    }
    internal static bool CheckOrder(object component,Faction attacker,Settlement target)
    {
        if(AuditHooks.Allowed(component,attacker,target))return true;
        Messages.Message("Geopolitical Warfare: no eligible military route. / 地缘战争：没有符合条件的军事路线。",MessageTypeDefOf.RejectInput,false);
        return false;
    }
    // Both methods have void return, no exception region at the anchor and empty evaluation
    // stack before loading the resource cost. Preserve all native earlier validations.
    internal static IEnumerable<CodeInstruction> BeforeCharge(IEnumerable<CodeInstruction> source,ILGenerator generator,MethodBase __originalMethod)
    {
        var il=source.ToList();
        int at; OpCode attacker;
        if(__originalMethod.Name=="MhOrderAttack") // Live silver-charge IL anchor is checked below.
        {
            at=Single(il,c=>NamedCall(c,"RimPacts.RptSilverUtility","TryConsumeSilver"))-1;
            if(at<0||il[at].opcode!=OpCodes.Ldc_I4||!Equals(il[at].operand,500))throw new InvalidOperationException("Silver anchor mismatch.");
            attacker=OpCodes.Ldloc_1;
        }
        else if(__originalMethod.Name=="HyLandRequest") // Live royal-favor IL anchor is checked below.
        {
            at=Single(il,c=>NamedCall(c,"RimWorld.Pawn_RoyaltyTracker","TryRemoveFavor"))-4;
            if(at<0||il[at].opcode!=OpCodes.Ldloc_1||il[at+1].opcode!=OpCodes.Ldfld||
                il[at+1].operand is not FieldInfo field||field.Name!="royalty"||
                il[at+2].opcode!=OpCodes.Ldloc_0||il[at+3].opcode!=OpCodes.Ldloc_2)
                throw new InvalidOperationException("Favor anchor mismatch.");
            attacker=OpCodes.Ldloc_0;
        }
        else throw new InvalidOperationException("Unsupported charge caller.");
        var body=__originalMethod.GetMethodBody()!;
        if(body.ExceptionHandlingClauses.Count!=0||body.LocalVariables[attacker==OpCodes.Ldloc_0?0:1].LocalType!=typeof(Faction))
            throw new InvalidOperationException("Unexpected direct order method body.");
        var go=generator.DefineLabel();
        var original=il[at];
        Insert(il,at,new(){new(OpCodes.Ldarg_0),new(attacker),new(OpCodes.Ldarg_1),new(OpCodes.Call,Own(nameof(CheckOrder))),new(OpCodes.Brtrue,go),new(OpCodes.Ret)});
        original.labels.Add(go);
        return il;
    }

    private static IEnumerable<Faction> EligibleAttackers(IEnumerable<Faction> original,object component,Settlement target)
    {
        var snapshot=AuditHooks.SnapshotFor(component);
        return snapshot==null?Enumerable.Empty<Faction>():original.Where(f=>f!=null&&AuditHooks.Check(snapshot,f,target));
    }
    private static IEnumerable<Settlement> EligibleTargets(IEnumerable<Settlement> original,object component,Faction attacker)
    {
        var snapshot=AuditHooks.SnapshotFor(component);
        return snapshot==null?Enumerable.Empty<Settlement>():original.Where(s=>s!=null&&AuditHooks.Check(snapshot,attacker,s));
    }
    private static bool FirstOf(CodeInstruction c,Type type)
        =>NamedCall(c,"System.Linq.Enumerable","FirstOrDefault")&&c.operand is MethodInfo m
          &&m.IsGenericMethod&&m.GetGenericArguments().SequenceEqual(new[]{type})&&m.GetParameters().Length==1;
    // OsOrderAttack has two original sorted fallback candidate pools. Filter both, rather than
    // checking only the first picked faction or changing native ordering.
    internal static IEnumerable<CodeInstruction> OsCandidates(IEnumerable<CodeInstruction> source,MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="OsOrderAttack")throw new InvalidOperationException("Unexpected OsOrderAttack target / OsOrderAttack 目标方法不匹配。");
        var il=source.ToList();
        var indices=il.Select((c,i)=>(c,i)).Where(x=>FirstOf(x.c,typeof(Faction))).Select(x=>x.i).ToArray();
        if(indices.Length!=2||indices.Any(i=>i==0||!NamedCall(il[i-1],"System.Linq.Enumerable","OrderByDescending")))
            throw new InvalidOperationException("Os candidate sequence mismatch.");
        foreach(int at in indices.Reverse())
            Insert(il,at,new(){new(OpCodes.Ldarg_0),new(OpCodes.Ldarg_1),new(OpCodes.Call,Own(nameof(EligibleAttackers)))});
        return il;
    }
    // MlSkyReqTarget is static, so use caller-specific filter in MlSkyRequest at the validated
    // selection/charge boundary, without rerunning the original selection. A follow-up can
    // move the filter into its candidate pool once component context is verified.
    internal static IEnumerable<CodeInstruction> SkyBeforeCharge(IEnumerable<CodeInstruction> source,ILGenerator generator,MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="MlSkyRequest")throw new InvalidOperationException("Unexpected MlSkyRequest target / MlSkyRequest 目标方法不匹配。");
        var il=source.ToList();
        int charge=Single(il,c=>NamedCall(c,"RimPacts.RptSilverUtility","TryConsumeSilver"));
        int at=charge-2;
        var body=__originalMethod.GetMethodBody()!;
        if(at<0||il[at].opcode!=OpCodes.Ldloc_3||il[at+1].opcode!=OpCodes.Ldc_I4||!Equals(il[at+1].operand,500)||
           body.ExceptionHandlingClauses.Count!=0||body.LocalVariables[2].LocalType!=typeof(Faction)||body.LocalVariables[3].LocalType!=typeof(Settlement))
            throw new InvalidOperationException("Sky charge anchor mismatch.");
        var go=generator.DefineLabel();var original=il[at];
        Insert(il,at,new(){new(OpCodes.Ldarg_0),new(OpCodes.Ldloc_2),new(OpCodes.Ldloc_3),new(OpCodes.Call,Own(nameof(CheckOrder))),new(OpCodes.Brtrue,go),new(OpCodes.Ret)});
        original.labels.Add(go);return il;
    }
    private static void AddRaidSender(List<Faction> candidates,Faction attacker,object component,Map map)
    {
        if(AuditHooks.AllowedMap(component,attacker,map))candidates.Add(attacker);
    }
    // WorldWarRaidPickSender builds a List<Faction>, then chooses uniformly from that list.
    // Replace only the Add call; keep native random choice and all native reject checks.
    internal static IEnumerable<CodeInstruction> RaidCandidates(IEnumerable<CodeInstruction> source,MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="WorldWarRaidPickSender")throw new InvalidOperationException("Unexpected WorldWarRaidPickSender target / 世界大战袭击派遣者目标方法不匹配。");
        var il=source.ToList();
        int at=Single(il,c=>c.operand is MethodInfo m&&m.DeclaringType==typeof(List<Faction>)&&m.Name=="Add");
        if(il[at].opcode!=OpCodes.Callvirt||at<2||il[at-2].opcode!=OpCodes.Ldloc_3)
            throw new InvalidOperationException("Raid candidate anchor mismatch.");
        var original=il[at];
        Insert(il,at,new(){new(OpCodes.Ldarg_0),new(OpCodes.Ldarg_2)});
        original.opcode=OpCodes.Call;original.operand=Own(nameof(AddRaidSender));
        return il;
    }
}
