import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {spawnSync} from 'node:child_process';
const root=fileURLToPath(new URL('../',import.meta.url));
const repo=process.argv[2]||process.env.RVTS_PRIVATE_REPO;
if(!repo||!/^[-A-Za-z0-9_.]+\/[-A-Za-z0-9_.]+$/.test(repo))throw new Error('Pass the authorized private GitHub owner/repository; do not pass a URL containing credentials.');
const url='https://github.com/'+repo+'.git';
const dest=path.join(root,'.runtime','private-reference');
const library=path.join(dest,'RVTS','library');
function git(args,cwd=root,capture=false){
 const r=spawnSync('git',args,{cwd,encoding:'utf8',stdio:capture?['ignore','pipe','inherit']:'inherit'});
 if(r.error||r.status!==0)throw new Error('Git failed; confirm access to the private repository and inspect local checkout. No force or reset is performed.');
 return (r.stdout||'').trim();
}
if(!fs.existsSync(dest)){
 fs.mkdirSync(path.dirname(dest),{recursive:true});
 git(['clone','--filter=blob:none','--no-checkout','--single-branch','--branch','main',url,dest]);
 git(['sparse-checkout','set','--no-cone','/RVTS/library/','/RVTS/README.md','/RVTS/sources.json'],dest);
 git(['checkout','main'],dest);
}else{
 if(git(['remote','get-url','origin'],dest,true)!==url)throw new Error('Existing private checkout has a different origin; inspect manually.');
 if(git(['branch','--show-current'],dest,true)!=='main')throw new Error('Private checkout not on main; inspect manually.');
 if(git(['status','--porcelain'],dest,true))throw new Error('Private checkout has changes; review and commit separately before synchronizing.');
 git(['pull','--ff-only','origin','main'],dest);
}
const cat=JSON.parse(fs.readFileSync(path.join(library,'catalog.json'),'utf8'));
if(!Array.isArray(cat.items)||!cat.items.length)throw new Error('Private library missing or empty.');
for(const item of cat.items){
 const p=path.resolve(library,item.file);
 if(!p.startsWith(library+path.sep)||!fs.existsSync(p))throw new Error('Missing or unsafe catalog path: '+item.id);
}
console.log(JSON.stringify({referenceCount:cat.items.length,privateCommit:git(['rev-parse','HEAD'],dest,true),libraryDirectory:library,next:'Run node RVTS/scripts/bootstrap.mjs to print MCP settings. Do not commit private-reference to this public repository.'},null,2));
