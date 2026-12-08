using System.Collections;
using System.Reflection;
using GeopoliticalWarfare.Native;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace GeopoliticalWarfare.Integration;

// Exact symbols from the supplied RimPacts 1.7 assembly. No fuzzy name/signature fallbacks.
// Dev-only: no Mod constructor or automatic Harmony installation.
internal sealed class RimPactsBridge
{
    internal readonly Type Component;
    internal readonly MethodInfo CanTarget, PickTarget, CanOrderPuppetAttack, TtWarTry;
    internal readonly MethodInfo ProcessOffensivePlans;
    internal readonly FieldInfo PlanAttacker, PlanTarget, PlanDefender;
    private readonly MethodInfo atWar, side, wwActive, ally, treatyIndex, puppet, occupier;
    private readonly MethodInfo leaguePair, leagueActive;
    private readonly MethodInfo ensureRegion, ownerArray, factionById, countsAsSettlement;
    private readonly FieldInfo regionDirty, treatyDef, treatyExpiry;
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private static MethodInfo M(Type type, string name, params Type[] args) =>
        type.GetMethod(name, All, null, args, null) ?? throw new MissingMethodException(type.FullName, name);
    private static FieldInfo F(Type type, string name) =>
        type.GetField(name, All) ?? throw new MissingFieldException(type.FullName, name);
    internal MethodInfo Method(string name, params Type[] args) => M(Component, name, args);
    internal FieldInfo Field(string name) => F(Component,name);
    internal RimPactsBridge(Assembly assembly)
    {
        Type T(string name) => assembly.GetType("RimPacts." + name, true)!;
        Component = T("WorldComponent_RimPacts");
        Type faction = typeof(Faction), settlement = typeof(Settlement);
        CanTarget = Method("CanTarget", settlement, faction, typeof(int).MakeByRefType());
        PickTarget = Method("PickTarget", faction, faction);
        CanOrderPuppetAttack = Method("CanOrderPuppetAttack", settlement, typeof(string).MakeByRefType(), typeof(bool));
        TtWarTry = Method("TtWarTry", faction, typeof(string));
        ProcessOffensivePlans = Method("ProcessOffensivePlans", typeof(bool));
        Type plan = T("RptOffensivePlan");
        PlanAttacker = F(plan,"attacker"); PlanTarget = F(plan,"targetHint"); PlanDefender = F(plan,"defender");
        atWar = Method("AtWarBetween", faction, faction);
        side = Method("WorldWarSideOf", faction);
        wwActive = Method("get_WorldWarActive");
        ally = Method("AllyOf", faction);
        leaguePair = Method("TradeExLeagueMemberPair", faction, faction);
        leagueActive = Method("TradeExLeagueActive", faction);
        treatyIndex = Method("get_TreatyIndex");
        puppet = Method("get_PuppetFaction");
        occupier = Method("OccupierOf", settlement);
        Type region = T("RptRegionMap");
        ensureRegion = M(region,"EnsureBuilt");
        ownerArray = M(region,"OwnerArrayOrNull");
        factionById = M(region,"FactionOfLoadId", typeof(int));
        regionDirty = F(region,"dirty");
        countsAsSettlement = M(T("RptFactionUtility"),"CountsAsWorldSettlement",settlement);
        treatyDef = F(T("ActiveTreaty"),"def");
        treatyExpiry = F(T("ActiveTreaty"),"expireTick");
    }

    internal Faction? Puppet(object component) => (Faction?)puppet.Invoke(component,null);
    internal sealed class Snapshot
    {
        private readonly RimPactsBridge b;
        private readonly object component;
        private readonly int[] owners;
        private readonly bool worldWarActive;
        private readonly Dictionary<int,Faction?> ownerLookup = new();
        private readonly Dictionary<int,Faction> settlementOwner = new();
        private readonly List<(int Tile,Faction Owner)> settlements = new();
        private readonly Dictionary<Faction,int[]> origins = new();
        private readonly Dictionary<Faction,int[]> blockers = new();
        private readonly Dictionary<Faction,bool> activeLeagueMembers = new();
        private readonly Dictionary<(Faction,Faction),bool> friendlyPairs = new();
        private readonly Dictionary<(Faction,Faction,Faction),TileContext> ownerPolitics = new();
        private readonly Dictionary<(Faction,Faction),int> pairRequests = new();
        private readonly Dictionary<Faction,int> sides = new();
        private readonly Dictionary<Faction,Faction?> allies = new();
        private readonly Dictionary<(Faction,Faction),bool> wars = new();
        private readonly Dictionary<Faction,HashSet<TreatyKind>> playerTreaties = new();
        private readonly Dictionary<(Faction,Faction),NativeSearch> searches = new();
        private readonly Dictionary<(Faction,Faction,int),AdmissionResult> results = new();
        private readonly decimal normalLimit;
        private readonly RuleOptions rules;
        internal Snapshot(RimPactsBridge bridge, object component, decimal limit,RuleOptions? rules=null)
        {
            b=bridge; this.component=component; normalLimit=limit;
            this.rules=(rules??RuleOptions.Default).Validated();
            worldWarActive=(bool)b.wwActive.Invoke(component,null)!;
            Layer=Find.WorldGrid.Surface;
            // Do not interpret a missing or dirty territory map as unowned land.
            b.ensureRegion.Invoke(null,null);
            owners=(int[]?)b.ownerArray.Invoke(null,null) ?? throw new InvalidOperationException("RimPacts territory map unavailable.");
            if ((bool)b.regionDirty.GetValue(null)! || owners.Length!=Layer.TilesCount)
                throw new InvalidOperationException("RimPacts territory snapshot not ready.");
            foreach(var s in Find.WorldObjects.Settlements)
            {
                if(s==null || s.Destroyed || s.Faction==null || !s.Tile.Valid || s.Tile.Layer!=Layer) continue;
                // CountsAsWorldSettlement excludes the player by design; include actual player settlements.
                if(!s.Faction.IsPlayer && !(bool)b.countsAsSettlement.Invoke(null,new object[]{s})!) continue;
                var holder=EffectiveOwner(s);
                if(holder==null) continue;
                if(settlementOwner.TryGetValue(s.Tile.tileId,out var previous) && previous!=holder)
                    throw new InvalidOperationException("Conflicting settlement ownership on same tile.");
                settlementOwner[s.Tile.tileId]=holder;
                settlements.Add((s.Tile.tileId,holder));
            }
            foreach (var group in settlements.GroupBy(s=>s.Owner))
                origins[group.Key]=group.Select(s=>s.Tile).Distinct().ToArray();
            // ActiveTreaty has one faction endpoint, and the original NpcTreatyBetween
            // delegates to AllyOf. NPC trade-league membership is read separately below.
            // Do not synthesize agreements from goodwill or ordinary post-war truces.
            var index=(IDictionary)b.treatyIndex.Invoke(component,null)!;
            foreach(DictionaryEntry entry in index)
            {
                if(entry.Key is not Faction f || entry.Value is not IEnumerable list) continue;
                var kinds=new HashSet<TreatyKind>();
                foreach(var item in list)
                {
                    if(item==null) continue;
                    int expiry=(int)b.treatyExpiry.GetValue(item)!;
                    if(expiry>0 && expiry<=Find.TickManager.TicksGame) continue;
                    if(b.treatyDef.GetValue(item) is Def def) kinds.Add(Treaties.Classify(def.defName));
                }
                playerTreaties[f]=kinds;
            }
        }
        internal PlanetLayer Layer {get;}
        internal Faction? EffectiveOwner(Settlement s) =>
            (worldWarActive ? (Faction?)b.occupier.Invoke(component,new object[]{s}) : null) ?? s.Faction;
        private Faction? Owner(int tile)
        {
            if(settlementOwner.TryGetValue(tile,out var actual)) return actual;
            int id=owners[tile];
            if(id<0) return null;
            if(!ownerLookup.TryGetValue(id,out var f)) {
                f=(Faction?)b.factionById.Invoke(null,new object[]{id});
                if(f==null) throw new InvalidOperationException("Unresolved territory owner ID "+id);
                ownerLookup.Add(id,f);
            }
            return f;
        }
        private int Side(Faction f)
        {
            if(!worldWarActive) return 0;
            if(!sides.TryGetValue(f,out int n)){n=(int)b.side.Invoke(component,new object[]{f})!;sides.Add(f,n);}
            return n;
        }
        private bool SameBloc(Faction a,Faction c) => Side(a)>0 && Side(a)==Side(c);
        private bool WorldWarPair(Faction a,Faction c) => Side(a)>0 && Side(c)>0 && Side(a)!=Side(c);
        private bool AtWar(Faction a,Faction c)
        {
            if(a==c) return false;
            if(!wars.TryGetValue((a,c),out bool w)){
                w=WorldWarPair(a,c)||(bool)b.atWar.Invoke(component,new object[]{a,c})!;
                wars[(a,c)]=w;wars[(c,a)]=w;
            }
            return w;
        }
        private Faction? Ally(Faction f)
        {
            if(f.IsPlayer) return null;
            if(!allies.TryGetValue(f,out var a)){a=(Faction?)b.ally.Invoke(component,new object[]{f});allies.Add(f,a);}
            return a;
        }
        private bool Has(Faction a,Faction c,TreatyKind kind)
        {
            Faction? counterparty=a.IsPlayer?c:c.IsPlayer?a:null;
            return counterparty!=null && playerTreaties.TryGetValue(counterparty,out var set) && set.Contains(kind);
        }
        private bool Allied(Faction a,Faction c) =>
            a!=c && (Ally(a)==c || Ally(c)==a || Has(a,c,TreatyKind.Alliance));
        private bool LeagueActive(Faction f)
        {
            if (!activeLeagueMembers.TryGetValue(f,out bool active))
            {
                active=(bool)b.leagueActive.Invoke(component,new object[]{f})!;
                activeLeagueMembers.Add(f,active);
            }
            return active;
        }
        private bool Friendly(Faction a,Faction c)
        {
            if(a==c) return false;
            if(!friendlyPairs.TryGetValue((a,c),out bool friendly))
            {
                friendly=Has(a,c,TreatyKind.Friendly) ||
                    (!a.IsPlayer && !c.IsPlayer && (bool)b.leaguePair.Invoke(component,new object[]{a,c})!
                        && LeagueActive(a) && LeagueActive(c));
                friendlyPairs[(a,c)]=friendly;friendlyPairs[(c,a)]=friendly;
            }
            return friendly;
        }
        private TileContext Politics(Faction a,Faction d,int tile)
        {
            var f=Owner(tile);
            if(f==null) return new(true,false,true,false,false,false,false,false,false);
            var key=(a,d,f);
            if(!ownerPolitics.TryGetValue(key,out var context))
            {
                context=new(true,false,false,f==a,AtWar(a,f),
                    f!=d&&(Allied(d,f)||SameBloc(d,f)),Allied(a,f),SameBloc(a,f),Friendly(a,f));
                ownerPolitics.Add(key,context);
            }
            return context;
        }
        internal decimal LimitFor(Faction attacker,Faction defender) => Policy.Limit(normalLimit,WorldWarPair(attacker,defender),rules);
        internal bool HasWorldWar(Faction attacker,Faction defender) => WorldWarPair(attacker,defender);
        internal int OriginCount(Faction attacker) => origins.GetValueOrDefault(attacker)?.Length??0;
        internal string SearchDiagnostics(Faction attacker,Faction defender) =>
            searches.TryGetValue((attacker,defender),out var search)?search.DiagnosticsSummary:"no-search";
        internal AdmissionResult Check(Faction attacker, Settlement target)
        {
            return Check(attacker, EffectiveOwner(target), target.Tile);
        }
        internal AdmissionResult Check(Faction attacker, Faction? defender, PlanetTile targetTile)
        {
            if(defender==null || defender==attacker || !targetTile.Valid || targetTile.Layer!=Layer)
                return new(false,AdmissionReason.NoRouteWithinLimit,null);
            var key=(attacker,defender,targetTile.tileId);
            if(results.TryGetValue(key,out var result)) return result;
            decimal limit=LimitFor(attacker,defender);
            var pair=(attacker,defender);
            if(!searches.TryGetValue(pair,out var search)) {
                if(!blockers.TryGetValue(attacker,out var enemyTiles))
                {
                    enemyTiles=settlements.Where(s=>AtWar(attacker,s.Owner)).Select(s=>s.Tile).Distinct().ToArray();
                    blockers.Add(attacker,enemyTiles);
                }
                search=new NativeSearch(Layer,limit,tile=>Politics(attacker,defender,tile),enemyTiles,rules,
                    detail=>AuditLog.TraceSearch(attacker,defender,detail));
                searches.Add(pair,search);
            }
            var starts=origins.GetValueOrDefault(attacker)??Array.Empty<int>();
            int requests=pairRequests.GetValueOrDefault(pair)+1;
            pairRequests[pair]=requests;
            // After two distinct target queries, amortize subsequent queries for this defender
            // only if there are at least four still-uncached defender targets. Map targets
            // outside that pool continue to use the original single-target search.
            if(requests>=3 && origins.TryGetValue(defender,out var candidates))
            {
                var remaining=candidates.Where(t=>!results.ContainsKey((attacker,defender,t))).ToArray();
                if(remaining.Length>=4)
                {
                    foreach(var entry in search.EvaluateTargets(starts,remaining.Append(targetTile.tileId).ToArray()))
                        results[(attacker,defender,entry.Key)]=entry.Value;
                    if(results.TryGetValue(key,out result)) return result;
                }
            }
            result=Admission.Evaluate(search,starts,targetTile.tileId,limit,rules.EnemyDepthBlock);
            results.Add(key,result);
            return result;
        }
    }
}
