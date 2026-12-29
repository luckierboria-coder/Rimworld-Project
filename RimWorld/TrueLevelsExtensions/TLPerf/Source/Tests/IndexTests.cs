using System;
using System.Linq;
using System.Collections.Generic;
using TLPerf;
internal static class IndexTests {
 sealed class Node {internal int pos;internal bool valid=true;}
 internal static void Run(Action<bool> check){
  var rng=new Random(5028);
  var data=new Ordered<Node>();
  var map=new Dictionary<int,Node>();
  List<Node> Scan()=>map.Values.OrderBy(n=>n.pos).ToList();
  int First(Node n)=>n.pos;
  for(int i=0;i<600;i++)map[i*2]=new Node{pos=i*2};
  check(data.Seed(Scan(),First));
  for(int n=0;n<2000;n++){
   for(int i=0;i<8;i++){
    int k=rng.Next(1400);
    if(map.Remove(k,out var old))old.valid=false;
    if(rng.Next(3)!=0){
     Node a=map[k]=new Node{pos=k};
     data.Add(a);data.Add(a);
    }
   }
   var result=data.Update(x=>x.valid,First);
   check(result.SequenceEqual(Scan()));
   check(data.Same(Scan()));
  }
  var original=Scan();
  original.Reverse();check(!data.Same(original));
  data.Add(new Node{pos=map.First().Key});
  check(data.Update(x=>x.valid,First)==null);
  data.Block();check(data.blocked&&!data.ready);
  var fresh=new Ordered<Node>();check(!fresh.Seed(original,First)&&fresh.blocked);
  var empty=new Ordered<Node>();check(empty.Seed(new(),First));check(empty.Update(x=>true,First).Count==0);
 }
}
