using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.ExceptionServices;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;

namespace GeopoliticalWarfare.Integration;

// These hooks are installed through the opt-in installer.
// Target methods are resolved dynamically; transpilers validate live IL structure.
internal static class SpecialCandidateHooks
{
    private const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    private static RimPactsBridge B=>AuditHooks.B;
    private static MethodInfo Own(string name)=>typeof(SpecialCandidateHooks).GetMethod(name,All)!;
    private static bool GenericCall(CodeInstruction c,string owner,string name,Type arg,int parameterCount)
        => (c.opcode==OpCodes.Call||c.opcode==OpCodes.Callvirt)
            && c.operand is MethodInfo m && m.DeclaringType?.FullName==owner && m.Name==name
            && m.IsGenericMethod && m.GetGenericArguments().SequenceEqual(new[]{arg})
            && m.GetParameters().Length==parameterCount;
    private static int Single(List<CodeInstruction> il,Func<CodeInstruction,bool> pred,string name)
    {
        var matches=il.Select((c,i)=>(c,i)).Where(x=>pred(x.c)).Select(x=>x.i).ToArray();
        if(matches.Length!=1) throw new InvalidOperationException("Unexpected IL candidate call count in "+name);
        return matches[0];
    }
    private static void Before(List<CodeInstruction> il,int at,params CodeInstruction[] injected)
    {
        // Preserve branch destinations and reject unexpected EH boundaries instead of altering them.
        if(il[at].blocks.Count!=0) throw new InvalidOperationException("Unexpected exception region boundary.");
        injected[0].labels.AddRange(il[at].labels);
        il[at].labels.Clear();
        il.InsertRange(at,injected);
    }
    internal static IEnumerable<Settlement> FilterTargets(IEnumerable<Settlement> original,object component,Faction attacker)
    {
        var snapshot=AuditHooks.SnapshotFor(component);
        return snapshot==null?Enumerable.Empty<Settlement>():original.Where(s=>s!=null&&AuditHooks.Check(snapshot,attacker,s));
    }
    internal static IEnumerable<Settlement> FilterTargetsCurrent(IEnumerable<Settlement> original,Faction attacker)
    {
        var component=AuditHooks.CurrentComponent;
        // MlSkyReqTarget is also queried by RimPacts' UI/block-reason method. Outside an
        // actual MlSkyRequest scope, leave that non-action query untouched.
        return component==null?original:FilterTargets(original,component,attacker);
    }
    private static IEnumerable<Faction> FilterAttackers(IEnumerable<Faction> original,object component,Settlement target)
    {
        var snapshot=AuditHooks.SnapshotFor(component);
        return snapshot==null?Enumerable.Empty<Faction>():original.Where(a=>a!=null&&AuditHooks.Check(snapshot,a,target));
    }

    // FirstOrDefault follows original OrderBy in all four audited methods. A lazy filter preserves
    // the original relative ordering and original null/no-target path; no extra random draw.
    internal static IEnumerable<CodeInstruction> OrderedTargetTranspiler(IEnumerable<CodeInstruction> source,MethodBase __originalMethod)
    {
        var il=source.ToList();
        int at=Single(il,c=>GenericCall(c,"System.Linq.Enumerable","FirstOrDefault",typeof(Settlement),1),__originalMethod.Name);
        if(at==0||il[at-1].operand is not MethodInfo order||order.Name!="OrderBy"||order.DeclaringType!=typeof(Enumerable))
            throw new InvalidOperationException("Original ordering not found.");
        var add=new List<CodeInstruction>{new(OpCodes.Ldarg_0)};
        if(__originalMethod.Name=="MpQueueOffensive"||__originalMethod.Name=="MpPurgeQueue")
        {
            var locals=__originalMethod.GetMethodBody()!.LocalVariables;
            var closure=locals[0].LocalType;
            var factionFields=closure.GetFields(All).Where(field=>field.FieldType==typeof(Faction)).ToArray();
            if(factionFields.Length!=1) throw new InvalidOperationException("Attacker closure field missing or ambiguous / 进攻方闭包字段缺失或不唯一。");
            add.Add(new(OpCodes.Ldloc_0));add.Add(new(OpCodes.Ldfld,factionFields[0]));
        }
        else if(__originalMethod.Name=="MlQueueCrusadeOffensive")
        {
            var f=B.Field("mlImperium");
            if(f.FieldType!=typeof(Faction)) throw new InvalidOperationException("Crusade attacker mismatch.");
            add.Add(new(OpCodes.Ldarg_0));add.Add(new(OpCodes.Ldfld,f));
        }
        else if(__originalMethod.Name=="N6OffensiveNow") add.Add(new(OpCodes.Ldarg_1));
        else throw new InvalidOperationException("Unsupported ordered target caller / 不支持的有序目标选择入口。");
        add.Add(new(OpCodes.Call,Own(nameof(FilterTargets))));
        Before(il,at,add.ToArray());
        return il;
    }
    internal static IEnumerable<CodeInstruction> FatedTargetTranspiler(IEnumerable<CodeInstruction> source,MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="YrFateTarget")throw new InvalidOperationException("Unexpected YrFateTarget target / YrFateTarget 目标方法不匹配。");
        var il=source.ToList();
        int at=Single(il,c=>GenericCall(c,"Verse.GenCollection","RandomElementWithFallback",typeof(Settlement),2),__originalMethod.Name);
        if(at<2||il[at-1].opcode!=OpCodes.Ldnull||!GenericCall(il[at-2],"System.Linq.Enumerable","Where",typeof(Settlement),2))
            throw new InvalidOperationException("Fate candidate sequence mismatch.");
        Before(il,at-1,new(OpCodes.Ldarg_0),new(OpCodes.Ldarg_1),new(OpCodes.Call,Own(nameof(FilterTargets))));
        return il;
    }
    internal static IEnumerable<CodeInstruction> AutoRetakeTranspiler(IEnumerable<CodeInstruction> source,MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="WorldWarTreeQuarterAutoRetake")throw new InvalidOperationException("Unexpected auto-retake target / 世界大战自动收复目标方法不匹配。");
        var il=source.ToList();
        int at=Single(il,c=>GenericCall(c,"Verse.GenCollection","RandomElementWithFallback",typeof(Faction),2),__originalMethod.Name);
        if(at<2||il[at-1].opcode!=OpCodes.Ldnull||!GenericCall(il[at-2],"System.Linq.Enumerable","Where",typeof(Faction),2))
            throw new InvalidOperationException("Retake candidate sequence mismatch.");
        if(__originalMethod.GetMethodBody()!.LocalVariables[4].LocalType!=typeof(Settlement))
            throw new InvalidOperationException("Retake target local mismatch.");
        // Copy an existing correctly encoded load for local 4.
        var load=il.FirstOrDefault(c=>(c.opcode==OpCodes.Ldloc||c.opcode==OpCodes.Ldloc_S)&&c.operand is LocalBuilder b&&b.LocalIndex==4)
            ??throw new InvalidOperationException("Retake local load missing.");
        Before(il,at-1,new(OpCodes.Ldarg_0),new(load.opcode,load.operand),new(OpCodes.Call,Own(nameof(FilterAttackers))));
        return il;
    }

    // Only the quest caller is modified. Land purchase calls the same reachability method
    // and must remain entirely unaffected. Pass through all original out/ref values.
    private static bool QuestReachable(object component,Faction attacker,Settlement target,ref int cost,ref string reason,bool option)
    {
        var method=B.Method("OrderLikeReachable",typeof(Faction),typeof(Settlement),typeof(int).MakeByRefType(),typeof(string).MakeByRefType(),typeof(bool));
        object?[] args={attacker,target,cost,reason,option};
        bool native;
        try {native=(bool)method.Invoke(component,args)!;}
        catch(TargetInvocationException e) when(e.InnerException!=null){ExceptionDispatchInfo.Capture(e.InnerException).Throw();throw;}
        cost=(int)args[2]!;reason=(string?)args[3]??string.Empty;
        if(!native||AuditHooks.Allowed(component,attacker,target))return native;
        reason="Geopolitical Warfare: no eligible military route. / 地缘战争：没有符合条件的军事路线。";
        return false;
    }
    internal static IEnumerable<CodeInstruction> QuestTranspiler(IEnumerable<CodeInstruction> source,MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="WorldWarQuestPickAssault")throw new InvalidOperationException("Unexpected world-war assault quest target / 世界大战突击任务目标方法不匹配。");
        var il=source.ToList();
        var method=B.Method("OrderLikeReachable",typeof(Faction),typeof(Settlement),typeof(int).MakeByRefType(),typeof(string).MakeByRefType(),typeof(bool));
        int at=Single(il,c=>c.Calls(method),__originalMethod.Name);
        il[at].opcode=OpCodes.Call;il[at].operand=Own(nameof(QuestReachable));
        return il;
    }
}
