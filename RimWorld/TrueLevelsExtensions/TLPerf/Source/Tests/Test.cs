using System;
using System.Linq;
using System.Collections.Generic;
using TLPerf;
class Test {
 static int checks;
 static void Check(bool ok){if(!ok)throw new Exception($"check {checks+1} failed");checks++;}
 static void Main(){
  var p=new Pass<int>();object a=new(),b=new();
  int reads=0;int[] src={3,5,2};
  IEnumerable<int> Get(){reads++;return src;}
  Check(p.Read(a,Get).SequenceEqual(src));
  p.Begin(true);Check(p.Read(a,Get).SequenceEqual(src));Check(p.Read(a,Get).SequenceEqual(src)&&p.Used&&reads==2);
  Check(p.Read(a,Get).Count()==3&&reads==3);p.End();
  p.Begin(true);p.Read(a,Get);src=new[]{9};Check(p.Read(b,Get).Single()==9&&!p.Used);p.End();
  p.Begin(true);p.Read(a,Get);p.Begin(true);src=new[]{7};Check(p.Read(a,Get).Single()==7);p.End();
  Check(p.Read(a,Get).Single()==9);p.End();
  p.Begin(false);p.Read(a,Get);src=Array.Empty<int>();Check(!p.Read(a,Get).Any()&&!p.Used);p.End();
  p.Begin(true);p.Read(a,Get);Check(!p.Read(a,Get).Any()&&p.Used);p.End();
  IEnumerable<int> Fail(){yield return 8;throw new InvalidOperationException();}
  p.Begin(true);try{p.Read(a,Fail);}catch(InvalidOperationException){}finally{p.End();}
  src=new[]{6};p.Begin(true);Check(p.Read(a,Get).Single()==6);p.End();
  foreach(int length in new[]{90000,207300,441900,793800}){
   var cells=Enumerable.Range(0,length).Select(i=>i%4==0?-1:i/97).ToArray();
   long count=0;
   IEnumerable<int> Scan(){var seen=new HashSet<int>();foreach(int id in cells){count++;if(id!=-1&&seen.Add(id))yield return id;}}
   var expected=Scan().ToArray();
   foreach(bool on in new[]{false,true}){
    count=0;p.Begin(on);
    Check(p.Read(a,Scan).SequenceEqual(expected));
    Check(p.Read(a,Scan).SequenceEqual(expected));p.End();
    Check(count==(on?1:2)*length);
    Console.WriteLine($"grid={length} enabled={on} visited={count} regions={expected.Length}");
   }
  }
  Extra.Run(Check);FastTests.Run(Check);IndexTests.Run(Check);LocalTests.Run(Check);BatchTests.Run(Check);FrameTests.Run(Check);Console.WriteLine($"PASS {checks}");
 }
}






