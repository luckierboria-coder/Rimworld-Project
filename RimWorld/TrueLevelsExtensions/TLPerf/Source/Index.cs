using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;
namespace TLPerf;
internal static class Index {
    static ConditionalWeakTable<RegionGrid,Ordered<Region>> tables=new();
    internal static string status;
    internal static bool hooked;
    internal static long hits,checks,errors;
    internal static void Drop(){tables=new();hits=checks=errors=0;}
    internal static bool Active=>hooked && Extension.cfg.enabled && Extension.cfg.incremental;
    internal static void Install(){
        status=Extension.Install("index",h=>{
            var method=AccessTools.DeclaredMethod(typeof(RegionMaker),"TryGenerateRegionFrom");
            if(method==null || method.ReturnType!=typeof(Region))throw new InvalidOperationException("RegionMaker signature");
            h.Patch(method,postfix:new HarmonyMethod(typeof(Index),nameof(Generated)){priority=Priority.Last});
            hooked=true;
        });
    }
    public static void Generated(Map ___map,Region __result){
        if(__result!=null && Active && ___map?.regionGrid!=null && tables.TryGetValue(___map.regionGrid,out var data))data.Add(__result);
    }
    static void Disable(Ordered<Region> data,string why){
        data.Block();errors++;
        if(Extension.cfg.logs)Log.Warning("[TLPerf] Region index disabled for this map: "+why);
    }
    internal static IEnumerable<Region> Read(Map map,RegionGrid grid){
        if(!Active || map==null || map.regionGrid!=grid || !map.regionAndRoomUpdater.Enabled)return grid.AllRegions;
        var data=tables.GetValue(grid,static _=>new Ordered<Region>());
        if(data.blocked)return grid.AllRegions;
        if(map.regionAndRoomUpdater.AnythingToRebuild){tables.Remove(grid);return grid.AllRegions;}
        int First(Region r){
            int min=int.MaxValue;
            foreach(var c in r.Cells)min=Math.Min(min,c.z*map.Size.x+c.x);
            return min==int.MaxValue?-1:min;
        }
        List<Region> full=null;
        try{
            if(!data.ready){
                full=grid.AllRegions.ToList();
                if(!data.Seed(full,First))Disable(data,"initial order");
                return full;
            }
            var result=data.Update(static r=>r.valid,First);
            if(result==null){Disable(data,"invalid key");return grid.AllRegions;}
            if(Extension.cfg.verify || data.sinceCheck>=32){
                full=grid.AllRegions.ToList();
                data.sinceCheck=0;
                if(Extension.cfg.stats)checks++;
                if(!data.Same(full))Disable(data,"reference mismatch");
                return full;
            }
            if(Extension.cfg.stats)hits++;
            return result;
        }catch(Exception e){
            Disable(data,e.GetType().Name);
            return full??grid.AllRegions;
        }
    }
}
