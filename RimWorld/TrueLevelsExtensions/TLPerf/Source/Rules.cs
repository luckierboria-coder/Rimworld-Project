using System;
namespace TLPerf;
internal static class Rules {
    // Walking adds a nonnegative cost. A portal already as expensive as the
    // current minimum cannot improve that minimum, even with a zero walk.
    internal static float Limit(bool active,float best) =>
        active && best>=0 && best<float.MaxValue ? best : float.MaxValue;
    internal static T Bottom<T>(T current,int level,Func<T,int,T> at) where T:class {
        T start=current; while(level>int.MinValue){
            T next=at(start,--level);
            if(next==null)break;
            current=next;
        }
        return current;
    }
    internal static bool Due(bool log,bool stats,long now,long next)=>log && stats && now>=next;
}

