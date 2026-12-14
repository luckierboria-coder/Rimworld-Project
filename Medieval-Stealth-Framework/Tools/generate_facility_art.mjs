// Original MFSF procedural vector artwork; no external assets. Run: node Tools/generate_facility_art.mjs
function render(kind) {
  const N=256,S=2,W=N*S;
  const pix=new Uint8Array(W*W*4);
  const C={ink:"#302822",dark:"#584333",shade:"#72533b",edge:"#8a6748",wood:"#ad865d",light:"#c7a174",high:"#dfbc89",deep:"#43362b",roof:"#79624a",roofLight:"#a48761",black:"#292a29"};
  function rgb(hex){return [parseInt(hex.slice(1,3),16),parseInt(hex.slice(3,5),16),parseInt(hex.slice(5,7),16),255]}
  function point(p){return [p[0]*W/128,p[1]*W/128]}
  function poly(pts,color){pts=pts.map(point);const col=rgb(color);let minY=Math.max(0,Math.floor(Math.min(...pts.map(p=>p[1])))),maxY=Math.min(W-1,Math.ceil(Math.max(...pts.map(p=>p[1]))));for(let y=minY;y<=maxY;y++){const xx=[];const py=y+.5;for(let i=0,j=pts.length-1;i<pts.length;j=i++){const a=pts[j],b=pts[i];if((a[1]>py)!=(b[1]>py))xx.push(a[0]+(py-a[1])*(b[0]-a[0])/(b[1]-a[1]));}xx.sort((a,b)=>a-b);for(let j=0;j+1<xx.length;j+=2){for(let x=Math.max(0,Math.ceil(xx[j]-.5));x<=Math.min(W-1,Math.floor(xx[j+1]-.5));x++){pix.set(col,(y*W+x)*4)}}}}
  function ellipse(x,y,rx,ry,col){poly(Array.from({length:32},(_,i)=>[x+rx*Math.cos(i*Math.PI/16),y+ry*Math.sin(i*Math.PI/16)]),col)}
  function stroke(pts,width,color,closed=false){let p=closed?pts.concat([pts[0]]):pts;for(let i=1;i<p.length;i++){let [x,y]=p[i-1],[xx,yy]=p[i],l=Math.hypot(xx-x,yy-y);if(l===0)continue;let a=-(yy-y)*width/2/l,b=(xx-x)*width/2/l;poly([[x+a,y+b],[xx+a,yy+b],[xx-a,yy-b],[x-a,y-b]],color);ellipse(x,y,width/2,width/2,color);ellipse(xx,yy,width/2,width/2,color)}}
  function shape(pts,fill,outline=2.5){poly(pts,fill);if(outline)stroke(pts,outline,C.ink,true)}
  function rect(x,y,w,h,fill,o=2.5){shape([[x,y],[x+w,y],[x+w,y+h],[x,y+h]],fill,o)}
  function beam(a,b,w=7,color=C.wood){stroke([a,b],w+3,C.ink);stroke([a,b],w,color);const d=Math.hypot(b[0]-a[0],b[1]-a[1]),off=[(b[1]-a[1])/d*1.4,-(b[0]-a[0])/d*1.4];stroke([[a[0]+off[0],a[1]+off[1]],[b[0]+off[0],b[1]+off[1]]],1.5,C.light)}
  function nail(x,y){ellipse(x,y,1.35,1.35,C.ink);ellipse(x-.25,y-.35,.55,.55,C.high)}
  if(kind==="LookoutPost"){
    // Support legs and stair geometry, then open floor and rails in depth order.
    for(const x of [25,94]){rect(x,87,8,23,C.shade);stroke([[x+2,91],[x+2,107]],1.2,C.light)}
    beam([30,100],[98,100],5,C.dark);
    // Short south stair, drawn before platform lip.
    shape([[47,88],[81,88],[85,116],[43,116]],C.shade);
    for(let i=0;i<4;i++){let y=92+i*6;shape([[47-i,y],[81+i,y],[81+i,y+4],[47-i,y+4]],i%2?C.light:C.wood,1.8)}
    // Deck plane, front rim and individual horizontal plank seams.
    shape([[19,34],[109,34],[111,94],[17,94]],C.wood,3);
    shape([[17,94],[111,94],[106,101],[22,101]],C.shade,2.5);
    for(let i=1;i<6;i++){let y=34+i*10;stroke([[20-(i*.35),y],[108+(i*.35),y]],1.55,C.dark);stroke([[21-i*.25,y+2],[107+i*.25,y+2]],.9,C.light)}
    for(const [x,y,l] of [[34,47,13],[79,57,17],[49,68,17],[85,78,10],[24,85,15]])stroke([[x,y],[x+l,y]],.8,C.edge);
    // rear parapet: pale top caps and dark board seams, central standing floor clear.
    for(let i=0;i<7;i++){let x=21+i*12.3;shape([[x,18],[x+11,18],[x+11,40],[x,40]],i%2?C.edge:C.wood,1.6);stroke([[x+2,21],[x+2,36]],1,C.light)}
    beam([20,18],[108,18],6,C.light);
    beam([21,40],[107,40],5,C.edge);
    // side rails angled to match deck plane; open front entrance.
    for(const side of [-1,1]){
      const x=64+side*44;
      const outer=64+side*45.5;
      for(const y of [31,57,83]){rect(x-4,y-11,8,21,C.shade,2);stroke([[x-1,y-8],[x-1,y+5]],1.1,C.light)}
      beam([x,28],[outer,79],6,C.wood);
      beam([x,43],[outer,91],5,C.edge);
      rect(outer-4,74,8,25,C.wood,2);
      rect(outer-5,73,10,6,C.light,2);
      nail(outer,87);
    }
    // front rail segments and a broad stair opening.
    beam([20,82],[40,82],6,C.light);beam([88,82],[108,82],6,C.light);
    beam([21,93],[40,93],4,C.edge);beam([88,93],[107,93],4,C.edge);
    for(const x of [40,88]){rect(x-3.5,78,7,22,C.wood,2);rect(x-4.5,77,9,5,C.light,1.8);nail(x,90)}
    for(const x of [25,101])nail(x,97);
  } else {
    // Cross-braced timber trestle and broad foot blocks.
    beam([39,106],[85,77],5,C.dark);beam([88,106],[43,76],5,C.edge);
    for(const x of [38,82]){rect(x,72,9,39,C.shade,2.8);stroke([[x+2,77],[x+2,106]],1.2,C.light);rect(x-4,108,17,6,C.wood,2);nail(x+4,103)}
    // Feed trough directly under the perch.
    beam([40,91],[88,91],5,C.dark);
    shape([[48,87],[80,87],[85,98],[43,98]],C.edge,2.5);
    shape([[50,90],[78,90],[79,94],[49,94]],C.deep,1.8);
    for(const [x,y] of [[53,92],[59,93],[66,91],[71,93],[75,92]])ellipse(x,y,1.35,.8,C.high);
    shape([[43,98],[85,98],[82,103],[46,103]],C.shade,2);
    // Sheltered bird compartment with timber siding.
    shape([[34,46],[94,46],[94,79],[34,79]],C.wood,3);
    for(const x of [39,48,80,89])stroke([[x,54],[x,76]],1.35,C.dark);
    shape([[43,52],[85,52],[85,73],[43,73]],C.deep,2.5);
    shape([[47,55],[81,55],[81,69],[47,69]],"#38332d",0);
    // Gabled roof with shallow top-facing planes, separate board lines.
    shape([[64,12],[25,30],[24,55],[64,37]],C.roofLight,3);
    shape([[64,12],[103,30],[104,55],[64,37]],C.roof,3);
    for(let i=1;i<=3;i++){let f=i/4;let x1=64+(25-64)*f,y1=12+(30-12)*f;let x2=64+(24-64)*f,y2=37+(55-37)*f;stroke([[x1,y1],[x2,y2]],1.4,C.dark);stroke([[x1+2,y1+.4],[x2+2,y2-.5]],1,C.light);x1=64+(103-64)*f;y1=12+(30-12)*f;x2=64+(104-64)*f;y2=37+(55-37)*f;stroke([[x1,y1],[x2,y2]],1.4,C.deep);stroke([[x1-2,y1+.4],[x2-2,y2-.5]],.8,C.edge)}
    shape([[24,55],[64,37],[104,55],[96,59],[64,45],[32,59]],C.wood,2.5);
    beam([64,12],[64,37],4,C.light);
    // Perch, a single stylized crow silhouette (not an actual animal pawn).
    beam([37,76],[91,76],5,C.light);
    stroke([[59,72],[58,76],[61,76]],1.6,C.ink);stroke([[65,72],[65,76],[68,76]],1.6,C.ink);
    shape([[52,66],[48,71],[43,73],[54,73],[61,72],[69,69],[69,62],[63,59],[57,60]],"#333431",1.8);
    ellipse(70,60,6.2,6.5,C.ink);ellipse(70,59.3,4.8,5.2,"#454540");
    shape([[74,59],[82,61],[74,63]],"#77705a",1.2);
    shape([[54,64],[63,62],[67,65],[61,69],[54,70]],"#494945",1.2);
    ellipse(72,58,1.1,1.1,"#dfc99b");
    nail(40,76);nail(88,76);
  }
  // Premultiplied box supersampling, then unpremultiply; preserve true transparency.
  const rgba=new Uint8Array(N*N*4);
  for(let y=0;y<N;y++)for(let x=0;x<N;x++){let a=0,r=0,g=0,b=0;for(let j=0;j<S;j++)for(let i=0;i<S;i++){let k=((y*S+j)*W+x*S+i)*4,v=pix[k+3];a+=v;r+=pix[k]*v;g+=pix[k+1]*v;b+=pix[k+2]*v}let k=(y*N+x)*4;if(a){rgba[k]=Math.round(r/a);rgba[k+1]=Math.round(g/a);rgba[k+2]=Math.round(b/a);rgba[k+3]=Math.round(a/(S*S));}}
  return {width:N,height:N,rgba};
}
function png({width,height,rgba}){
 const u32=n=>[(n>>>24)&255,(n>>>16)&255,(n>>>8)&255,n&255];
 const crc=(a)=>{let c=0xffffffff;for(const b of a){c^=b;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0)}return (c^0xffffffff)>>>0};
 const chunk=(type,body)=>{let a=[...type].map(c=>c.charCodeAt(0)).concat(Array.from(body));return u32(body.length).concat(a,u32(crc(a)))};
 let raw=[];for(let y=0;y<height;y++){raw.push(0);for(let i=y*width*4;i<(y+1)*width*4;i++)raw.push(rgba[i]);}
 let z=[0x78,0x01],a=1,b=0;for(const v of raw){a=(a+v)%65521;b=(b+a)%65521}
 for(let p=0;p<raw.length;){let n=Math.min(65535,raw.length-p),m=(~n)&65535;z.push(p+n===raw.length?1:0,n&255,n>>>8,m&255,m>>>8);z=z.concat(raw.slice(p,p+n));p+=n;}z=z.concat(u32(((b<<16)|a)>>>0));
 return new Uint8Array([137,80,78,71,13,10,26,10].concat(chunk("IHDR",u32(width).concat(u32(height),[8,6,0,0,0])),chunk("IDAT",z),chunk("IEND",[])));
}
import {mkdirSync,writeFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
const out=fileURLToPath(new URL('../1.7/Textures/Things/Building/MFSF/',import.meta.url));
mkdirSync(out,{recursive:true});
for(const kind of ['LookoutPost','WatchcrowTower'])writeFileSync(out+kind+'.png',png(render(kind)));
