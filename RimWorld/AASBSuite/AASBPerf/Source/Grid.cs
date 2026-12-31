using System;
using System.Collections.Generic;
namespace Allen.AASBPerf;
public sealed class Grid {
 readonly Dictionary<(int,int),int> head=new();
 readonly List<(int x,int z,int next)> points=new();
 public void Clear(){head.Clear();points.Clear();}
 public void Add(int x,int z){
  var key=(x>>4,z>>4);
  int next=head.TryGetValue(key,out int n)?n:-1;
  head[key]=points.Count;points.Add((x,z,next));
 }
 public bool Near(int x,int z){
  for(int a=(x-8)>>4;a<=((x+8)>>4);a++)
   for(int b=(z-8)>>4;b<=((z+8)>>4);b++){
    if(!head.TryGetValue((a,b),out int i))continue;
    while(i>=0){
     var p=points[i];int dx=x-p.x,dz=z-p.z;
     if(dx*dx+dz*dz<=64)return true;
     i=p.next;
    }
   }
  return false;
 }
 public static bool Query(ulong[] bits,int stride,int left,int right,int top,int bottom,out bool hit){
  hit=false;
  if(bits==null||left<0||left>right||top<0||bottom<top||(left>>6)!=(right>>6)||stride<=(right>>6)||(long)bottom*stride+(right>>6)>=bits.Length)return false;
  ulong mask=(ulong.MaxValue<<left)&(ulong.MaxValue>>(63-(right&63)));
  int first=top*stride+(left>>6); if((bits[first]&mask)!=0){hit=true;return true;}
  for(int i=first+stride,end=bottom*stride+(left>>6);i<=end;i+=stride)
   if((bits[i]&mask)!=0){hit=true;break;}
  return true;
 }
}

