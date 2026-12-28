'use strict'; importScripts('bridge.js');
const api=typeof browser!=='undefined'?browser:chrome;
const menuId='dmh-review-link',groupMenuId='dmh-review-selection';
let pending=null, watching=false, reviewBusy=false;
async function badge(text){try{await api.action.setBadgeText({text});}catch{}}
async function setPending(values,source){
 const urls=cleanLinks(Array.isArray(values)?values:[values]);if(!urls.length)return null;
 pending={url:urls[0],urls,source,id:String(Date.now())+Math.random(),expiresAt:Date.now()+10*60*1000};
 if(api.storage.session)await api.storage.session.set({dmhPending:pending});
 await badge('1');return pending;
}
async function getPending(){
 if(api.storage.session){const s=await api.storage.session.get('dmhPending');pending=s.dmhPending||null;}
 if(!pending||pending.expiresAt<Date.now()){await clearPending();return null;}return pending;
}
async function clearPending(){pending=null;if(api.storage.session)await api.storage.session.remove('dmhPending');await badge('');}
function createMenu(){
 try{api.contextMenus.create({id:menuId,title:'باز کردن پنجره دانلود حامد',contexts:['link']});}catch{}
 try{api.contextMenus.create({id:groupMenuId,title:'دانلود گروهی پیوندهای انتخاب‌شده',contexts:['selection']});}catch{}
}
api.runtime.onInstalled.addListener(()=>{if(typeof browser!=='undefined')api.contextMenus.removeAll().then(createMenu);else api.contextMenus.removeAll(createMenu);});
async function openNativeReview(candidate){
 if(!candidate)return;
 if(reviewBusy)return; // Keep new candidate visible, never stack modal windows.
 reviewBusy=true;
 try{
  const {token}=await api.storage.local.get('token');
  if(!token)throw new Error('No local bridge key');
  const status=await request('status',token);
  if(status.reviewDialog!==true||(candidate.urls.length>1&&status.reviewBatch!==true))throw new Error('Native review unavailable');
  // A native dialog is the only confirmation. Closing it is a normal outcome.
  await request('add',token,candidate.urls,true);
  const latest=await getPending();if(latest?.id===candidate.id)await clearPending();
 }catch{
  // Preserve the suggestion rather than lose the download on bridge errors.
  // Never open a chrome-extension panel automatically, even if the desktop is unavailable.
 }finally{reviewBusy=false;}
}
async function selectedLinks(info,tab){
 let values=(info.selectionText||'').match(/https?:\/\/[^\s<>"']+/gi)||[];
 if(tab?.id&&!tab.incognito&&api.scripting&&await api.permissions.contains({permissions:['activeTab','scripting']})){
  try{
   const [{result}]=await api.scripting.executeScript({target:{tabId:tab.id},func:()=>{
    const selection=window.getSelection();if(!selection||selection.isCollapsed)return [];
    const links=new Set();
    for(const a of document.querySelectorAll('a[href]')){
     for(let i=0;i<selection.rangeCount;i++)if(selection.getRangeAt(i).intersectsNode(a)){links.add(a.href);break;}
     if(links.size>=50)break;
    }return [...links];
   }});
   values=[...values,...(result||[])];
  }catch{}
 }
 return cleanLinks(values);
}
api.contextMenus.onClicked.addListener(async(info,tab)=>{
 if(tab?.incognito)return;
 if(info.menuItemId===menuId&&info.linkUrl)
  await openNativeReview(await setPending(info.linkUrl,'context'));
 else if(info.menuItemId===groupMenuId){
  const urls=await selectedLinks(info,tab);
  if(urls.length)await openNativeReview(await setPending(urls,'context'));
  // No selected URLs: never read the whole page or launch a review.
 }
});
function autoReviewUrl(value){
 const [candidate]=cleanLinks([value]);if(!candidate)return null;
 const u=new URL(candidate);
 if(u.protocol!=='https:'||u.hash||!u.hostname.includes('.')||/^\d|:|(?:^|\.)(?:local|localhost|internal|lan|home)$/i.test(u.hostname))return null;
 // Permit ordinary public download parameters, not signed/authenticated URLs.
 const publicKeys=new Set(['download','file','filename','id','format','version','lang','quality','type']);
 if(u.search.length>512||[...u.searchParams].some(([k,v])=>!publicKeys.has(k.toLowerCase())||v.length>128))return null;
 return candidate;
}
async function onDownload(item){
 const {watchDownloads,autoOpen}=await api.storage.local.get(['watchDownloads','autoOpen']);
 if(watchDownloads!==true||item.incognito||item.byExtensionId===api.runtime.id)return;
 if(!(await api.permissions.contains({permissions:['downloads']})))return;
 const candidate=await setPending(item.url,'download');
 if(!candidate||!autoOpen||!autoReviewUrl(item.url)||(item.danger&&item.danger!=='safe'))return;
 await openNativeReview(candidate);
}
function observeDownloads(enable){
 if(!api.downloads?.onCreated)return;
 if(enable&&!api.downloads.onCreated.hasListener(onDownload))api.downloads.onCreated.addListener(onDownload);
 if(!enable&&api.downloads.onCreated.hasListener(onDownload))api.downloads.onCreated.removeListener(onDownload);
 watching=enable;
}
async function loadWatch(){
 const {watchDownloads}=await api.storage.local.get('watchDownloads');
 observeDownloads(watchDownloads===true&&await api.permissions.contains({permissions:['downloads']}));
}
api.permissions.onRemoved.addListener(async p=>{
 if(p.permissions?.includes('downloads')){observeDownloads(false);await api.storage.local.set({watchDownloads:false,autoOpen:false});await clearPending();}
});
if(api.downloads?.onCreated)api.downloads.onCreated.addListener(onDownload);
loadWatch().catch(()=>{});
api.runtime.onMessage.addListener((message,sender,sendResponse)=>{
 if(sender.id!==api.runtime.id||!sender.url?.startsWith(api.runtime.getURL('')))return;
 (async()=>{
  if(message.type==='candidate')return {candidate:await getPending()};
  if(message.type==='clear'){await clearPending();return {ok:true};}
  if(message.type==='watch'){await loadWatch();return {watching};}
  if(message.type==='open'){
   const candidate=await setPending(message.urls,'panel');
   if(!candidate)throw new Error('پیوند معتبر نیست');
   await openNativeReview(candidate);return {ok:true,remaining:!!(await getPending())};
  }
  throw new Error('درخواست ناشناخته');
 })().then(sendResponse,()=>sendResponse({error:'خطای داخلی افزونه'}));return true;
});
