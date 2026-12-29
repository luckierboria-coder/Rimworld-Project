using System;
using TLPerf;
internal static class FrameTests {
 internal static void Run(Action<bool> check){
  for(int orig=1;orig<=4;orig++)for(int setting=0;setting<=16;setting++){
   check(FrameRules.Interval(orig,false,setting)==orig);
   check(FrameRules.Interval(orig,true,setting)==Math.Max(orig,Math.Clamp(setting,2,12)));
  }
  check(!FrameRules.Unused(0,0,900,0,false));
  check(!FrameRules.Unused(1,0,900,0,true));
  check(!FrameRules.Unused(2,3,900,0,false));
  check(!FrameRules.Unused(2,2,599,0,false));
  check(FrameRules.Unused(2,2,600,0,false));
  check(FrameRules.Unused(1,0,int.MinValue+500,int.MaxValue-100,false));
  check(FrameRules.Pixels(3840,2160)==33177600);
  int last=0,draws=0;
  for(int frame=0;frame<600;frame++){
   bool redraw=frame%6==0;
   if(redraw){last=frame;draws++;}
   check(!FrameRules.Unused(1,redraw?2:0,frame,last,false));
  }
  check(draws==100);
  check(FrameRules.Unused(1,0,1200,last,false));
 }
}
