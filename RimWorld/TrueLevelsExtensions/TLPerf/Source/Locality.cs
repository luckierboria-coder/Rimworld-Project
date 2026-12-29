namespace TLPerf;
internal struct Band {
    int lo,hi,offset;
    bool valid;
    internal void Save(int start,int end,int shift){
        lo=start;hi=end;offset=shift;valid=true;
    }
    internal bool Try(int z,out int result){
        result=z+offset;
        return valid && z>=lo && z<=hi;
    }
}
internal sealed class IdleStamp {
    int car,at;
    long revision;
    bool valid;
    internal bool Hit(int floor,long version,int tick) =>
        valid && car==floor && revision==version && unchecked((uint)(tick-at))<60;
    internal void Save(int floor,long version,int tick,bool ok){
        car=floor;revision=version;at=tick;valid=ok;
    }
}
