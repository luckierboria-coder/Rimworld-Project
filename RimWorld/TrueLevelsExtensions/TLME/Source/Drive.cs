using System;
using System.Collections.Generic;
namespace TLME;
internal static class Drive {
 // A rider can take any queued trip. For an empty car only a staffed landing can pull it.
 internal static bool Permit(List<int> q, int floor, bool moving, bool rider, Predicate<int> staffed){
  if(q.Count==0 || rider)return true;
  int i=q.FindIndex(staffed);
  if(i>0){int f=q[i];q.RemoveAt(i);q.Insert(0,f);}
  if(i>=0)return true;
  if(moving)return false;
  if(q[0]!=floor)q.Clear();
  return true; // idle and door timers must still tick
 }
}
