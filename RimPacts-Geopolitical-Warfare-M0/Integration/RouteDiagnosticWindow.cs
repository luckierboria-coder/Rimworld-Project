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
    private string result="Choose two settlements, then calculate.";
    public override Vector2 InitialSize => new(650,480);
    private RouteDiagnosticWindow(Settlement? selected)
    {
        target=selected;doCloseX=true;doCloseButton=true;absorbInputAroundWindow=true;
    }
    internal static void Open(Settlement? selected)
    {
        if(Current.Game==null || Find.World==null)
        {
            Messages.Message("Load a world before using the GWP diagnostic.",MessageTypeDefOf.RejectInput,false);
            return;
        }
        Find.WindowStack.Add(new RouteDiagnosticWindow(selected));
    }
    private static string Label(Settlement? s)=>s==null?"Select settlement":s.LabelCap+" ["+s.Faction?.Name+"] (tile "+s.Tile.tileId+")";
    private void Select(bool attacker)
    {
        var options=Find.WorldObjects.Settlements
            .Where(s=>s!=null&&!s.Destroyed&&s.Faction!=null&&s.Tile.Valid)
            .OrderBy(s=>s.Faction.Name).ThenBy(s=>s.Label)
            .Select(s=>new FloatMenuOption(Label(s),()=>
            {
                if(attacker)source=s;else target=s;
                result="Selection changed. Calculate again.";
            })).ToList();
        if(options.Count==0)options.Add(new FloatMenuOption("No valid settlements",null));
        Find.WindowStack.Add(new FloatMenu(options));
    }
    private void Calculate()
    {
        if(source==null||target==null||source.Destroyed||target.Destroyed){result="Select two existing settlements.";return;}
        try
        {
            var assemblies=AppDomain.CurrentDomain.GetAssemblies().Where(a=>a.GetType("RimPacts.WorldComponent_RimPacts",false)!=null).ToArray();
            if(assemblies.Length!=1)throw new InvalidOperationException("Expected one loaded RimPacts assembly.");
            TargetFingerprint.Verify(assemblies[0],typeof(Faction).Assembly);
            var bridge=AuditHooks.Bridge??new RimPactsBridge(assemblies[0]);
            var component=Find.World.GetComponent(bridge.Component)??throw new InvalidOperationException("RimPacts world component unavailable.");
            var snapshot=new RimPactsBridge.Snapshot(bridge,component,GwpSettings.CurrentLimit,GwpSettings.CurrentRules);
            var attacker=snapshot.EffectiveOwner(source);var defender=snapshot.EffectiveOwner(target);
            if(attacker==null||defender==null||attacker==defender){result="Select settlements with different current owners.";return;}
            var admission=snapshot.Check(attacker,target);
            decimal limit=snapshot.LimitFor(attacker,defender);
            string explanation=admission.Reason switch
            {
                AdmissionReason.Allowed=>"At least one minimum-cost route meets the configured rules.",
                AdmissionReason.NoSource=>"No eligible origin settlement for the attacker.",
                AdmissionReason.EnemyDepthBlocked=>"Every minimum-cost route crosses another formally warring enemy settlement.",
                _=>"No route within the configured budget, or terrain / political transit blocks the route."
            };
            result="Distance rule: "+(admission.Allowed?"ALLOWED":"REJECTED")+"\n"+
                "Attacker: "+attacker.Name+" | Defender: "+defender.Name+"\n"+
                "War budget: "+limit+" ("+(snapshot.HasWorldWar(attacker,defender)?"world war":"normal")+")\n"+
                "Valid origin tiles: "+snapshot.OriginCount(attacker)+"\n"+
                "Minimum cost within budget: "+(admission.MinimumCost?.ToString("0.####")??"not found")+"\n"+
                explanation+"\n"+
                "Distance eligibility only. RimPacts may still reject an attack for other reasons.";
        }
        catch(Exception ex)
        {
            result="Diagnostic unavailable: "+ex.GetBaseException().Message;
            Log.Warning("[RimPacts GWP] "+result);
        }
    }
    public override void DoWindowContents(Rect inRect)
    {
        var listing=new Listing_Standard();
        listing.Begin(inRect);
        listing.Label("GWP military route diagnostic");
        listing.Label("Attacker faction (select any of its settlements; all valid origins are used)");
        if(listing.ButtonText(Label(source)))Select(true);
        listing.Label("Target settlement");
        if(listing.ButtonText(Label(target)))Select(false);
        if(listing.ButtonText("Calculate distance eligibility"))Calculate();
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
        catch(Exception ex){Log.Warning("[RimPacts GWP] World-map diagnostic button unavailable; use Mod Settings. "+ex.Message);}
    }
    private static IEnumerable<Gizmo> Add(IEnumerable<Gizmo> __result,WorldObject __instance)
    {
        foreach(var gizmo in __result)yield return gizmo;
        if(__instance is Settlement s)
            yield return new Command_Action { defaultLabel="GWP route check",defaultDesc="Inspect distance eligibility for an attack on this settlement.",action=()=>RouteDiagnosticWindow.Open(s) };
    }
}
