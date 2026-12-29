using System;
using TLPerf;
internal static class Extra {
    internal static void Run(Action<bool> check){
        // All nonempty occupancy masks from B3 through 3F above ground.
        int queries=0,original=0,down=0;
        var floors=new object[7];
        for(int mask=1;mask<128;mask++){
            for(int i=0;i<7;i++) floors[i]=((mask>>i)&1)!=0?new object():null;
            for(int i=0;i<7;i++){
                if(floors[i]==null)continue;
                int low=i,high=i;
                while(low>0 && floors[low-1]!=null)low--;
                while(high<6 && floors[high+1]!=null)high++;
                original+=high-low+2;
                var found=Rules.Bottom(floors[i],i-3,(start,z)=>{
                    down++;
                    return z>=-3 && z<=3? floors[z+3]:null;
                });
                check(found==floors[low]);
                check((i==low)==(i==0||floors[i-1]==null));
                queries++;
            }
        }
        Console.WriteLine($"lift queries={queries} original probes={original} down-only probes={down}");
        var rng=new Random(5028);
        int evaluated=0,baseline=0;
        for(int n=0;n<5000;n++){
            float a=n%2==0?float.MaxValue:rng.Next(400),b=a;
            for(int j=0;j<32;j++){
                float end=j%9==0?float.MaxValue:rng.Next(10000);
                float walk=(float)rng.NextDouble()*5000;
                if(end<float.MaxValue){a=Math.Min(a,walk+end);baseline++;}
                if(end<Rules.Limit(true,b)){b=Math.Min(b,walk+end);evaluated++;}
            }
            check(a==b && Rules.Limit(false,b)==float.MaxValue);
        }
        Console.WriteLine($"synthetic endpoint distances original={baseline} pruned={evaluated}");
        check(Rules.Limit(true,0)==0 && Rules.Limit(true,float.NaN)==float.MaxValue);
        foreach(bool log in new[]{false,true})foreach(bool stats in new[]{false,true}){
            check(!Rules.Due(log,stats,59,60));
            check(Rules.Due(log,stats,60,60)==(log&&stats));
            check(Rules.Due(log,stats,99,60)==(log&&stats));
        }
    }
}
