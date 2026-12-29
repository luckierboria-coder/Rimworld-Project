using System;
using System.Collections.Generic;
namespace TLPerf;
internal sealed class Runs {
    internal readonly List<(int start,int end)> ranges=new();
    internal int count;
    internal long hash;
    internal void Reset(){ranges.Clear();count=0;hash=0;}
    internal void Add(int first,int end){
        int length=end-first;
        count+=length;
        hash=unchecked(hash+((long)first+end-1)*length/2*31+7L*length);
        ranges.Add((first,end));
    }
    internal long Fingerprint=>unchecked(hash*1000003+count);
    // Terrain identity is only used inside one scan, never across ticks.
    internal bool Scan<T>(T[] cells,Func<T,bool> valid,Func<int,bool> gas) where T:class {
        Reset();
        for(int i=0;i<cells.Length;){
            int begin=i;
            T t=cells[i++];
            while(i<cells.Length && ReferenceEquals(t,cells[i])) i++;
            if(valid(t))Add(begin,i);
            else for(int j=begin;j<i;j++)if(gas(j))return false;
        }
        return true;
    }
}
internal static class Distances {
    // Integer displacements between tile centres. No map or pawn state.
    static class Table {
        internal static readonly float[] data=Build();
        static float[] Build(){
            var a=new float[512*512];
            for(int y=0;y<512;y++)for(int x=0;x<512;x++)a[(y<<9)+x]=Cost(x,y);
            return a;
        }
    }
    static float Cost(float x,float y)=>(x+y-0.5858f*Math.Min(x,y))*13f;
    internal static float Get(float x,float y){
        x=Math.Abs(x);y=Math.Abs(y);
        if(x<512 && y<512 && (int)x==x && (int)y==y)return Table.data[((int)y<<9)+(int)x];
        return Cost(x,y);
    }
}
