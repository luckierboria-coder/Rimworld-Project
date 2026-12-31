using LudeonTK;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;
using RimWorld;
using AsAboveSoBelow;
[assembly:System.Reflection.AssemblyVersion("0.1.0.0")]
namespace Allen.AASBHeat;

[StaticConstructorOnStartup]
public static class Init {
 static Init(){
  var h=new Harmony("allen.aasbheat");
  try{
   h.Patch(AccessTools.Method(typeof(RoomTempTracker),"ThinRoofEqualizationTempChangePerInterval"),postfix:new HarmonyMethod(typeof(Init),nameof(Roof)));
   h.Patch(AccessTools.Method(typeof(GenTemperature),"TryGetDirectAirTemperatureForCell",new[]{typeof(IntVec3),typeof(Map),typeof(float).MakeByRefType()}),postfix:new HarmonyMethod(typeof(Init),nameof(Air)));
  }catch(Exception e){Log.Warning("[AASBHeat] Optional temperature hook skipped: "+e);}
 }
 static void Roof(Room ___room,ref float __result){
  if(__result==0||___room==null||___room.Dereferenced)return;
  Map map=___room.Map;
  if(map!=null&&Heat.Active.TryGetValue(map,out var h)&&h.Cover(___room,out var covered))__result*=1f-covered;
 }
 static void Air(IntVec3 __0,Map __1,ref float __2,ref bool __result){
  if(__result||__1==null||!Heat.Active.TryGetValue(__1,out var h))return;
  if(h.Below(__0,out float t)){__2=t;__result=true;}
 }
}
public sealed class Heat:MapComponent{
 internal static readonly ConditionalWeakTable<Map,Heat> Active=new();
 sealed class Contact{
  internal Room a,b;
  internal int floors,holes;
  internal void Step(bool stairs){
   if(a.Dereferenced||b.Dereferenced)return;
   bool x=a.UsesOutdoorTemperature,y=b.UsesOutdoorTemperature;
   if(x&&y)return;
   float t=a.Temperature,u=b.Temperature;
   if(t==u)return;
   Exchange.Apply(ref t,ref u,a.CellCount,b.CellCount,x,y,floors,holes,stairs);
   if(!x)a.Temperature=t;
   if(!y)b.Temperature=u;
  }
 }
 sealed class Layer{
  internal readonly List<Contact> links=new();
  internal float cover;
  internal bool dirty;
 }
 readonly Dictionary<Room,Layer> layers=new();
 readonly List<Contact> stairs=new(),activePairs=new();
 bool refreshPairs;
 void Flatten(){
  activePairs.Clear();
  foreach(var layer in layers.Values)activePairs.AddRange(layer.links);
  refreshPairs=false;
 }
 readonly Dictionary<Room,Contact> scratch=new();
 readonly Stack<Contact> pool=new();
 readonly Stack<Layer> free=new();
 readonly HashSet<Room> changed=new();
 ABBandMap bands;
 bool full=true,hooked,disabled;
 int slot,count; bool pending;
 long scans,steps,cells,partial;
 public Heat(Map map):base(map){}
 void Dirty(){full=true;}
 void BuildingChanged(Building b){if(b is Building_ABStairs2)full=true;}
 void Terrain(IntVec3 c){
  if(full||bands==null||!c.InBounds(map)||bands.InGutter(c)||c.z<slot)return;
  c.z-=slot;
  var r=At(c);
  if(r!=null&&layers.TryGetValue(r,out var layer)){layer.dirty=true;changed.Add(r);}
 }
 void Hook(){
  map.events.RegionsRoomsChanged+=Dirty;
  map.events.RoofChanged+=RoofChanged;
  map.events.TerrainChanged+=Terrain;
  map.events.BuildingSpawned+=BuildingChanged;
  map.events.BuildingDespawned+=BuildingChanged;
  hooked=true;
 }
 void RoofChanged(IntVec3 c){full=true;}
 public override void MapRemoved(){
  Active.Remove(map);
  if(hooked){
   map.events.RegionsRoomsChanged-=Dirty;map.events.RoofChanged-=RoofChanged;
   map.events.TerrainChanged-=Terrain;map.events.BuildingSpawned-=BuildingChanged;
   map.events.BuildingDespawned-=BuildingChanged;hooked=false;
  }
  base.MapRemoved();
 }
 internal bool Cover(Room r,out float value){
  value=0;
  if(full||!layers.TryGetValue(r,out var l)||l.dirty)return false;
  value=l.cover;return value>0;
 }
 Room At(IntVec3 c)=>map.regionGrid.GetValidRegionAt_NoRebuild(c)?.Room;
 internal bool Below(IntVec3 c,out float t){
  t=0;
  if(!c.InBounds(map)||bands.InGutter(c)||slot<=0||map.terrainGrid.TerrainAt(c)!=ABDefOf.AB_OpenAir)return false;
  while(c.z>=slot){
   c.z-=slot;
   if(map.terrainGrid.TerrainAt(c)==ABDefOf.AB_OpenAir)continue;
   Room r=At(c);
   if(r==null||r.Dereferenced||r.UsesOutdoorTemperature)return false;
   t=r.Temperature;return true;
  }
  return false;
 }
 Room Adjacent(IntVec3 c){
  for(int i=0;i<4;i++){
   var p=c+GenAdj.CardinalDirections[i];
   if(!p.InBounds(map)||bands.InGutter(p))continue;
   Room r=At(p);
   if(r!=null&&!r.Dereferenced&&!r.IsDoorway)return r;
  }
  return null;
 }
 Room Landing(Building_ABStairs2 b){
  foreach(var c in b.OccupiedRect()){
   var r=Adjacent(c);if(r!=null)return r;
  }
  return null;
 }
 Contact Rent(Room a,Room b){
  Contact p=pool.Count==0?new Contact():pool.Pop();
  p.a=a;p.b=b;p.floors=p.holes=0;return p;
 }
 void Release(List<Contact> list){
  for(int i=0;i<list.Count;i++){var p=list[i];p.a=p.b=null;pool.Push(p);}list.Clear();
 }
 void Scan(Room lower,Layer l){
  Release(l.links);scratch.Clear();l.dirty=false;refreshPairs=true;
  int covered=0;
  foreach(var c in lower.Cells){
   var u=c;u.z+=slot;
   if(u.z>=map.Size.z)break;
   cells++;
   var terrain=map.terrainGrid.TerrainAt(u);
   if(terrain==ABDefOf.AB_MountainTop||terrain==TerrainDefOf.Space)continue;
   Room upper=At(u);
   bool hole=terrain==ABDefOf.AB_OpenAir;
   if(upper==null||upper.IsDoorway){
    var wall=map.edificeGrid[u];
    if(wall?.def.passability==Traversability.Impassable||(map.roofGrid.Roofed(u)&&(upper==null||!upper.UsesOutdoorTemperature)))covered++;
    upper=null;
   }
   if(hole){
    if(map.edificeGrid[c] is Building_ABStairs2)continue;
    upper=Adjacent(u);
   }
   if(upper==null||upper==lower||upper.Dereferenced)continue;
   if(!hole&&upper.UsesOutdoorTemperature)continue;
   if(!scratch.TryGetValue(upper,out var link)){
    link=Rent(lower,upper);scratch.Add(upper,link);l.links.Add(link);
   }
   if(hole)link.holes++;else{link.floors++;covered++;}
  }
  l.cover=Math.Min(1f,(float)covered/Math.Max(1,lower.CellCount));
  scratch.Clear();
 }
 void Rebuild(){
  full=false;scans++;refreshPairs=true;changed.Clear();Release(stairs);
  foreach(var l in layers.Values){Release(l.links);free.Push(l);}
  layers.Clear();
  var rooms=map.regionGrid.AllRooms;
  for(int i=0;i<rooms.Count;i++){
   Room r=rooms[i];
   if(r.Dereferenced||r.IsDoorway||r.UsesOutdoorTemperature||r.CellCount==0)continue;
   var l=free.Count==0?new Layer():free.Pop();layers.Add(r,l);Scan(r,l);
  }
  var doors=map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial);
  for(int i=0;i<doors.Count;i++){
   if(doors[i] is not Building_ABStairs2 a||!a.Spawned||a.LinksAllLevels)continue;
   var peers=a.Counterparts;
   for(int j=0;j<peers.Count;j++){
    var b=peers[j];
    if(b==null||!b.Spawned||b.Map!=map||b.LinksAllLevels||bands.BandOf(b.Position)!=bands.BandOf(a.Position)+1)continue;
    Room low=Landing(a),high=Landing(b);
    if(low!=null&&high!=null&&low!=high)stairs.Add(Rent(low,high));
   }
  }
 }
 public override void MapComponentTick(){
  if(disabled||(!pending&&Find.TickManager.TicksGame%120!=0))return;
  pending=false;
  try{
   var b=ABBands.CompOf(map);
   if(b==null||!b.Banded||map.Biome.inVacuum){Active.Remove(map);bands=null;full=true;return;}
   if(!hooked)Hook();
   if(bands!=b||slot!=b.Slot||count!=b.bandCount){
    bands=b;slot=b.Slot;count=b.bandCount;full=true;
    Active.Remove(map);Active.Add(map,this);
   }
   if(slot<=0)return;
   if(map.regionAndRoomUpdater.AnythingToRebuild){
    pending=true;return; // let vanilla finish its existing rebuild; never force one
   }
   if(full)Rebuild();
   else if(changed.Count>0){
    foreach(var r in changed)if(!r.Dereferenced&&layers.TryGetValue(r,out var l)){Scan(r,l);partial++;}
    changed.Clear();
   }
   if(full)return;
   for(int i=0;i<stairs.Count;i++)stairs[i].Step(true);
   if(refreshPairs)Flatten();
   for(int i=0;i<activePairs.Count;i++)activePairs[i].Step(false);
   steps++;
  }catch(Exception ex){disabled=true;Active.Remove(map);Log.Error("[AASBHeat] Disabled on this map: "+ex);}
 }
 [DebugAction("AASBHeat","Heat cache report",allowedGameStates=AllowedGameStates.PlayingOnMap)]
 static void Report(){
  if(!Active.TryGetValue(Find.CurrentMap,out var h)){Log.Message("[AASBHeat] Not active");return;}
  Log.Message($"[AASBHeat] steps={h.steps} rebuilds={h.scans} roomUpdates={h.partial} cellsScanned={h.cells} rooms={h.layers.Count} stairs={h.stairs.Count} pairs={h.activePairs.Count} dirty={h.full}");
 }
}



