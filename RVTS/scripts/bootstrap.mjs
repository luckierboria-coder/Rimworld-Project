import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {spawnSync} from 'node:child_process';
const root=fileURLToPath(new URL('../',import.meta.url));
const lock=JSON.parse(fs.readFileSync(path.join(root,'upstream/LOCK.json'),'utf8'));
if(+process.versions.node.split('.')[0]<22) throw new Error('Node.js 22+ required');
const upstream=path.join(root,'.runtime','upstream');
const synced=path.join(root,'.runtime','private-reference','RVTS','library');
const lib=path.resolve(process.env.RIMWORLD_ART_LIBRARY_DIR||(fs.existsSync(path.join(synced,'catalog.json'))?synced:path.join(root,'private-library')));
if(process.env.RVTS_REQUIRE_PRIVATE==='1'&&!fs.existsSync(path.join(lib,'catalog.json')))throw new Error('Private reference catalog missing; sync authorized private storage or set RIMWORLD_ART_LIBRARY_DIR.');
const output=path.resolve(process.env.RIMWORLD_ART_OUTPUT_DIR||path.join(root,'runs'));
function run(cmd,args,cwd=root,capture=false){const r=spawnSync(cmd,args,{cwd,encoding:'utf8',stdio:capture?['ignore','pipe','inherit']:'inherit',shell:process.platform==='win32'&&cmd==='npm'});if(r.error||r.status!==0)throw new Error(cmd+' failed: '+(r.error||r.status));return (r.stdout||'').trim();}
if(!fs.existsSync(upstream)){fs.mkdirSync(path.dirname(upstream),{recursive:true});run('git',['clone','--no-checkout',lock.repository,upstream]);run('git',['checkout','--detach',lock.commit],upstream);}
if(run('git',['rev-parse','HEAD'],upstream,true)!==lock.commit)throw new Error('Unexpected upstream checkout; inspect manually, no overwrite');
run('npm',['ci','--no-audit','--no-fund'],upstream);
fs.mkdirSync(lib,{recursive:true});fs.mkdirSync(output,{recursive:true});
console.log('\nMerge into client MCP config and reload:\n[mcp_servers.rimworldArt]\ncommand = '+JSON.stringify(process.execPath)+'\nargs = ['+JSON.stringify(path.join(upstream,'src/server.js'))+']\nenabled = true\nstartup_timeout_sec = 30\ntool_timeout_sec = 120\n[mcp_servers.rimworldArt.env]\nRIMWORLD_ART_LIBRARY_DIR = '+JSON.stringify(lib)+'\nRIMWORLD_ART_OUTPUT_DIR = '+JSON.stringify(output));
