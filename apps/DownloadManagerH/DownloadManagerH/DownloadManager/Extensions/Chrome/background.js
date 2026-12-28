'use strict';
importScripts('bridge.js');
const api=typeof browser!=='undefined'?browser:chrome;
const menuId='dmh-review-link';
let pending=null, watching=false, autoBusy=false;
async function badge(text){try{await api.action.setBadgeText({text});}catch{}}
async function setPending(url,source){
 const [candidate]=cleanLinks([url]);if(!candidate)return false;
 pending={url:candidate,source,expiresAt:Date.now()+10*60*1000};
 if(api.storage.session)await api.storage.session.set({dmhPending:pending});
 await badge('1');return true;
}
async function getPending(){
 if(api.storage.session){const s=await api.storage.session.get('dmhPending');pending=s.dmhPending||null;}
 if(!pending||pending.expiresAt<Date.now()){await clearPending();return null;}return pending;
}
async function clearPending(){pending=null;if(api.storage.session)await api.storage.session.remove('dmhPending');await badge('');}
function createMenu(){try{api.contextMenus.create({id:menuId,title:'بررسی پیوند در مدیر دانلود حامد',contexts:['link']});}catch{}}
api.runtime.onInstalled.addListener(()=>{if(typeof browser!=='undefined')api.contextMenus.removeAll().then(createMenu);else api.contextMenus.removeAll(createMenu);});
api.contextMenus.onClicked.addListener(async info=>{
 if(info.menuItemId!==menuId||!info.linkUrl)return;
 if(await setPending(info.linkUrl,'context'))await api.tabs.create({url:api.runtime.getURL('panel.html')});
});
function autoReviewUrl(value){
 const [candidate]=cleanLinks([value]);if(!candidate)return null;
 const u=new URL(candidate);
 if(u.protocol!=='https:'||u.search||u.hash||!u.hostname.includes('.')||/^\d|:|(?:^|\.)(?:local|localhost|internal|lan|home)$/i.test(u.hostname))return null;
 return candidate;
}
async function onDownload(item){
 const {watchDownloads}=await api.storage.local.get("watchDownloads");if(watchDownloads!==true||item.incognito||item.byExtensionId===api.runtime.id)return;
 if(!(await api.permissions.contains({permissions:['downloads']})))return;
 if(!(await setPending(item.url,'download')))return;
 const {autoOpen,token}=await api.storage.local.get(['autoOpen','token']);
 const url=autoReviewUrl(item.url);
 if(!autoOpen||!token||!url||autoBusy||(item.danger&&item.danger!=='safe'))return;
 autoBusy=true;
 try{
  const status=await request('status',token);
  if(status.reviewDialog!==true)return;
  await request('add',token,[url],true);
  const latest=await getPending();if(latest?.url===url&&latest.source==='download')await clearPending();
 }catch{}finally{autoBusy=false;}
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
  throw new Error('عملیات ناشناخته');
 })().then(sendResponse,()=>sendResponse({error:'عملیات انجام نشد'}));return true;
});
