using System;
using System.Collections.Generic;
namespace TLPerf;
// Keep the same order as the first row-major occurrence of each valid region.
internal sealed class Ordered<T> where T:class {
    readonly List<T> order=new();
    readonly HashSet<T> pending=new();
    readonly Dictionary<T,int> keys=new();
    readonly List<T> additions=new();
    readonly List<T> merge=new();
    internal bool ready,blocked;
    internal int sinceCheck;
    internal void Add(T t){if(ready && !blocked && t!=null)pending.Add(t);}
    internal void Block(){blocked=true;ready=false;Clear();}
    void Clear(){order.Clear();keys.Clear();pending.Clear();additions.Clear();merge.Clear();}
    internal bool Seed(List<T> rows,Func<T,int> first){
        Clear();sinceCheck=0;
        int last=-1;
        foreach(var r in rows){
            int key=first(r);
            if(key<=last || !keys.TryAdd(r,key)){Block();return false;}
            order.Add(r);last=key;
        }
        return ready=true;
    }
    internal bool Same(List<T> rows){
        if(order.Count!=rows.Count)return false;
        for(int i=0;i<rows.Count;i++)if(!ReferenceEquals(rows[i],order[i]))return false;
        return true;
    }
    internal List<T> Update(Func<T,bool> valid,Func<T,int> first){
        int write=0;
        for(int i=0;i<order.Count;i++){
            T item=order[i];
            if(!valid(item)||pending.Contains(item))keys.Remove(item);
            else order[write++]=item;
        }
        order.RemoveRange(write,order.Count-write);
        if(pending.Count!=0){
            foreach(T item in pending){
                if(!valid(item))continue;
                int key=first(item);
                if(key<0)return null;
                keys[item]=key;additions.Add(item);
            }
            additions.Sort((a,b)=>keys[a].CompareTo(keys[b]));
            int i=0,j=0,last=-1;
            while(i<order.Count||j<additions.Count){
                var item=j==additions.Count || (i<order.Count && keys[order[i]]<keys[additions[j]]) ? order[i++] : additions[j++];
                if(keys[item]<=last)return null;
                last=keys[item];merge.Add(item);
            }
            order.Clear();order.AddRange(merge);merge.Clear();pending.Clear();additions.Clear();
        }
        sinceCheck++;
        return order;
    }
}
