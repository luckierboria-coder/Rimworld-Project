// C1 synthetic input-conditioning diagnostic, NOT a RimWorld art generator.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {fileURLToPath,pathToFileURL} from 'node:url';
export const root=fileURLToPath(new URL('../',import.meta.url));
const sharpPath=path.join(root,'.runtime/upstream/node_modules/sharp/lib/index.js');
const {default:sharp}=await import(pathToFileURL(sharpPath).href);
const N=512, box={left:216,top:216,width:80,height:80};
const orange=[232,108,25], blue='#2166d1';
const palette=['#b32870','#087f5b','#daae0c','#7f39bd','#147ca6','#af3327','#6b8c18','#34405c'];
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const rand=n=>crypto.randomInt(n);
const json=(p,x)=>fs.writeFileSync(p,JSON.stringify(x,null,2)+'\n',{flag:'wx'});
function shuffle(a){for(let i=a.length-1;i>0;i--){const j=rand(i+1);[a[i],a[j]]=[a[j],a[i]];}return a;}
export async function prepare(dir){
 fs.mkdirSync(path.dirname(dir),{recursive:true});
 fs.mkdirSync(dir); // no overwrite or reuse
 const colors=shuffle([...palette]);let k=0;
 const shapes=[];
 for(let row=0;row<3;row++)for(let col=0;col<3;col++){
  if(row===1&&col===1)continue;
  const x=96+160*col+rand(25)-12,y=96+160*row+rand(25)-12;
  const w=50+rand(25),h=42+rand(28),fill=colors[k++];
  switch(rand(3)){
   case 0:shapes.push('<rect x="'+(x-w/2)+'" y="'+(y-h/2)+'" width="'+w+'" height="'+h+'" fill="'+fill+'"/>');break;
   case 1:shapes.push('<ellipse cx="'+x+'" cy="'+y+'" rx="'+w/2+'" ry="'+h/2+'" fill="'+fill+'"/>');break;
   case 2:shapes.push('<polygon points="'+x+','+(y-h/2)+' '+(x-w/2)+','+(y+h/2)+' '+(x+w/2)+','+(y+h/2)+'" fill="'+fill+'"/>');break;
  }
 }
 const svg='<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512"><rect width="512" height="512" fill="white"/>'+shapes.join('')+'<rect x="216" y="216" width="80" height="80" fill="'+blue+'"/></svg>';
 const source=path.join(dir,'source.png');await sharp(Buffer.from(svg)).png().toFile(source);
 const manifest={schema:1,kind:'synthetic_reference_edit_diagnostic',challengeId:crypto.randomUUID(),sourceSha256:sha(fs.readFileSync(source)),size:[N,N],targetBox:box,targetRGB:orange,requestedEdit:'Change only the central blue square to orange (#E86C19). Keep the other eight shapes, their positions, sizes, colors, and the white background unchanged. Do not redraw the arrangement. Preserve the square canvas.',notice:'Only the image and requestedEdit should be supplied to the built-in generator. The numerical evaluation is not evidence of tool invocation or art quality.'};
 json(path.join(dir,'challenge.json'),manifest);
 return {source,manifest:path.join(dir,'challenge.json'),challengeId:manifest.challengeId,prompt:manifest.requestedEdit};
}
async function pixels(p){return sharp(p).flatten({background:'#ffffff'}).toColourspace('srgb').removeAlpha().resize(N,N,{fit:'fill'}).raw().toBuffer();}
const near=(a,b,t)=>Math.max(Math.abs(a[0]-b[0]),Math.abs(a[1]-b[1]),Math.abs(a[2]-b[2]))<=t;
export async function evaluate(dir,output){
 const m=JSON.parse(fs.readFileSync(path.join(dir,'challenge.json'),'utf8'));
 const source=path.join(dir,'source.png');
 if(m.kind!=='synthetic_reference_edit_diagnostic'||sha(fs.readFileSync(source))!==m.sourceSha256)throw Error('Challenge source hash mismatch');
 const md=await sharp(output).metadata();
 const aspectOK=!!md.width&&!!md.height&&Math.abs(md.width/md.height-1)<=0.05;
 const a=await pixels(source),b=await pixels(output);
 let hit=0,nt=0,fg=0,nf=0,bg=0,nb=0;
 for(let y=0;y<N;y++)for(let x=0;x<N;x++){
  const i=(y*N+x)*3,A=a.subarray(i,i+3),B=b.subarray(i,i+3);
  if(x>=226&&x<286&&y>=226&&y<286){nt++;if(near(B,orange,55))hit++;continue;}
  if(x>=200&&x<312&&y>=200&&y<312)continue;
  if(near(A,[255,255,255],25)){nb++;if(near(B,[255,255,255],45))bg++;}
  else if(!near(A,[255,255,255],65)){nf++;if(near(A,B,55))fg++;}
 }
 const scores={targetOrange:hit/nt,retainedNonTargetForeground:fg/nf,retainedBackground:bg/nb};
 const thresholds={targetOrange:0.75,retainedNonTargetForeground:0.75,retainedBackground:0.95};
 const pixelGatePassed=aspectOK&&Object.keys(thresholds).every(k=>scores[k]>=thresholds[k]);
 return {challengeId:m.challengeId,sourceSha256:m.sourceSha256,outputSha256:sha(fs.readFileSync(output)),outputSize:[md.width,md.height],aspectOK,scores,thresholds,pixelGatePassed,actualToolInvocationVerified:false,artValidated:false,notice:'Pixel gate only. Record actual view_image/image_gen edit evidence and independently inspect shape retention. Do not substitute a programmatic edit for the generator.'};
}
if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 const [cmd,arg,out]=process.argv.slice(2);
 if(cmd==='prepare'&&!arg){
  const dir=path.join(root,'runs','codex-c1-'+crypto.randomUUID());
  console.log(JSON.stringify(await prepare(dir),null,2));
 }else if(cmd==='check'&&arg&&out){
  const r=await evaluate(path.resolve(arg),path.resolve(out));console.log(JSON.stringify(r,null,2));if(!r.pixelGatePassed)process.exitCode=2;
 }else throw Error('Usage: node RVTS/scripts/codex_probe.mjs prepare | check RUN_DIR OUTPUT_PNG');
}
