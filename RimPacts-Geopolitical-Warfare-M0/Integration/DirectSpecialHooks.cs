using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace GeopoliticalWarfare.Integration;

// Exact RimPacts 1.7 call-site adapters. Installed only by the fingerprint-gated opt-in installer.
// Their runtime behavior still requires a disposable-save smoke test.
internal static class DirectSpecialHooks
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private static MethodInfo Check => typeof(DirectOrderHooks).GetMethod(nameof(DirectOrderHooks.CheckOrder), All)!;
    private static MethodInfo Own(string name) => typeof(DirectSpecialHooks).GetMethod(name, All)!;

    private static int Single(List<CodeInstruction> il, Func<CodeInstruction, bool> predicate, string name)
    {
        var matches = il.Select((c, i) => (c, i)).Where(x => predicate(x.c)).Select(x => x.i).ToArray();
        if (matches.Length != 1) throw new InvalidOperationException("Unexpected IL anchor count in " + name);
        return matches[0];
    }

    private static int LocalIndex(CodeInstruction c)
    {
        if (c.operand is LocalBuilder b) return b.LocalIndex;
        if (c.operand is byte u) return u;
        if (c.operand is sbyte s) return s;
        if (c.operand is int i) return i;
        return -1;
    }

    private static bool IsCall(CodeInstruction c, string owner, string name) =>
        (c.opcode == OpCodes.Call || c.opcode == OpCodes.Callvirt) &&
        c.operand is MethodInfo m && m.DeclaringType?.FullName == owner && m.Name == name;

    private static bool IsPendingCtor(CodeInstruction c) =>
        c.opcode == OpCodes.Newobj && c.operand is ConstructorInfo ctor &&
        ctor.DeclaringType?.FullName == "RimPacts.PendingConquest";

    private static bool IsI4Constant(CodeInstruction c) =>
        c.opcode == OpCodes.Ldc_I4 || c.opcode == OpCodes.Ldc_I4_S ||
        c.opcode == OpCodes.Ldc_I4_M1 ||
        c.opcode == OpCodes.Ldc_I4_0 || c.opcode == OpCodes.Ldc_I4_1 ||
        c.opcode == OpCodes.Ldc_I4_2 || c.opcode == OpCodes.Ldc_I4_3 ||
        c.opcode == OpCodes.Ldc_I4_4 || c.opcode == OpCodes.Ldc_I4_5 ||
        c.opcode == OpCodes.Ldc_I4_6 || c.opcode == OpCodes.Ldc_I4_7 ||
        c.opcode == OpCodes.Ldc_I4_8;

    private static FieldInfo ClosureField(MethodBase method, int local, string field, Type expected)
    {
        var locals = method.GetMethodBody()?.LocalVariables ?? throw new InvalidOperationException("No method body.");
        if (local < 0 || local >= locals.Count) throw new InvalidOperationException("Closure local out of range.");
        var f = locals[local].LocalType.GetField(field, All);
        if (f == null || f.FieldType != expected) throw new InvalidOperationException("Unexpected closure field: " + field);
        return f;
    }

    private static void InsertBefore(List<CodeInstruction> il, int at, List<CodeInstruction> injected)
    {
        if (at < 0 || at >= il.Count || il[at].blocks.Count != 0)
            throw new InvalidOperationException("Unexpected exception-region boundary.");
        injected[0].labels.AddRange(il[at].labels);
        il[at].labels.Clear();
        il.InsertRange(at, injected);
    }

    private static void GuardBefore(List<CodeInstruction> il, int at, ILGenerator generator,
        IEnumerable<CodeInstruction> condition, IEnumerable<CodeInstruction> denied)
    {
        var go = generator.DefineLabel();
        var original = il[at];
        var oldLabels=original.labels.ToList();
        original.labels.Clear();
        var injected = condition.ToList();
        injected[0].labels.AddRange(oldLabels);
        injected.Add(new CodeInstruction(OpCodes.Call, Check));
        injected.Add(new CodeInstruction(OpCodes.Brtrue, go));
        injected.AddRange(denied);
        original.labels.Add(go);
        if(original.blocks.Count!=0)throw new InvalidOperationException("Unexpected exception-region boundary.");
        il.InsertRange(at, injected);
    }

    // AtFrontAttack chooses a target, then rolls a random delay before queueing.
    // Check before the RNG draw so rejected remote attacks do not perturb the world RNG.
    internal static IEnumerable<CodeInstruction> AtFrontAttackTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="AtFrontAttack") throw new InvalidOperationException("Unexpected AtFrontAttack target / AtFrontAttack 目标方法不匹配。");
        var il = source.ToList();
        var body = __originalMethod.GetMethodBody()!;
        if (body.LocalVariables[7].LocalType != typeof(Faction) || body.LocalVariables[16].LocalType != typeof(Settlement))
            throw new InvalidOperationException("AtFrontAttack local layout changed.");
        var attacker = ClosureField(__originalMethod, 0, "h", typeof(Faction));
        int range = Single(il, c => IsCall(c, "Verse.Rand", "RangeInclusive"), __originalMethod.Name);
        int at = range - 3;
        if (at < 0 || il[at].opcode != OpCodes.Ldarg_S || LocalIndex(il[at]) != 6 ||
            !IsI4Constant(il[at + 1]) || !IsI4Constant(il[at + 2]))
            throw new InvalidOperationException("AtFrontAttack RNG anchor mismatch.");
        GuardBefore(il, at, generator, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldloc_0),
            new CodeInstruction(OpCodes.Ldfld, attacker),
            new CodeInstruction(OpCodes.Ldloc_S, (byte)16)
        }, new[] { new CodeInstruction(OpCodes.Ldstr, string.Empty), new CodeInstruction(OpCodes.Ret) });
        return il;
    }

    // AtTargetStrike selects an attacker and target owner before changing the active target state.
    internal static IEnumerable<CodeInstruction> AtTargetStrikeTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="AtTargetStrike") throw new InvalidOperationException("Unexpected AtTargetStrike target / AtTargetStrike 目标方法不匹配。");
        var il = source.ToList();
        if (__originalMethod.GetMethodBody()!.LocalVariables[4].LocalType != typeof(Faction) ||
            __originalMethod.GetMethodBody()!.LocalVariables[5].LocalType != typeof(Faction))
            throw new InvalidOperationException("AtTargetStrike local layout changed.");
        var target = ClosureField(__originalMethod, 0, "s", typeof(Settlement));
        int assignedDefender = Single(il, c => c.opcode == OpCodes.Stloc_S && LocalIndex(c) == 5, __originalMethod.Name);
        GuardBefore(il, assignedDefender + 1, generator, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldloc_S, (byte)4),
            new CodeInstruction(OpCodes.Ldloc_0),
            new CodeInstruction(OpCodes.Ldfld, target)
        }, new[] { new CodeInstruction(OpCodes.Ret) });
        return il;
    }

    // AxRaidOpen logs the chosen raid immediately before creating its conquest plan.
    // The stack already contains the log string; pop it only on the denied branch.
    internal static IEnumerable<CodeInstruction> AxRaidOpenTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="AxRaidOpen" || (__originalMethod as MethodInfo)?.ReturnType != typeof(bool))
            throw new InvalidOperationException("AxRaidOpen method mismatch.");
        var il = source.ToList();
        if (__originalMethod.GetMethodBody()!.LocalVariables[1].LocalType != typeof(Settlement))
            throw new InvalidOperationException("AxRaidOpen target local mismatch.");
        var attacker = ClosureField(__originalMethod, 0, "blood", typeof(Faction));
        int log = Single(il, c => IsCall(c, "RimPacts.RptLog", "Msg"), __originalMethod.Name);
        var go = generator.DefineLabel();
        var original = il[log];
        var oldLabels=original.labels.ToList();
        original.labels.Clear();
        var injected = new List<CodeInstruction>
        {
            new(OpCodes.Ldarg_0), new(OpCodes.Ldloc_0), new(OpCodes.Ldfld, attacker),
            new(OpCodes.Ldloc_1), new(OpCodes.Call, Check), new(OpCodes.Brtrue, go),
            new(OpCodes.Pop), new(OpCodes.Ldc_I4_0), new(OpCodes.Ret)
        };
        injected[0].labels.AddRange(oldLabels);
        original.labels.Add(go);
        if(original.blocks.Count!=0)throw new InvalidOperationException("Unexpected exception-region boundary.");
        il.InsertRange(log, injected);
        return il;
    }

    // AdRetakeTry chooses its delay with RangeInclusive. Reject before consuming RNG.
    internal static IEnumerable<CodeInstruction> AdRetakeTryTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="AdRetakeTry") throw new InvalidOperationException("Unexpected AdRetakeTry target / AdRetakeTry 目标方法不匹配。");
        var il = source.ToList();
        var target = ClosureField(__originalMethod, 0, "holy", typeof(Settlement));
        int range = Single(il, c => IsCall(c, "Verse.Rand", "RangeInclusive"), __originalMethod.Name);
        int at = range - 2;
        if (at < 0 || !IsI4Constant(il[at]) || !IsI4Constant(il[at + 1]))
            throw new InvalidOperationException("AdRetakeTry RNG anchor mismatch.");
        GuardBefore(il, at, generator, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Ldloc_0), new CodeInstruction(OpCodes.Ldfld, target)
        }, new[] { new CodeInstruction(OpCodes.Ret) });
        return il;
    }

    // Developer spectate command: filter the selected target before any conquest object is created.
    internal static IEnumerable<CodeInstruction> NxDevSpectatePairTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="NxDevSpectatePair" || __originalMethod.GetMethodBody()!.LocalVariables[3].LocalType != typeof(Settlement))
            throw new InvalidOperationException("NxDevSpectatePair method mismatch.");
        var il = source.ToList();
        int ctor = Single(il, IsPendingCtor, __originalMethod.Name);
        GuardBefore(il, ctor, generator, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Ldloc_3)
        }, new[] { new CodeInstruction(OpCodes.Ret) });
        return il;
    }

    internal static IEnumerable<CodeInstruction> TtWarnChosenTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="TtWarnChosen" ||
            __originalMethod.GetMethodBody()!.LocalVariables[1].LocalType != typeof(Faction) ||
            __originalMethod.GetMethodBody()!.LocalVariables[2].LocalType != typeof(Settlement))
            throw new InvalidOperationException("TtWarnChosen method mismatch.");
        var il = source.ToList();
        int ctor = Single(il, IsPendingCtor, __originalMethod.Name);
        GuardBefore(il, ctor, generator, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldloc_1),
            new CodeInstruction(OpCodes.Ldloc_2)
        }, new[] { new CodeInstruction(OpCodes.Ret) });
        return il;
    }

    internal static IEnumerable<CodeInstruction> RkPmcRogueStrikeTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="RkPmcRogueStrike" ||
            __originalMethod.GetMethodBody()!.LocalVariables[5].LocalType != typeof(Settlement))
            throw new InvalidOperationException("RkPmcRogueStrike method mismatch.");
        var il = source.ToList();
        var attacker = ClosureField(__originalMethod, 0, "pmc", typeof(Faction));
        int ctor = Single(il, IsPendingCtor, __originalMethod.Name);
        int at = ctor - 2;
        if (at < 0 || il[at].opcode != OpCodes.Ldarg_0 || il[at + 1].operand is not FieldInfo list || list.Name != "pendingConquests")
            throw new InvalidOperationException("RkPmcRogueStrike queue anchor mismatch.");
        GuardBefore(il, at, generator, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldloc_0),
            new CodeInstruction(OpCodes.Ldfld, attacker), new CodeInstruction(OpCodes.Ldloc_S, (byte)5)
        }, new[] { new CodeInstruction(OpCodes.Ret) });
        return il;
    }

    internal static IEnumerable<CodeInstruction> RkSdPurgeStartTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="RkSdPurgeStart" || (__originalMethod as MethodInfo)?.ReturnType != typeof(bool) ||
            __originalMethod.GetMethodBody()!.LocalVariables[1].LocalType != typeof(Settlement))
            throw new InvalidOperationException("RkSdPurgeStart method mismatch.");
        var il = source.ToList();
        int ctor = Single(il, IsPendingCtor, __originalMethod.Name);
        int at = ctor - 2;
        if (at < 0 || il[at].opcode != OpCodes.Ldarg_0 || il[at + 1].operand is not FieldInfo list || list.Name != "pendingConquests")
            throw new InvalidOperationException("RkSdPurgeStart queue anchor mismatch.");
        GuardBefore(il, at, generator, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Ldloc_1)
        }, new[] { new CodeInstruction(OpCodes.Ldc_I4_0), new CodeInstruction(OpCodes.Ret) });
        return il;
    }

    private static bool HasLegalVnTarget(object component, object closure, Func<Settlement, bool> originalPredicate)
    {
        var nestedFields = closure.GetType().GetFields(All).Where(field =>
            field.FieldType.GetFields(All).Count(candidate=>candidate.FieldType==typeof(Faction))==1).ToArray();
        if(nestedFields.Length!=1)
            throw new InvalidOperationException("Vn punitive nested closure is missing or ambiguous / Vn 惩罚行动的嵌套闭包缺失或不唯一。");
        var nested = nestedFields[0].GetValue(closure) ?? throw new InvalidOperationException("Vn punitive closure missing / Vn 惩罚行动闭包为空。");
        var attackerFields = nested.GetType().GetFields(All).Where(field=>field.FieldType==typeof(Faction)).ToArray();
        if(attackerFields.Length!=1)
            throw new InvalidOperationException("Vn punitive attacker field is missing or ambiguous / Vn 惩罚行动进攻方字段缺失或不唯一。");
        var attackerField = attackerFields[0];
        var attacker = attackerField.GetValue(nested) as Faction;
        if (attacker == null) return false;
        var snapshot=AuditHooks.SnapshotFor(component);
        if(snapshot==null)return false;
        foreach (var settlement in Find.WorldObjects.Settlements)
            if (originalPredicate(settlement) && AuditHooks.Check(snapshot,attacker,settlement))
                return true;
        return false;
    }

    // VnPunitiveRun deducts faction power before it selects a concrete settlement.
    // First preflight the exact original eligibility predicate; then filter the later ordered pool.
    internal static IEnumerable<CodeInstruction> VnPunitiveRunTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="VnPunitiveRun") throw new InvalidOperationException("Unexpected VnPunitiveRun target / VnPunitiveRun 目标方法不匹配。");
        var il = source.ToList();
        var locals = __originalMethod.GetMethodBody()!.LocalVariables;
        if (locals[5].LocalType.GetFields(All).Count(field =>
                field.FieldType.GetFields(All).Any(candidate=>candidate.FieldType==typeof(Faction))) != 1 ||
            locals[12].LocalType != typeof(Settlement))
            throw new InvalidOperationException("VnPunitiveRun closure/local layout changed / VnPunitiveRun 闭包或局部变量结构已变化。");
        var closure = locals[5].LocalType;
        var predicates = closure.GetMethods(All).Where(method => method.ReturnType == typeof(bool) &&
            method.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{typeof(Settlement)})).ToArray();
        if (predicates.Length != 1)
            throw new InvalidOperationException("VnPunitiveRun candidate predicate is missing or ambiguous / VnPunitiveRun 候选谓词缺失或不唯一。");
        var predicate = predicates[0];
        var delegateCtor = typeof(Func<Settlement, bool>).GetConstructor(new[] { typeof(object), typeof(IntPtr) })
            ?? throw new MissingMethodException("Func<Settlement,bool> delegate constructor.");

        int offsetPower = Single(il, c => IsCall(c, "RimPacts.WorldComponent_RimPacts", "OffsetPower"), __originalMethod.Name);
        int preflightAt = offsetPower - 4;
        if (preflightAt < 0 || il[preflightAt].opcode != OpCodes.Ldarg_0 ||
            LocalIndex(il[preflightAt + 1]) != 5 || il[preflightAt + 2].operand is not FieldInfo targetFaction || targetFaction.Name != "t" ||
            il[preflightAt + 3].opcode != OpCodes.Ldc_I4_S)
            throw new InvalidOperationException("VnPunitiveRun pre-charge anchor mismatch.");
        GuardBefore(il, preflightAt, generator, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldloc_S, (byte)5),
            new CodeInstruction(OpCodes.Ldloc_S, (byte)5),
            new CodeInstruction(OpCodes.Ldftn, predicate),
            new CodeInstruction(OpCodes.Newobj, delegateCtor),
            new CodeInstruction(OpCodes.Call, Own(nameof(HasLegalVnTarget)))
        }, new[] { new CodeInstruction(OpCodes.Ret) });

        int where = Single(il, c => c.operand is MethodInfo m &&
            m.DeclaringType == typeof(Enumerable) && m.Name == "Where" && m.IsGenericMethod &&
            m.GetGenericArguments().SequenceEqual(new[] { typeof(Settlement) }) && m.GetParameters().Length == 2,
            __originalMethod.Name);
        var nested = closure.GetFields(All).Single(field =>
            field.FieldType.GetFields(All).Count(candidate=>candidate.FieldType==typeof(Faction))==1);
        var attacker = nested.FieldType.GetFields(All).Single(field=>field.FieldType==typeof(Faction));
        InsertBefore(il, where + 1, new List<CodeInstruction>
        {
            new(OpCodes.Ldarg_0), new(OpCodes.Ldloc_S, (byte)5),
            new(OpCodes.Ldfld, nested), new(OpCodes.Ldfld, attacker),
            new(OpCodes.Call, typeof(SpecialCandidateHooks).GetMethod(nameof(SpecialCandidateHooks.FilterTargets), All)!)
        });
        return il;
    }

    // The original-owner revolt path must be checked before it mutates corridor/revolt state.
    internal static IEnumerable<CodeInstruction> TryRevertConqueredTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="TryRevertConquered"||(__originalMethod as MethodInfo)?.ReturnType!=typeof(string))
            throw new InvalidOperationException("TryRevertConquered method mismatch.");
        var il=source.ToList();
        var target=ClosureField(__originalMethod,0,"s",typeof(Settlement));
        int blockers=Single(il,c=>IsCall(c,"RimPacts.WorldComponent_RimPacts","ConquestBlockersNow"),__originalMethod.Name);
        int at=blockers-5;
        if(at<0||il[at].opcode!=OpCodes.Ldloc_0||il[at+1].operand is not FieldInfo s||s.Name!="s"||
           il[at+2].opcode!=OpCodes.Ldloc_2||LocalIndex(il[at+3])!=4||LocalIndex(il[at+4])!=5)
            throw new InvalidOperationException("TryRevertConquered early-check anchor mismatch.");
        GuardBefore(il,at,generator,new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldloc_2),
            new CodeInstruction(OpCodes.Ldloc_0),new CodeInstruction(OpCodes.Ldfld,target)
        },new[]{new CodeInstruction(OpCodes.Ldstr,"Geopolitical Warfare: no eligible military route. / 地缘战争：没有符合条件的军事路线。"),new CodeInstruction(OpCodes.Ret)});
        return il;
    }

    // Ft2StartTrack creates its persistent track before calling AnnounceOffensive.
    // Check after it has resolved the actual attacker/target, but before any tracking state is written.
    internal static IEnumerable<CodeInstruction> Ft2StartTrackTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="Ft2StartTrack"||(__originalMethod as MethodInfo)?.ReturnType.FullName!="RimPacts.Ft2Track")
            throw new InvalidOperationException("Ft2StartTrack method mismatch.");
        var il=source.ToList();
        var locals=__originalMethod.GetMethodBody()!.LocalVariables;
        if(locals[0].LocalType!=typeof(Settlement)||locals[1].LocalType!=typeof(Faction)||locals[2].LocalType!=typeof(Faction))
            throw new InvalidOperationException("Ft2StartTrack local layout changed.");
        int trackCtor=Single(il,c=>c.opcode==OpCodes.Newobj&&c.operand is ConstructorInfo ci&&ci.DeclaringType?.FullName=="RimPacts.Ft2Track",__originalMethod.Name);
        GuardBefore(il,trackCtor,generator,new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldloc_1),
            new CodeInstruction(OpCodes.Ldloc_0)
        },new[]{new CodeInstruction(OpCodes.Ldnull),new CodeInstruction(OpCodes.Ret)});
        return il;
    }

    // RlKnPurgeRaidStart uses PickTarget, but it also records the purge before announcing.
    // Ensure a null/no-route result cannot leave a phantom purge record behind.
    internal static IEnumerable<CodeInstruction> RlKnPurgeRaidStartTranspiler(IEnumerable<CodeInstruction> source, ILGenerator generator, MethodBase __originalMethod)
    {
        if(__originalMethod.Name!="RlKnPurgeRaidStart"||(__originalMethod as MethodInfo)?.ReturnType!=typeof(string))
            throw new InvalidOperationException("RlKnPurgeRaidStart method mismatch.");
        var il=source.ToList();
        var target=ClosureField(__originalMethod,0,"target",typeof(Settlement));
        int store=Single(il,c=>c.opcode==OpCodes.Stfld&&c.operand is FieldInfo f&&f.DeclaringType==__originalMethod.GetMethodBody()!.LocalVariables[0].LocalType&&f.Name=="target",__originalMethod.Name);
        GuardBefore(il,store+1,generator,new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Ldloc_0),new CodeInstruction(OpCodes.Ldfld,target)
        },new[]{new CodeInstruction(OpCodes.Ldstr,"Geopolitical Warfare: no eligible military route."),new CodeInstruction(OpCodes.Ret)});
        return il;
    }

    internal static bool LgcRisePrefix(object __instance,int __0,Faction __1,Faction __2,Settlement __3) =>
        DirectOrderHooks.CheckOrder(__instance,__1,__3);
    internal static bool EpPendPrefix(object __instance,int __0,Faction __1,Faction __2,Settlement __3) =>
        DirectOrderHooks.CheckOrder(__instance,__1,__3);
    internal static bool WfAnnouncePrefix(object __instance,int __0,Faction __1,Faction __2,Settlement __3) =>
        DirectOrderHooks.CheckOrder(__instance,__1,__3);

    // MlSkyReqTarget is static and called from both MlSkyReqBlock and MlSkyRequest.
    // Filter only its second (enemy-target) Where; the first Where builds the attacker's own
    // settlement set used by the original ordering function.
    internal static IEnumerable<CodeInstruction> MlSkyReqTargetTranspiler(IEnumerable<CodeInstruction> source, MethodBase __originalMethod)
    {
        if (__originalMethod.Name!="MlSkyReqTarget") throw new InvalidOperationException("Unexpected MlSkyReqTarget target / MlSkyReqTarget 目标方法不匹配。");
        var il=source.ToList();
        var whereCalls=il.Select((c,i)=>(c,i)).Where(x=>x.c.operand is MethodInfo m &&
            m.DeclaringType==typeof(Enumerable) && m.Name=="Where" && m.IsGenericMethod &&
            m.GetGenericArguments().SequenceEqual(new[]{typeof(Settlement)}) && m.GetParameters().Length==2)
            .Select(x=>x.i).ToArray();
        if(whereCalls.Length!=2)throw new InvalidOperationException("MlSkyReqTarget candidate pipeline changed.");
        int second=whereCalls[1];
        InsertBefore(il,second+1,new List<CodeInstruction>
        {
            new(OpCodes.Ldarg_0),
            new(OpCodes.Call,typeof(SpecialCandidateHooks).GetMethod(nameof(SpecialCandidateHooks.FilterTargetsCurrent),All)!)
        });
        return il;
    }

    internal static bool AnnouncePrefix(object __instance, Faction __0, Faction __1, Settlement __2) =>
        DirectOrderHooks.CheckOrder(__instance, __0, __2);

    internal static bool ResolveConquestPrefix(object __instance, Faction __0, Faction __1, Settlement __2) =>
        DirectOrderHooks.CheckOrder(__instance, __0, __2);

    internal static bool PuppetOrderPrefix(object __instance, Settlement __0, ref bool __result)
    {
        var attacker = AuditHooks.B.Puppet(__instance);
        if (attacker == null) return true;
        if (DirectOrderHooks.CheckOrder(__instance, attacker, __0)) return true;
        __result = false;
        return false;
    }
}
