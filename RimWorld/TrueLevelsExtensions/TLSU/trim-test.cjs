// Node 24 + xml-js. Lightweight DOM adapter for headless converter tests.
const fs=require('node:fs'),xml=require('xml-js')
function adapt(n,parent){
 Object.defineProperty(n,'parentElement',{value:parent})
 Object.defineProperties(n,{
  children:{get(){return (this.elements||[]).filter(x=>x.type==='element')}},
  childElementCount:{get(){return this.children.length}},
  tagName:{get(){return this.name}},
  textContent:{get(){return this.text??(this.elements||[]).map(x=>x.textContent).join('')},
  set(t){this.elements=[adapt({type:'text',text:t},this)]}}
 })
 n.remove=()=>parent.elements=parent.elements.filter(x=>x!==n)
 n.getAttribute=k=>n.attributes?.[k]
 n.closest=s=>s.split(',').includes(n.name)?n:parent?.closest(s)
 n.querySelectorAll=s=>{
  const nodes=n.children.flatMap(c=>[c,...c.querySelectorAll('*')])
  if(s==='*')return nodes
  if(s.startsWith(':scope > '))return s.slice(9).split(' > ').reduce((a,k)=>a.flatMap(x=>x.children.filter(y=>y.name===k)),[n])
  if(s.includes(' > ')){
   const [p,k]=s.split(' > ')
   return nodes.filter(x=>x.parentElement.name===p&&(k==='*'||(k==='li'||k==='li[Class]')&&x.name==='li'&&(k==='li'||x.attributes?.Class)))
  }
  return nodes.filter(x=>x.name===s)
 }
 n.querySelector=s=>n.querySelectorAll(s)[0]
 n.getElementsByTagName=n.querySelectorAll
 for(const c of n.elements||[])adapt(c,n)
 return n
}
class DOMParser{parseFromString(s){let d=adapt(xml.xml2js(s));d.documentElement=d.children[0];return d}}
class XMLSerializer{serializeToString(d){return xml.js2xml(d)}}
const code=fs.readFileSync(__dirname+'/Trim.html','utf8').split('<script>')[1].split('const $=')[0]
const convert=new Function('DOMParser','XMLSerializer',code+';return convert')(DOMParser,XMLSerializer)
;(async()=>{
 for(const s of JSON.parse(fs.readFileSync(0,'utf8'))){
  try{console.log(JSON.stringify({out:await convert(s,()=>{},process.argv[2]||'',process.argv[3]||'')}))}
  catch(e){console.log(JSON.stringify({error:e.message}))}
 }
})()
