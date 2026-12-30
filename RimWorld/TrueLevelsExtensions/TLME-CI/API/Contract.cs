// Compile-time declarations only. Never ship this project with the mod.
using Verse;
using System.Collections.Generic;
namespace TrueLevels;
public class Building_Elevator:Building {
 public int Level=>default;
 public int CarLevel=>default;
 public bool Moving=>default;
 public CellRect Footprint=>default;
 public CellRect Interior=>default;
 public IEnumerable<IntVec3> FrontCells=>default;
 public Building_Elevator Base=>default;
 public IEnumerable<int> Floors=>default;
 public List<Building_Elevator> Stack()=>default;
 public Building_Elevator SegmentOn(int level)=>default;
 public static Building_Elevator InFrontOf(Map map,IntVec3 cell)=>default;
 public void Call(int level){}
 protected override void Tick(){}
 public override IEnumerable<Gizmo> GetGizmos()=>default;
 public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)=>default;
 public override string GetInspectString()=>default;
}
public class Portal { public IntVec3 a,b; public bool elevator; }
public class LevelPortals {
 public static LevelPortals For(Map map)=>default;
 public IReadOnlyList<Portal> All=>default;
 public void Remove(Portal p){}
}
public static class LevelCells {
 public static bool TryShift(this IntVec3 cell,Map map,int delta,out IntVec3 result){result=default;return false;}
}
public class PlaceWorker_ElevatorShaft:PlaceWorker {
 public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef,IntVec3 loc,Rot4 rot,Map map,Thing thingToIgnore=null,Thing thing=null)=>default;
}
