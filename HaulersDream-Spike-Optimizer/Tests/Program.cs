using System;
using System.Linq;
using System.Collections.Generic;
using Allen.HDSO;
using HaulersDream.Core;

static class Program
{
    static void Require(bool ok,string reason) { if(!ok) throw new Exception(reason); }
    static void Main()
    {
        var random=new Random(5028); int checks=0;
        for(int k=2;k<=14;k++)
        {
            int repeats=k<10?60:k<13?10:3;
            for(int trial=0;trial<repeats;trial++)
            foreach(bool fixedEnd in new[]{false,true})
            {
                int n=k+1+(fixedEnd?1:0), end=fixedEnd?n-1:-1;
                var d=new float[n,n];
                for(int i=0;i<n;i++) for(int j=0;j<n;j++)
                    d[i,j]=i==j?0:trial%4==0?1:trial%4==1?random.Next(0,5):random.Next(0,5000)/13f;
                var stops=Enumerable.Range(1,k).ToList();
                var expected=RouteOrderPolicy.Order(d,0,end,k);
                Require(ExactRoute.TryOrder(d,0,end,stops,out var actual),"unexpected fallback");
                Require(expected.SequenceEqual(actual),"route ordering differs: "+k+" "+trial);
                checks++;
            }
        }
        var invalid=new float[3,3]; invalid[0,1]=float.NaN;
        Require(!ExactRoute.TryOrder(invalid,0,-1,new List<int>{1,2},out _),"nonfinite fallback");
        var one=BudgetVectors.Atomic(); var two=BudgetVectors.Scale(one,2); var six=BudgetVectors.Scale(one,6);
        var expectedOne=new long[]{4096,32768,8192,100000,262144,262144,262144,200,262144};
        Require(one.SequenceEqual(expectedOne),"template mismatch");
        Require(two.SequenceEqual(expectedOne.Select(x=>x*2)),"double mismatch");
        Require(six.SequenceEqual(expectedOne.Select(x=>x*6)),"six mismatch");
        var a=new StorageWorkAccount(six,six);
        for(int tick=0;tick<1000;tick++)
        {
            a.BeginTick(tick);
            using(var token=a.TryReserve(StorageWorkLane.Optional,two,one))
            {
                Require(token!=null,"reservation unavailable");
                Require(token.TryCharge(StorageWorkKind.Grid,123),"charge denied");
                token.BeginFinal();
                Require(token.TryCharge(StorageWorkKind.Grid,7),"final charge denied");
                Require(token.Spent(StorageWorkKind.Grid)==130,"incorrect spent");
            }
            Require(one.SequenceEqual(expectedOne),"one mutated");
            Require(two.SequenceEqual(expectedOne.Select(x=>x*2)),"two mutated");
            Require(six.SequenceEqual(expectedOne.Select(x=>x*6)),"six mutated");
        }
        Console.WriteLine("PASS: "+checks+" exact ordering cases, 1000 reservation cycles, fallback.");
        var sample=new float[13,13];
        for(int i=0;i<13;i++) for(int j=0;j<13;j++) sample[i,j]=i==j?0:random.Next(1,500);
        var sampleStops=Enumerable.Range(1,12).ToList();
        Action original=()=>{ RouteOrderPolicy.Order(sample,0,-1,12); };
        Action optimized=()=>{ ExactRoute.TryOrder(sample,0,-1,sampleStops,out _); };
        original(); optimized();
        foreach(var entry in new[]{("original",original),("optimized",optimized)})
        {
            const int repetitions=30;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<repetitions;i++) entry.Item2();
            long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            timer.Stop();
            Console.WriteLine(entry.Item1+": "+timer.Elapsed.TotalMilliseconds/repetitions+" ms/call; "+allocated/repetitions+" allocated bytes/call (synthetic route only)");
        }
    }
}