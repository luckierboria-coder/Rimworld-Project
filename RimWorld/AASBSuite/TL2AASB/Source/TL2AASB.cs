using System;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
class TL2AASB {
 static int w,h,stride,oldZ,newZ,surf,oldN,newN; static int[] order,rows;
 static List<string> log=new List<string>();static int grids,points,rocks;
 static Regex vec=new Regex(@"^\(\s*(-?\d+(?:\.\d+)?),\s*(-?\d+(?:\.\d+)?),\s*(-?\d+(?:\.\d+)?)\s*\)$",RegexOptions.Compiled);
 static string V(XElement e,string k){return (string)e.Element(k)??"";}
 static void Require(bool ok,string s){if(!ok)throw new Exception(s);}
 static int H(string s){int n=23;foreach(char c in s)n=unchecked(n*31+c);return unchecked((ushort)(n%65535));}
 static int Get(byte[] b,int i){return b[2*i]+256*b[2*i+1];}
 static void Put(byte[] b,int i,int x){b[2*i]=(byte)x;b[2*i+1]=(byte)(x>>8);}
 static bool Bit(byte[] b,int i){return (b[i>>3]&(1<<(i&7)))!=0;}
 static void Set(byte[] b,int i){b[i>>3]|=(byte)(1<<(i&7));}
 static byte[] Decode(XElement e){
 byte[] raw=Convert.FromBase64String(e.Value);
 if(!e.Name.LocalName.EndsWith("Deflate"))return raw;
 using(var s=new DeflateStream(new MemoryStream(raw),CompressionMode.Decompress))
 using(var o=new MemoryStream()){s.CopyTo(o);return o.ToArray();}
 }
 static void Encode(XElement e,byte[] data){
 if(e.Name.LocalName.EndsWith("Deflate"))using(var mem=new MemoryStream()){
 using(var s=new DeflateStream(mem,CompressionMode.Compress,true))s.Write(data,0,data.Length);
 data=mem.ToArray();}
 e.Value=Convert.ToBase64String(data,Base64FormattingOptions.InsertLineBreaks);
 }
 static byte[] Move(byte[] src,string key){
 bool bits=src.Length==(oldN+7)/8;
 int size=src.Length/oldN;
 Require(bits||(src.Length%oldN==0&&(size==1||size==2||size==4||size==8)),"Unsupported grid "+key+" "+src.Length);
 byte[] dst=new byte[bits?(newN+7)/8:newN*size];
 for(int z=0;z<oldZ;z++){
 int dest=rows[z];if(dest<0)continue;
 if(bits){for(int x=0;x<w;x++)if(Bit(src,z*w+x))Set(dst,dest*w+x);}
 else Buffer.BlockCopy(src,z*w*size,dst,dest*w*size,w*size);
 }
 if(key=="topGrid"||key=="fogGrid")for(int z=h;z<newZ;z+=h+2)
 for(int i=z*w;i<(z+2)*w;i++){if(key=="topGrid")Put(dst,i,H("AB_OpenAir"));else if(bits)Set(dst,i);}
 return dst;
 }
 static Dictionary<string,int> terrain=new Dictionary<string,int>{{"TL_Void",H("AB_OpenAir")},{"TL_OpenAir",H("AB_OpenAir")},{"TL_Rooftop",H("AB_RoofSurface")},{"TL_RockSurface",H("AB_MountainTop")},{"TL_LadderTop",H("AB_RoofSurface")},{"TL_SolidRock",H("Granite_Rough")}};
 static Dictionary<string,int> roof=new Dictionary<string,int>{{"TL_RoofShelter",H("RoofConstructed")},{"TL_RoofShelterRock",H("RoofRockThick")},{"TL_RoofLanding",H("RoofConstructed")}};
 static string Key(XElement e){return Regex.Replace(e.Name.LocalName,"Deflate$","");}
 static Dictionary<string,string> digests=new Dictionary<string,string>();
 static string Digest(byte[] a){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(a));}
 static Dictionary<string,int> seq=new Dictionary<string,int>();
 static string GridID(XElement e){string n=e.Name.LocalName;int k;seq.TryGetValue(n,out k);seq[n]=k+1;return n+"#"+k;}
 static bool IsGrid(XElement e){if(e.HasElements||e.Value.Length==0)return false;
 return e.Name.LocalName.EndsWith("Deflate")||(" fogGrid roofs topGrid underGrid foundationGrid tempGrid colorGrid temperatures depthGrid gasDensity arr defGrid countGrid compressedThingMap ").Contains(" "+e.Name.LocalName+" ")&&e.Value.Length>256;}
 static void Grids(XElement m){
 var items=new Dictionary<XElement,byte[]>();var core=new Dictionary<string,byte[]>();
 foreach(var e in m.Descendants().Where(IsGrid)){
 string k=Key(e);byte[] s=Decode(e);
 if(s.Length!=(oldN+7)/8&&(s.Length==0||s.Length%oldN!=0)){
 if(e.Ancestors("components").Any()||e.Ancestors("things").Any()){log.Add("Opaque payload unchanged "+k+" "+s.Length);continue;}
 throw new Exception("Unexpected size "+k+" "+s.Length);}
 var d=Move(s,k);items.Add(e,d);
 if(k=="topGrid"||k=="roofs"||k=="compressedThingMap"){Require(d.Length==newN*2,"Invalid "+k);core.Add(k,d);}
 if(k=="arr"&&V(e.Parent,"mapSizeZ")==oldZ.ToString()){e.Parent.SetElementValue("mapSizeZ",newZ);int count=0;for(int i=0;i<newN;i++)if(Bit(d,i))count++;e.Parent.SetElementValue("trueCount",count);}
 }
 Require(core.Count==3,"Missing terrain, roof or compressed thing grid");
 var thing=core["compressedThingMap"];var roofs=core["roofs"];
 foreach(var kv in items){
 string k=Key(kv.Key);if(!(" topGrid underGrid foundationGrid tempGrid roofs ").Contains(" "+k+" "))continue;
 var table=(k=="roofs"?roof:terrain).ToDictionary(t=>H(t.Key),t=>t.Value);
 var d=kv.Value;int solid=H("TL_SolidRock"),rock=H("Granite"),thick=H("RoofRockThick");
 for(int i=0;i<newN;i++){int n=Get(d,i),v;
 if(!table.TryGetValue(n,out v))continue;
 if(k=="topGrid"&&n==solid){if(Get(thing,i)==0)Put(thing,i,rock);if(Get(roofs,i)==0)Put(roofs,i,thick);rocks++;}
 Put(d,i,v);}
 }
 foreach(int j in pads){
 var top=core["topGrid"];if(Get(top,j)==H("AB_OpenAir")||Get(top,j)==H("AB_MountainTop"))Put(top,j,H("AB_RoofSurface"));
 Require(Get(thing,j)==0,"Occupied landing at "+Pos(j%w,j/w));}
 foreach(var e in m.Descendants().Where(IsGrid).ToList()){
 string id=GridID(e);if(!items.ContainsKey(e))continue;
 Encode(e,items[e]);digests[id]=Digest(items[e]);grids++;}
 }
 static string Pos(int x,int z){return "("+x+", 0, "+z+")";}
 static void Coordinates(XElement map){
 foreach(var e in map.Descendants().Where(v=>!v.HasElements&&v.Value.Length<96&&v.Value.StartsWith("(")).ToList()){
 string tag=e.Name.LocalName;
 if(Regex.IsMatch(tag,@"^(size|drawSize|scale|color|rotation|offset|velocity|direction|normal|localPos|drawOffset|mapSize)$",RegexOptions.IgnoreCase))continue;
 var a=vec.Match(e.Value);if(!a.Success)continue;
 double x=double.Parse(a.Groups[1].Value,CultureInfo.InvariantCulture),z=double.Parse(a.Groups[3].Value,CultureInfo.InvariantCulture);
 if(x<0||x>=w||z<0||z>=oldZ)continue;
 if(tag=="li"&&!Regex.IsMatch(e.Parent.Name.LocalName,"cell|pos|target|spot|path|point|corner|location|tile|route|node|destination",RegexOptions.IgnoreCase))continue;
 if(tag!="li"&&!Regex.IsMatch(tag,"pos|cell|target|spot|point|corner|location|destination|center|centre|origin|^root$|^start$|^end$|^focus$|^anchor$|^lookAt$|^loc$",RegexOptions.IgnoreCase))continue;
 int iz=(int)z;if(rows[iz]<0){
 Require(tag!="pos"||e.Parent.Name!="thing","Spawned object in TL gutter: "+V(e.Parent,"id"));log.Add("Review gutter "+tag+" "+e.Value);continue;}
 e.Value="("+a.Groups[1].Value+", "+a.Groups[2].Value+", "+(rows[iz]+z-iz).ToString("0.########",CultureInfo.InvariantCulture)+")";points++;
 }
 }
static bool wood; static int next;static string mapid;
 static Dictionary<string,string> refs=new Dictionary<string,string>();
 static List<XElement> added=new List<XElement>();
 static HashSet<int> pads=new HashSet<int>();
 static int Index(XElement e){var a=vec.Match(V(e,"pos"));Require(a.Success,"Missing pos "+V(e,"id"));return int.Parse(a.Groups[1].Value)+w*int.Parse(a.Groups[3].Value);}
 static XElement End(string def,int i,XElement old,bool lift){
 string id=def+(next++).ToString();var n=new XElement("thing",new XAttribute("Class","AsAboveSoBelow.Building_ABStairs2"),new XElement("def",def),new XElement("id",id),new XElement("map",mapid),new XElement("pos",Pos(i%w,i/w)),new XElement("stuff",lift&&!wood?"Steel":"WoodLog"),new XElement("faction",V(old,"faction")==""?"Faction_0":V(old,"faction")),new XElement("AB2_counterparts"));
 added.Add(n);
 for(int y=0;y<(lift?2:1);y++)for(int x=0;x<(lift?2:1);x++){
 int j=i+y*w+x;Require(j%w>=i%w&&j/w/(h+2)==i/w/(h+2)&&j/w%(h+2)<h&&j<newN&&pads.Add(j),"Overlapping or out of range lift at "+i);}
 return n;
 }
 static void Join(XElement a,XElement b){a.Element("AB2_counterparts").Add(new XElement("li","Thing_"+V(b,"id")));b.Element("AB2_counterparts").Add(new XElement("li","Thing_"+V(a,"id")));}
 static void LinkID(XElement old,XElement n){if(V(old,"id")!="")refs["Thing_"+V(old,"id")]="Thing_"+V(n,"id");}
 static void Links(XElement m){
 var things=m.Element("things");int step=w*(h+2);
 var old=things.Elements().Where(o=>Regex.IsMatch(V(o,"def"),"^(TL_|TLME_)")).ToList();
 var ladders=new Dictionary<int,XElement[]>();var lifts=new Dictionary<int,List<XElement>>();
 foreach(var o in old){
 int i=Index(o);string def=V(o,"def");log.Add("Link "+def+" "+V(o,"pos"));
 if(def=="TL_ElevatorShaftCover"){o.Remove();continue;}
 if(def=="TLME_Lift"||def=="TL_Elevator"||def=="TLME_Shaft"||def=="TL_ElevatorShaft"){
 int key=i%step;if(!lifts.ContainsKey(key))lifts[key]=new List<XElement>();
 lifts[key].Add(o);o.Remove();continue;}
 Require(Regex.IsMatch(def,"^TL_(StairFlight(Wide)?|Stairwell(Wide)?Down|Ladder(Down)?)$"),"Unknown TL building: "+def);
 bool down=def.EndsWith("Down");int low=i-(down?step:0);
 Require(low>=0&&low+step<newN,"Invalid stair target");
 if(!ladders.ContainsKey(low)){
 var a=End("AB2_LadderUp",low,o,false);var b=End("AB2_LadderDown",low+step,o,false);Join(a,b);ladders.Add(low,new[]{a,b});}
 LinkID(o,ladders[low][down?1:0]);o.Remove();
 }
 foreach(var list in lifts.Values){
 if(list.Count<2){log.Add("REBUILD manually: unpaired lift "+V(list[0],"pos"));continue;}
 var group=new List<XElement>();foreach(var o in list){
 var n=End("AB2_Elevator",Index(o)-(V(o,"rot")=="2"?w+1:0),o,true);LinkID(o,n);
 foreach(var prev in group)Join(prev,n);group.Add(n);}
 }
 foreach(var n in added)things.Add(n);
 }
 static void Meta(XElement meta){
 var ids=meta.Element("modIds");var names=meta.Element("modNames");var steams=meta.Element("modSteamIds");
 Require(ids!=null&&names!=null&&steams!=null&&ids.Elements().Count()==names.Elements().Count()&&ids.Elements().Count()==steams.Elements().Count(),"Mod metadata mismatch");
 for(int i=ids.Elements().Count()-1;i>=0;i--){
 string id=ids.Elements().ElementAt(i).Value.ToLowerInvariant();
 if(id.StartsWith("truelevels.")||id=="allen.tlme"||id=="allen.tlperf"||id=="allen.tlsu"){
 foreach(var el in new[]{ids,names,steams})el.Elements().ElementAt(i).Remove();}}
 if(!ids.Elements().Any(x=>x.Value.ToLowerInvariant()=="astryl.asabovesobelow2")){
 ids.Add(new XElement("li","astryl.asabovesobelow2"));names.Add(new XElement("li","As above, So below"));steams.Add(new XElement("li","3776015553"));}
 }
 static void ConvertFile(string file){
 Require(Environment.Is64BitProcess,"Use 64-bit Windows");
 Console.WriteLine("Reading XML ...");var doc=XDocument.Load(file);var game=doc.Root.Element("game");var maps=game.Element("maps").Elements("li").ToList();
 var targets=maps.Where(x=>x.Element("mapInfo")!=null&&x.Element("mapInfo").Element("trueLevels.bandLevels")!=null&&V(x,"generatorDef")=="Base_Player").ToList();
 Require(targets.Count==1,"Expected exactly one TL player colony");var m=targets[0];var info=m.Element("mapInfo");
 var size=vec.Match(V(info,"size"));w=int.Parse(size.Groups[1].Value);oldZ=int.Parse(size.Groups[3].Value);h=int.Parse(V(info,"trueLevels.surfaceZ"));stride=h+int.Parse(V(info,"trueLevels.gutter"));
 order=info.Element("trueLevels.bandLevels").Elements().Select(x=>int.Parse(x.Value)).ToArray();surf=-order.Min();newZ=(h+2)*order.Length;mapid=V(m,"uniqueID");
 Require(w>0&&w<=4096&&h>0&&stride>=h+2&&oldZ==(order.Length-1)*stride+h&&newZ<=4096&&order.Contains(0)&&order.OrderBy(x=>x).SequenceEqual(Enumerable.Range(-surf,order.Length)),"Invalid TL layout");
 oldN=w*oldZ;newN=w*newZ;rows=Enumerable.Repeat(-1,oldZ).ToArray();
 for(int i=0;i<order.Length;i++)for(int j=0;j<h;j++)rows[i*stride+j]=(order[i]+surf)*(h+2)+j;
 Require(rows.Where(z=>z>=0).Distinct().Count()==h*order.Length,"Overlapping bands");
 log.Add("TL "+w+"x"+oldZ+" => AASB "+w+"x"+newZ+"; levels "+string.Join(",",order)+"; surface "+surf);
 Require(!m.Descendants("thing").Any(x=>V(x,"def").StartsWith("AB2_")),"Already has AASB buildings");var manager=game.Element("uniqueIDsManager");next=int.Parse(V(manager,"nextThingID"));
 foreach(var map in maps){
 var components=map.Element("components");if(components!=null)components.Elements().Where(x=>Regex.IsMatch((string)x.Attribute("Class")??"",@"^(TrueLevels|TLME|TLPerf|TLSU)\.")).Remove();
 if(map!=m){Require(map.Element("mapInfo").Element("trueLevels.bandLevels")==null,"Additional TL map detected");log.Add("Unshifted "+V(map,"generatorDef")+" "+V(map.Element("mapInfo"),"size"));}}
 Console.WriteLine("Moving coordinates and links ...");Coordinates(m);Links(m);manager.SetElementValue("nextThingID",next);
 Console.WriteLine("Repacking grids ...");Grids(m);
 info.Elements().Where(x=>x.Name.LocalName.StartsWith("trueLevels.")).Remove();
 info.SetElementValue("size","("+w+", 1, "+newZ+")");
 var comps=m.Element("components");Require(!comps.Elements().Any(e=>(string)e.Attribute("Class")=="AsAboveSoBelow.ABBandMap"),"Already converted");
 comps.Add(new XElement("li",new XAttribute("Class","AsAboveSoBelow.ABBandMap"),new XElement("AB2_bandCount",order.Length),new XElement("AB2_bandHeight",h),new XElement("AB2_surfaceBand",surf),new XElement("AB2_openedBands",Enumerable.Range(0,order.Length).Where(k=>k!=surf).Select(k=>new XElement("li",k)))));
 Meta(doc.Root.Element("meta"));
 if(wood){var meta=doc.Root.Element("meta");if(!meta.Element("modIds").Elements().Any(x=>x.Value.ToLowerInvariant()=="allen.aasb.medievallift")){
 meta.Element("modIds").Add(new XElement("li","allen.aasb.medievallift"));meta.Element("modSteamIds").Add(new XElement("li","0"));meta.Element("modNames").Add(new XElement("li","AASB Medieval Counterweight Lift"));}}
 log.Add("Lift material: "+(wood?"WoodLog":"Steel"));
 foreach(var comp in comps.Elements())log.Add("Component to verify: "+(string)comp.Attribute("Class"));
 foreach(var e in game.Descendants().Where(e=>!e.HasElements&&e.Value.Length<150)){string val=e.Value;
 if(refs.ContainsKey(val))e.Value=refs[val];
 else if(terrain.ContainsKey(val))e.Value=val=="TL_SolidRock"?"Granite_Rough":val=="TL_Rooftop"?"AB_RoofSurface":"AB_OpenAir";
 else if(roof.ContainsKey(val))e.Value=val=="TL_RoofShelterRock"?"RoofRockThick":"RoofConstructed";
 else if(val.StartsWith("Thing_TL")||val.StartsWith("TL_")||val.StartsWith("TLME_"))log.Add("Review reference "+e.Name+"="+val);
 }
 log.Add("grids="+grids+" positions="+points+" rock cells="+rocks+" new links="+added.Count);
 string stem=Path.Combine(Path.GetDirectoryName(file),"AASB-test-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
 string tmp=stem+".partial",dst=stem+".rws";Require(!File.Exists(dst)&&!File.Exists(stem+".txt"),"Output path already exists");Console.WriteLine("Writing separate output ...");
 using(var stream=new FileStream(tmp,FileMode.CreateNew))doc.Save(stream);
 var check=XDocument.Load(tmp);var cm=check.Root.Element("game").Element("maps").Elements().Single(x=>V(x,"uniqueID")==mapid);
 Require(V(cm.Element("mapInfo"),"size")==V(info,"size"),"Size mismatch");
 seq.Clear();int tested=0;foreach(var e in cm.Descendants().Where(IsGrid)){string k=GridID(e);if(digests.ContainsKey(k)){Require(digests[k]==Digest(Decode(e)),"Grid readback "+k);tested++;}}
 Require(tested==grids,"Missing grids");
 var endpoints=cm.Element("things").Elements().Where(n=>n.Element("AB2_counterparts")!=null).ToDictionary(n=>"Thing_"+V(n,"id"));
 Require(endpoints.Count==added.Count,"Link count mismatch");
 foreach(var pair in endpoints)foreach(var dstRef in pair.Value.Element("AB2_counterparts").Elements()){
 XElement peer;Require(endpoints.TryGetValue(dstRef.Value,out peer)&&peer.Element("AB2_counterparts").Elements().Any(x=>x.Value==pair.Key)&&Index(peer)%((h+2)*w)==Index(pair.Value)%((h+2)*w),"Bad link "+pair.Key);}
 Require(check.Root.Element("game").Element("maps").Elements().Count()==maps.Count,"Map count mismatch");
 foreach(var map in maps.Where(x=>x!=m)){var saved=check.Root.Element("game").Element("maps").Elements().Single(x=>V(x,"uniqueID")==V(map,"uniqueID"));
 Require(XNode.DeepEquals(map,saved),"Secondary map changed on write");}
 log.Add("Reopened and checked "+tested+" grids. Experimental: inspect before playing. No runtime verification.");
 File.WriteAllLines(stem+".txt",log.ToArray(),Encoding.UTF8);File.Move(tmp,dst);Console.WriteLine(dst);
 }
 [STAThread]static int Main(string[] args){try{string file;
 if(args.Length==0){var picker=new OpenFileDialog{Filter="RimWorld (*.rws)|*.rws"};if(picker.ShowDialog()!=DialogResult.OK)return 1;file=picker.FileName;}else file=Path.GetFullPath(args[0]);
 wood=args.Contains("--wood")||(args.Length==0&&MessageBox.Show("Enable AASB Medieval Lift (wooden elevators)?","TL2AASB",MessageBoxButtons.YesNo)==DialogResult.Yes);
 ConvertFile(file);return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}finally{if(args.Length==0){Console.WriteLine("Press Enter");Console.ReadLine();}}}
}
