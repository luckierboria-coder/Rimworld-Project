using System;
using System.Linq;
using TLPerf;
internal static class FastTests {
 internal static void Run(Action<bool> check){
    var runs=new Runs();
    var t=new object[]{null,new object(),new object(),new object()};
    var random=new Random(17);
    foreach(var n in new[]{0,1,64,90000,207300,441900,793800,1343200}){
        var a=new object[n];
        for(int mode=0;mode<4;mode++){
            for(int i=0;i<n;i++)a[i]=t[mode==0?1:mode==1?2:mode==2?(i/500)%4:random.Next(4)];
            bool Valid(object x)=>x!=t[2];
            var expected=Enumerable.Range(0,n).Where(i=>Valid(a[i])).ToArray();
            long h=0;
            foreach(int j in expected)h+=31L*j+7;
            int checks=0;
            check(runs.Scan(a,x=>{checks++;return Valid(x);},i=>false));
            check(runs.count==expected.Length && runs.Fingerprint==unchecked(h*1000003L+expected.Length));
            check(expected.SequenceEqual(runs.ranges.SelectMany(r=>Enumerable.Range(r.start,r.end-r.start))));
            if(mode==2 && n==793800)Console.WriteLine($"Synthetic blocks: {n} cells, {checks} terrain classifications");
            int gas=Array.IndexOf(a,t[2]);
            check(runs.Scan(a,Valid,i=>i==gas)==(gas<0));
        }
    }
    for(int i=0;i<10000;i++){
        float x=random.Next(-600,601)+(i%10==0?0.5f:0),y=random.Next(-600,601);
        float dx=Math.Abs(x),dy=Math.Abs(y);
        check(Distances.Get(x,y)==(dx+dy-0.5858f*Math.Min(dx,dy))*13f);
    }
 }
}
