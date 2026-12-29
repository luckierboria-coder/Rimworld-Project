using System;
using TLPerf;
internal static class LocalTests {
 internal static void Run(Action<bool> check){
  var band=new Band();
  check(!band.Try(0,out _));
  foreach(var order in new[]{new[]{0,1,2,-1,-2},new[]{0,-1,1,-2,2},new[]{0,1,-1,2,-2}}){
   for(int i=0;i<order.Length;i++){
    int upper=Array.IndexOf(order,order[i]+1);
    if(upper<0)continue;
    int start=391*i;
    band.Save(start,start+299,391*(upper-i));
    check(!band.Try(start-1,out _) && !band.Try(start+300,out _));
    for(int z=0;z<300;z++)check(band.Try(start+z,out int dest)&&dest==391*upper+z);
   }
  }
  var s=new IdleStamp();
  check(!s.Hit(0,0,0));
  for(int floor=-3;floor<=3;floor++){
   s.Save(floor,8,100,true);
   for(int t=100;t<160;t++)check(s.Hit(floor,8,t));
   check(!s.Hit(floor,8,160));
   check(!s.Hit(floor+1,8,101));
   check(!s.Hit(floor,9,101));
   check(!s.Hit(floor,8,99));
   s.Save(floor,9,200,false);
   check(!s.Hit(floor,9,201));
  }
 }
}
