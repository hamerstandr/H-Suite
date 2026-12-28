'use strict';
const ORIGIN='http://127.0.0.1:24680';
function cleanLinks(values) {
 const links=new Set();
 for(const entry of values){
  try{const u=new URL(String(entry).trim());if(!['http:','https:'].includes(u.protocol)||u.username||u.password||u.href.length>4096)continue;links.add(u.href);}catch{}
  if(links.size>=50)break;
 }
 return [...links];
}
async function request(path,token,urls){
 if(!token || typeof token!=='string')throw new Error('Pair H Suite first');
 if(path!=='status'&&path!=='add')throw new Error('Unsupported request');
 const body=path==='add'?JSON.stringify({links:cleanLinks(urls).map(url=>({url})),type:'manual',extensionVersion:'1.0.0'}):undefined;
 if(body&&JSON.parse(body).links.length===0)throw new Error('No valid download links');
 const controller=new AbortController(),timer=setTimeout(()=>controller.abort(),90000);
 try{
  const res=await fetch(ORIGIN+'/'+path+'/',{method:body?'POST':'GET',headers:{'X-DMH-Api-Token':token,...(body?{'Content-Type':'application/json'}:{})},body,redirect:'error',credentials:'omit',cache:'no-store',signal:controller.signal});
  if(!res.ok)throw new Error('H Suite HTTP '+res.status);
  const data=await res.json();
  if(path==='add'&&(!data.success||!(data.addedCount>0)))throw new Error('No downloads confirmed');
  if(path==='status'&&data.status!=='running')throw new Error('Invalid H Suite response');
  return data;
 }finally{clearTimeout(timer);}
}
if(typeof module!=='undefined')module.exports={cleanLinks,request};
