using GeopoliticalWarfare;
int count = 0;
void Eq<T>(T actual, T expected, string name) {
 if (!EqualityComparer<T>.Default.Equals(actual,expected)) throw new Exception($"{name}: expected {expected}, got {actual}");
 Console.WriteLine($"PASS {name}"); count++;
}
var plain = new TileContext(true,false,false,false,false,false,false,false,false);
Eq(Policy.Limit(60,false),60m,"normal limit");
Eq(Policy.Limit(60,true),120m,"world war limit");
Eq(Policy.Limit(90,true),180m,"config scaling");
Eq(Policy.EdgeCost(2,plain with { Own=true },60),2m,"own");
Eq(Policy.EdgeCost(.5m,plain with { Unowned=true },60),.5m,"native fractional");
Eq(Policy.EdgeCost(2,plain with { AtWar=true,AllyOfTarget=true },60),2m,"declared war overrides target-ally block");
Eq(Policy.EdgeCost(2,plain with { AllyOfAttacker=true,FriendlyTreaty=true },60),2m,"alliance uses normal cost");
Eq(Policy.EdgeCost(2,plain with { AllyOfTarget=true,FriendlyTreaty=true },60),null,"target ally blocks despite friendly treaty");
Eq(Policy.EdgeCost(2,plain with { AllyOfTarget=true,AllyOfAttacker=true },60),null,"protect target ally");
Eq(Policy.EdgeCost(2,plain with { SameWorldWarBloc=true },120),2m,"same bloc");
Eq(Policy.EdgeCost(2,plain with { FriendlyTreaty=true },60),3m,"friendly");
Eq(Policy.EdgeCost(2,plain with { FriendlyTreaty=true,Ocean=true },60),4.5m,"sea stacking");
Eq(Policy.EdgeCost(2,plain with { Ocean=true },120),120m,"fixed override");
Eq(Policy.EdgeCost(2,plain with { NativePassable=false,Own=true },60),null,"impassable land");
Eq(Policy.EdgeCost(2,plain with { NativePassable=false,Ocean=true,Own=true },60),null,"native impassable ocean");
Eq(Policy.EdgeCost(2,plain,60),60m,"third party normal");
Eq(Policy.EdgeCost(2,plain,120),120m,"third party world war");
Eq(Treaties.Classify("Rpt_Treaty_Tribute"),TreatyKind.Coercive,"tribute");
Eq(Treaties.Classify("Rpt_Treaty_Passage"),TreatyKind.Friendly,"passage");
Eq(Treaties.Classify("Rpt_Treaty_NonAggression"),TreatyKind.Friendly,"non-aggression");
Eq(Treaties.Classify("Rpt_Treaty_VvReparation"),TreatyKind.Friendly,"Vivi reparation truce");
Eq(Treaties.Classify("Rpt_Treaty_TributePay"),TreatyKind.Coercive,"tribute payment");
Eq(Treaties.Classify("Rpt_Treaty_Alliance"),TreatyKind.Alliance,"alliance");
Eq(Treaties.Classify("Rpt_WW_Treaty_Bloc"),TreatyKind.WorldWarBloc,"world war bloc");
int[] sources = {1,2};
AdmissionResult Check(decimal? a, decimal? b, decimal l=60) => Admission.Evaluate(new Fake(a,b),sources,3,l);
Eq(Check(59,59).Allowed,true,"59 allowed");
Eq(Check(60,60).Allowed,true,"60 inclusive");
Eq(Check(60.1m,null).Allowed,false,"60.1 blocked");
Eq(Check(120,120,120).Allowed,true,"WW 120");
Eq(Check(null,null).Reason,AdmissionReason.NoRouteWithinLimit,"no route");
Eq(Check(20,20).Allowed,true,"equal unblocked path");
Eq(Check(20,25).Reason,AdmissionReason.EnemyDepthBlocked,"longer detour blocked");
Eq(Check(20,null).Reason,AdmissionReason.EnemyDepthBlocked,"all optimal paths blocked");
Eq(Check(20,20).Allowed,true,"equal-cost alternate route allowed");
bool inconsistent=false;
try { _=Check(20,19); } catch(InvalidOperationException) { inconsistent=true; }
Eq(inconsistent,true,"inconsistent second search rejected");
Eq(Admission.Evaluate(new Fake(null,null),Array.Empty<int>(),3,60).Reason,AdmissionReason.NoSource,"no sources");
Eq(Admission.FromCosts(20,20,60).Allowed,true,"batch equal terminal distance");
Eq(Admission.FromCosts(20,25,60).Reason,AdmissionReason.EnemyDepthBlocked,"batch longer clean detour");
Eq(Admission.FromCosts(20,null,60).Reason,AdmissionReason.EnemyDepthBlocked,"batch no clean terminal distance");
Eq(Admission.FromCosts(null,null,60).Reason,AdmissionReason.NoRouteWithinLimit,"batch no ordinary route");
Eq(Admission.FromCosts(60,60,60).Allowed,true,"batch inclusive cap");
Eq(Admission.FromCosts(120,120,120).Allowed,true,"batch world war cap");
Eq(Admission.FromCosts(61,61,60).Allowed,false,"batch above cap");
bool invalidBatch=false;
try { _=Admission.FromCosts(20,19,60); } catch(InvalidOperationException) { invalidBatch=true; }
Eq(invalidBatch,true,"batch inconsistent search rejected");
Console.WriteLine($"{count} assertions passed");
sealed class Fake(decimal? best,decimal? clean) : IScopedNativeSearch {
 public decimal? MinimumCost(IReadOnlyCollection<int> sources,int target,decimal ceiling,bool excludeEnemySettlementIntermediates) => excludeEnemySettlementIntermediates ? clean : best;
}
