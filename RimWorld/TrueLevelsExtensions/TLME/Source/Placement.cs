using System.Linq;
using TrueLevels;
using Verse;
namespace TLME;
public sealed class ShaftPlacement:PlaceWorker_ElevatorShaft {
 public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore=null, Thing thing=null){
  var check=base.AllowsPlacing(checkingDef,loc,rot,map,thingToIgnore,thing);
  if(!check.Accepted)return check;
  if(loc.TryShift(map,-1,out var below) && below.GetThingList(map).OfType<HandLift>().Any(x=>x.Position==below && x.Rotation==rot && x.Complete))return true;
  return "下方必须是同向的人力木制升降梯或木制升降井。";
 }
}
