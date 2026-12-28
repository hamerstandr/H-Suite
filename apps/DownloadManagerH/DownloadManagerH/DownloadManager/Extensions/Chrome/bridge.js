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
async function request(path,token,urls,review=false){
 if(!token || typeof token!=='string')throw new Error('ابتدا کلید اتصال مدیر دانلود حامد را ذخیره کنید');
 if(path!=='status'&&path!=='add')throw new Error('درخواست پشتیبانی نمی‌شود');
 const body=path==='add'?JSON.stringify({links:cleanLinks(urls).map(url=>({url})),type:review?'review':'manual',extensionVersion:'3.2.2'}):undefined;
 if(body&&JSON.parse(body).links.length===0)throw new Error('هیچ پیوند معتبر دانلودی وارد نشده');
 const controller=new AbortController(),timer=setTimeout(()=>controller.abort(),90000);
 try{
  const res=await fetch(ORIGIN+'/'+path+'/',{method:body?'POST':'GET',headers:{'X-DMH-Api-Token':token,...(body?{'Content-Type':'application/json'}:{})},body,redirect:'error',credentials:'omit',cache:'no-store',signal:controller.signal});
  if(!res.ok)throw new Error('خطای اتصال مدیر دانلود حامد: '+res.status);
  const data=await res.json();
  if(path==='add'&&!review&&(!data.success||!(data.addedCount>0)))throw new Error('هیچ دانلودی تأیید نشد');
  if(path==='status'&&data.status!=='running')throw new Error('پاسخ نامعتبر از مدیر دانلود حامد');
  return data;
 }finally{clearTimeout(timer);}
}
if(typeof module!=='undefined')module.exports={cleanLinks,request};
