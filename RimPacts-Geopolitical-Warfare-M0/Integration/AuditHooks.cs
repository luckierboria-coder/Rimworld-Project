using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace GeopoliticalWarfare.Integration;

// Runtime hooks are installed only after explicit opt-in and exact target fingerprint checks.
// Live Harmony execution and in-game behavior still require disposable-save validation.
internal static class AuditHooks
{
    internal static RimPactsBridge? Bridge { get; private set; }
    internal static void Bind(RimPactsBridge bridge) => Bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
    internal static decimal NormalLimit => GwpSettings.CurrentLimit;
    [ThreadStatic] private static Scope? scope;
    internal sealed class Scope
    {
        internal readonly object Component;
        internal RimPactsBridge.Snapshot? Snapshot;
        internal Scope(object component) => Component=component;
    }
    internal static RimPactsBridge B => Bridge ?? throw new InvalidOperationException("Bridge not bound.");
    internal static object? CurrentComponent => scope?.Component;
    internal static void Unbind() => Bridge = null;
    internal static void BeginScope(object __instance, out Scope? __state)
    {
        __state=scope;scope=new Scope(__instance);
    }
    internal static Exception? EndScope(Exception? __exception, Scope? __state)
    {
        scope=__state;return __exception;
    }
    internal static RimPactsBridge.Snapshot? SnapshotFor(object component)
    {
        try
        {
            return scope!=null&&ReferenceEquals(scope.Component,component)
                ? scope.Snapshot??=new RimPactsBridge.Snapshot(B,component,NormalLimit,GwpSettings.CurrentRules)
                : new RimPactsBridge.Snapshot(B,component,NormalLimit,GwpSettings.CurrentRules);
        }
        catch(Exception ex)
        {
            Log.ErrorOnce("RimPacts GWP could not build a current political snapshot; rejecting this attack safely. "+ex, 0x47575001);
            return null;
        }
    }
    internal static bool Check(RimPactsBridge.Snapshot snapshot,Faction attacker,Settlement target)
    {
        try
        {
            var result=snapshot.Check(attacker,target);
            if(!result.Allowed && GwpSettings.DebugLoggingEnabled)
                Log.Message("[RimPacts GWP] Rejected route: "+attacker+" -> "+target.Faction+"; tile="+target.Tile.tileId+
                    "; reason="+result.Reason+"; minimumCost="+(result.MinimumCost?.ToString()??"none"));
            return result.Allowed;
        }
        catch(Exception ex)
        {
            Log.ErrorOnce("RimPacts GWP route check failed; rejecting this attack safely. "+ex, 0x47575002);
            return false;
        }
    }
    internal static bool Check(RimPactsBridge.Snapshot snapshot,Faction attacker,Faction? defender,PlanetTile tile)
    {
        try
        {
            var result=snapshot.Check(attacker,defender,tile);
            if(!result.Allowed && GwpSettings.DebugLoggingEnabled)
                Log.Message("[RimPacts GWP] Rejected map route: "+attacker+" -> "+defender+
                    "; tile="+tile.tileId+"; reason="+result.Reason+"; minimumCost="+(result.MinimumCost?.ToString()??"none"));
            return result.Allowed;
        }
        catch(Exception ex)
        {
            Log.ErrorOnce("RimPacts GWP map route check failed; rejecting this attack safely. "+ex, 0x47575003);
            return false;
        }
    }
    internal static bool Allowed(object component,Faction attacker,Settlement target)
    {
        if(attacker==null||target==null) return false;
        var snapshot=SnapshotFor(component);
        return snapshot!=null&&Check(snapshot,attacker,target);
    }
    internal static bool AllowedMap(object component,Faction attacker,Verse.Map map)
    {
        if(attacker==null || map==null || map.Parent==null) return false;
        var snapshot=SnapshotFor(component);
        if(snapshot==null)return false;
        if(map.Parent is Settlement settlement) return Check(snapshot,attacker,settlement);
        return Check(snapshot,attacker,map.Parent.Faction,map.Tile);
    }
    // Keep original CanTarget call and result; apply only additional qualification.
    // Native CanTarget already uses reject reason 7 as its default; no new array index.
    private static bool Filter(bool original,object component,Faction attacker,Settlement target,ref int reason)
    {
        if(!original||Allowed(component,attacker,target)) return original;
        reason=7;return false;
    }
    internal static void PuppetPostfix(object __instance,Settlement __0,ref string __1,ref bool __result)
    {
        if(!__result) return;
        var attacker=B.Puppet(__instance);
        if(attacker!=null&&Allowed(__instance,attacker,__0)) return;
        __result=false;__1="Geopolitical Warfare: no eligible military route.";
    }
    internal static void SpecialBlockedPostfix(object __instance,Faction __0,Faction __1,Settlement __2,ref string __result)
    {
        if(string.IsNullOrEmpty(__result)&&!Allowed(__instance,__0,__2))
            __result="Geopolitical Warfare: no eligible military route.";
    }
    private static CodeInstruction Copy(CodeInstruction c) => new(c.opcode,c.operand);
    // Verified local load sequences in the 1.7 RimPacts binary. Reject changed shapes,
    // including missing or duplicate calls, rather than emit an unsafe patch.
    internal static IEnumerable<CodeInstruction> TargetTranspiler(IEnumerable<CodeInstruction> source,MethodBase __originalMethod)
    {
        var il=source.ToList();
        int[] indices=il.Select((c,i)=>(c,i)).Where(x=>x.c.Calls(B.CanTarget)).Select(x=>x.i).ToArray();
        if(indices.Length!=1) throw new InvalidOperationException("Unexpected CanTarget call count in "+__originalMethod.Name);
        int n=indices[0];
        var result=new List<CodeInstruction>();
        var filter=typeof(AuditHooks).GetMethod(nameof(Filter),BindingFlags.Static|BindingFlags.NonPublic)!;
        bool LoadLocal(CodeInstruction c)=>c.opcode==OpCodes.Ldloc||c.opcode==OpCodes.Ldloc_S||c.opcode==OpCodes.Ldloc_0||c.opcode==OpCodes.Ldloc_1||c.opcode==OpCodes.Ldloc_2||c.opcode==OpCodes.Ldloc_3;
        bool Addr(CodeInstruction c)=>c.opcode==OpCodes.Ldloca||c.opcode==OpCodes.Ldloca_S;
        if(__originalMethod==B.PickTarget){
            if(n<4||il[n-4].opcode!=OpCodes.Ldarg_0||!LoadLocal(il[n-3])||il[n-2].opcode!=OpCodes.Ldarg_2||!Addr(il[n-1]))
                throw new InvalidOperationException("PickTarget IL mismatch.");
            result.AddRange(new[]{new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldarg_1),Copy(il[n-3]),Copy(il[n-1])});
        }else if(__originalMethod==B.TtWarTry){
            if(n<5||il[n-5].opcode!=OpCodes.Ldarg_0||!LoadLocal(il[n-4])||!LoadLocal(il[n-3])||!Addr(il[n-1])||
                il[n-2].operand is not MethodInfo getter||getter.Name!="get_Faction")
                throw new InvalidOperationException("TtWarTry IL mismatch.");
            result.AddRange(new[]{new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldarg_1),Copy(il[n-4]),Copy(il[n-1])});
        }else if(__originalMethod==B.ProcessOffensivePlans){
            if(n<6||il[n-6].opcode!=OpCodes.Ldarg_0||!LoadLocal(il[n-5])||!Equals(il[n-4].operand,B.PlanTarget)||
                !LoadLocal(il[n-3])||!Equals(il[n-2].operand,B.PlanDefender)||!Addr(il[n-1]))
                throw new InvalidOperationException("ProcessOffensivePlans IL mismatch.");
            result.AddRange(new[]{new CodeInstruction(OpCodes.Ldarg_0),Copy(il[n-5]),new CodeInstruction(OpCodes.Ldfld,B.PlanAttacker),Copy(il[n-5]),Copy(il[n-4]),Copy(il[n-1])});
        }else throw new InvalidOperationException("Unsupported qualification caller.");
        result.Add(new CodeInstruction(OpCodes.Call,filter));
        il.InsertRange(n+1,result);
        return il;
    }
}
