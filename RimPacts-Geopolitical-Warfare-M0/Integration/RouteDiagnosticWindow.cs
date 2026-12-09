using System.Reflection;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using HarmonyLib;

namespace GeopoliticalWarfare.Integration;

// Read-only, on-demand diagnostic. The selected settlement identifies the attacker
// faction: the real rule still searches from all of that faction's valid settlements.
internal sealed class RouteDiagnosticWindow : Window
{
    private Settlement? source,target;
    private string result="Choose two settlements, then calculate. / 请选择两个据点，然后计算。";
    public override Vector2 InitialSize => new(720,560);
    private RouteDiagnosticWindow(Settlement? selected)
    {
        target=selected;doCloseX=true;doCloseButton=true;absorbInputAroundWindow=true;
    }
    internal static void Open(Settlement? selected)
    {
        if(Current.Game==null || Find.World==null)
        {
            Messages.Message("Load a world before using the GWP diagnostic. / 使用 GWP 诊断前请先加载世界。",MessageTypeDefOf.RejectInput,false);
            return;
        }
        Find.WindowStack.Add(new RouteDiagnosticWindow(selected));
    }
    private static string Label(Settlement? s)=>s==null?"Select settlement / 选择据点":s.LabelCap+" ["+s.Faction?.Name+"] (tile / 地块 "+s.Tile.tileId+")";
    private void Select(bool attacker)
    {
        var options=Find.WorldObjects.Settlements
            .Where(s=>s!=null&&!s.Destroyed&&s.Faction!=null&&s.Tile.Valid)
            .OrderBy(s=>s.Faction.Name).ThenBy(s=>s.Label)
            .Select(s=>new FloatMenuOption(Label(s),()=>
            {
                if(attacker)source=s;else target=s;
                result="Selection changed. Calculate again. / 选择已更改，请重新计算。";
            })).ToList();
        if(options.Count==0)options.Add(new FloatMenuOption("No valid settlements / 没有有效据点",null));
        Find.WindowStack.Add(new FloatMenu(options));
    }
    private void Calculate()
    {
        if(source==null||target==null||source.Destroyed||target.Destroyed){result="Select two existing settlements. / 请选择两个现存据点。";return;}
        try
        {
            var assemblies=AppDomain.CurrentDomain.GetAssemblies().Where(a=>a.GetType("RimPacts.WorldComponent_RimPacts",false)!=null).ToArray();
            if(assemblies.Length!=1)throw new InvalidOperationException("Expected one loaded RimPacts assembly / 预期恰好加载一个 RimPacts 程序集。");
            var bridge=AuditHooks.Bridge??new RimPactsBridge(assemblies[0]);
            var component=Find.World.GetComponent(bridge.Component)??throw new InvalidOperationException("RimPacts world component unavailable / RimPacts 世界组件不可用。");
            var snapshot=new RimPactsBridge.Snapshot(bridge,component,GwpSettings.CurrentLimit,GwpSettings.CurrentRules);
            var attacker=snapshot.EffectiveOwner(source);var defender=snapshot.EffectiveOwner(target);
            if(attacker==null||defender==null||attacker==defender){result="Select settlements with different current owners. / 请选择当前所有者不同的据点。";return;}
            var admission=snapshot.Check(attacker,target);
            decimal limit=snapshot.LimitFor(attacker,defender);
            string explanation=admission.Reason switch
            {
                AdmissionReason.Allowed=>"At least one minimum-cost route meets the configured rules. / 至少存在一条符合当前规则的最低成本路线。",
                AdmissionReason.NoSource=>"No eligible origin settlement for the attacker. / 进攻方没有符合条件的出发据点。",
                AdmissionReason.EnemyDepthBlocked=>"Every minimum-cost route crosses another formally warring enemy settlement. / 所有最低成本路线都会穿过另一个正式交战方据点。",
                _=>"No route within the configured budget, or terrain / political transit blocks the route. / 预算内没有路线，或路线受到地形及政治通行规则阻挡。"
            };
            result="Distance rule / 距离规则: "+(admission.Allowed?"ALLOWED / 允许":"REJECTED / 拒绝")+"\n"+
                "Attacker / 进攻方: "+attacker.Name+" | Defender / 防守方: "+defender.Name+"\n"+
                "War budget / 战争预算: "+limit+" ("+(snapshot.HasWorldWar(attacker,defender)?"world war / 世界大战":"normal / 常规战争")+")\n"+
                "Valid origin tiles / 有效出发据点数: "+snapshot.OriginCount(attacker)+"\n"+
                "Minimum cost within budget / 预算内最低成本: "+(admission.MinimumCost?.ToString("0.####")??"not found / 未找到")+"\n"+
                explanation+"\n"+
                "Distance eligibility only. RimPacts may still reject an attack for other reasons. / 本诊断只检查距离准入；RimPacts 仍可能因其他原因拒绝攻击。";
        }
        catch(Exception ex)
        {
            result="Diagnostic unavailable / 诊断不可用: "+ex.GetBaseException().Message;
            Log.Warning("[RimPacts GWP] "+result);
        }
    }
    public override void DoWindowContents(Rect inRect)
    {
        var listing=new Listing_Standard();
        listing.Begin(inRect);
        listing.Label("GWP military route diagnostic / GWP 军事路线诊断");
        listing.Label("Attacker faction (select any of its settlements; all valid origins are used) / 进攻方阵营（选择其任意据点，系统会使用全部有效出发点）");
        if(listing.ButtonText(Label(source)))Select(true);
        listing.Label("Target settlement / 目标据点");
        if(listing.ButtonText(Label(target)))Select(false);
        if(listing.ButtonText("Calculate distance eligibility / 计算距离准入"))Calculate();
        listing.GapLine();
        listing.Label(result,205f);
        listing.End();
    }
}

// Separate optional UI-only hook; never changes world-object commands or war state.
internal static class DiagnosticGizmo
{
    private const string Id="luckierboria.rimpacts.geopoliticalwarfare.diagnostic";
    internal static void Install()
    {
        try
        {
            var method=AccessTools.Method(typeof(Settlement),"GetGizmos",Type.EmptyTypes);
            if(method==null || !typeof(IEnumerable<Gizmo>).IsAssignableFrom(method.ReturnType))return;
            var postfix=AccessTools.Method(typeof(DiagnosticGizmo),nameof(Add));
            new Harmony(Id).Patch(method,postfix:new HarmonyMethod(postfix));
        }
        catch(Exception ex){Log.Warning("[RimPacts GWP] World-map diagnostic button unavailable; use Mod Settings. / 世界地图诊断按钮不可用，请使用 Mod 设置。 "+ex.Message);}
    }
    private static IEnumerable<Gizmo> Add(IEnumerable<Gizmo> __result,WorldObject __instance)
    {
        foreach(var gizmo in __result)yield return gizmo;
        if(__instance is Settlement s)
            yield return new Command_Action { defaultLabel="GWP route check / GWP 路线检查",defaultDesc="Inspect distance eligibility for an attack on this settlement. / 检查攻击该据点是否符合距离准入规则。",action=()=>RouteDiagnosticWindow.Open(s) };
    }
}
