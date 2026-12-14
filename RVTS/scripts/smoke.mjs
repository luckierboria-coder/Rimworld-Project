import path from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
const root=fileURLToPath(new URL('../',import.meta.url));
const upstream=path.join(root,'.runtime','upstream');
const sdk=path.join(upstream,'node_modules/@modelcontextprotocol/sdk/dist/esm/client');
const {Client}=await import(pathToFileURL(path.join(sdk,'index.js')).href);
const {StdioClientTransport}=await import(pathToFileURL(path.join(sdk,'stdio.js')).href);
const transport=new StdioClientTransport({command:process.execPath,args:[path.join(upstream,'src/server.js')],env:{...process.env,RIMWORLD_ART_LIBRARY_DIR:path.resolve(process.env.RIMWORLD_ART_LIBRARY_DIR||path.join(root,'private-library')),RIMWORLD_ART_OUTPUT_DIR:path.resolve(process.env.RIMWORLD_ART_OUTPUT_DIR||path.join(root,'runs'))}});
const client=new Client({name:'rvts-smoke',version:'0.1.0'});
try {await client.connect(transport);const {tools}=await client.listTools();const required=['search_references','get_reference','prepare_texture_brief','process_texture','inspect_texture','add_reference_group','update_reference_group'];for(const name of required)if(!tools.some(t=>t.name===name))throw new Error('Missing tool '+name);const result=await client.callTool({name:'search_references',arguments:{category:'building',styleFamily:'vanilla',limit:3}});if(result.isError)throw new Error(JSON.stringify(result));const item=result.content?.find(c=>c.type==='text');const payload=JSON.parse(item.text);if(!(payload.matched>0&&payload.results?.length))throw new Error('No building references');console.log(JSON.stringify({tools:required,buildingResults:payload.results,artValidated:false},null,2));}finally{await client.close();}
