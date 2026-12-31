using System;
namespace Allen.AASBHeat;
public static class Exchange {
 public static void Opening(ref float low,ref float high,int n,int m,bool outsideLow,bool outsideHigh,float share){
  if(outsideLow&&outsideHigh)return;
  if(high>low)share*=0.2f;
  if(outsideLow){high+=(low-high)*share;return;}
  if(outsideHigh){low+=(high-low)*share;return;}
  n=Math.Max(1,n);m=Math.Max(1,m);
  float center=(low*n+high*m)/(n+m);
  low+=(center-low)*share;
  high+=(center-high)*share;
 }
 public static void Apply(ref float low,ref float high,int n,int m,bool outsideLow,bool outsideHigh,int floors,int holes,bool stairs){
  if(stairs){Opening(ref low,ref high,n,m,outsideLow,outsideHigh,0.15f);return;}
  if(floors>0&&!outsideLow&&!outsideHigh){
   float gap=high-low, area=floors*120f*0.00002f;
   low+=gap*Math.Min(.5f,area/Math.Max(1,n));
   high-=gap*Math.Min(.5f,area/Math.Max(1,m));
  }
  if(holes>0)Opening(ref low,ref high,n,m,outsideLow,outsideHigh,Math.Min(.15f,.03f*holes));
 }
}
