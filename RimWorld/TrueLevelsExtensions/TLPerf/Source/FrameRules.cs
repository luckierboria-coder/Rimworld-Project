using System;
namespace TLPerf;
internal static class FrameRules {
    internal static int Interval(int original,bool on,int frames) =>
        on ? Math.Max(original,Math.Clamp(frames,2,12)) : original;
    internal static bool Unused(int slot,int required,int now,int last,bool active) =>
        slot>0 && slot>=required && !active && unchecked((uint)(now-last))>=600u;
    internal static long Pixels(int width,int height)=>(long)width*height*4;
}
