using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TrueLevels;
using Verse;
namespace TLME;

[HarmonyPatch(typeof(Building_Elevator),"get_FrontCells")]
internal static class Entrance {
 internal static IEnumerable<IntVec3> Edge(Building_Elevator lift, bool opposite) {
  CellRect area=lift.Footprint;
  IntVec3 step=lift.Rotation.FacingCell;
  return from c in area.Cells
         let next=opposite ? c-step : c+step
         where !area.Contains(next)
         orderby next.x,next.z
         select next;
 }
 static bool Prefix(Building_Elevator __instance,ref IEnumerable<IntVec3> __result) {
  if(__instance is not HandLift)return true;
  __result=Edge(__instance,true);
  return false;
 }

 // Run before the base class's first SyncRides. Never remove a portal
 // claimed by another live lift. Saved endpoints alone have no owner ID.
 internal static void CleanOldLinks(HandLift lift) {
  var network=LevelPortals.For(lift.Map);
  if(network==null)return;
  var old=new HashSet<IntVec3>(lift.Stack().SelectMany(e=>Edge(e,false)));
  foreach(var link in network.All.Where(p=>p.elevator && old.Contains(p.a) && old.Contains(p.b)).ToList()){
   if(Building_Elevator.InFrontOf(lift.Map,link.a)==null &&
      Building_Elevator.InFrontOf(lift.Map,link.b)==null)
    network.Remove(link);
  }
 }
}
