using System;
using System.Collections.Generic;
namespace TLME;
class Tests{
 static void Main(){
  int n=0;
  void Check(bool b){if(!b)throw new Exception("Failed "+(n+1));n++;}
  List<int> q=new();
  Check(Drive.Permit(q,0,false,false,x=>false));
  q.Add(2);
  Check(Drive.Permit(q,0,false,false,x=>x==2)&&q.Count==1);
  Check(Drive.Permit(q,0,true,false,x=>x==2));
  Check(!Drive.Permit(q,1,true,false,x=>false)&&q.Count==1);
  Check(Drive.Permit(q,1,true,true,x=>false)&&q[0]==2);
  q.Add(-1);
  Check(Drive.Permit(q,1,true,false,x=>x==-1)&&q[0]==-1);
  Check(Drive.Permit(q,1,false,false,x=>false)&&q.Count==0);
  q.Add(0);
  Check(Drive.Permit(q,0,false,false,x=>false)&&q[0]==0);
  q.Add(3);
  Check(Drive.Permit(q,0,false,true,x=>x==3)&&q[0]==0);
  Console.WriteLine("Drive checks passed: "+n);
 }
}
