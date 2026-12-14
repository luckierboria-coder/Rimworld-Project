import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {pathToFileURL} from 'node:url';
import {prepare,evaluate,root} from './codex_probe.mjs';
const {default:sharp}=await import(pathToFileURL(path.join(root,'.runtime/upstream/node_modules/sharp/lib/index.js')).href);
test('Synthetic fixtures only: exact, unchanged, unrelated, wrong aspect, tampered source',async()=>{
 const temp=fs.mkdtempSync(path.join(os.tmpdir(),'rvts-c1-'));
 try{
  const dir=path.join(temp,'challenge');await prepare(dir);
  const source=path.join(dir,'source.png'),edited=path.join(temp,'edited.png');
  // This deterministic fixture is solely a unit test of the evaluator, never a C1 generator result.
  const overlay=await sharp({create:{width:80,height:80,channels:3,background:'#e86c19'}}).png().toBuffer();
  await sharp(source).composite([{input:overlay,left:216,top:216}]).png().toFile(edited);
  assert.equal((await evaluate(dir,edited)).pixelGatePassed,true);
  assert.equal((await evaluate(dir,edited)).actualToolInvocationVerified,false);
  assert.equal((await evaluate(dir,source)).pixelGatePassed,false);
  const wrong=path.join(temp,'wrong.png');await sharp({create:{width:512,height:512,channels:3,background:'#ffffff'}}).composite([{input:overlay,left:216,top:216}]).png().toFile(wrong);
  assert.equal((await evaluate(dir,wrong)).pixelGatePassed,false);
  const stretched=path.join(temp,'stretched.png');await sharp(edited).resize(600,512,{fit:'fill'}).png().toFile(stretched);
  assert.equal((await evaluate(dir,stretched)).aspectOK,false);
  const resized=path.join(temp,'resized.png');await sharp(edited).resize(1024,1024).png().toFile(resized);
  assert.equal((await evaluate(dir,resized)).pixelGatePassed,true);
  await assert.rejects(()=>prepare(dir));
  fs.appendFileSync(source,Buffer.from('tamper'));
  await assert.rejects(()=>evaluate(dir,edited),/hash mismatch/);
 }finally{fs.rmSync(temp,{recursive:true,force:true})}
});
