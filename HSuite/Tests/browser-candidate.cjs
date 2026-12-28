'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const base=path.join(__dirname,'../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions');
function event(){const f=new Set();return{addListener:x=>f.add(x),removeListener:x=>f.delete(x),hasListener:x=>f.has(x),async emit(...args){await Promise.all([...f].map(x=>x(...args)));}}}
(async()=>{
 for(const b of ['Chrome','Edge','Firefox']){
  const local={token:'fixture-secret'},session={},granted=new Set(),badges=[],menus=[],native=[],http=[],cancelledIds=[],downloadRows=new Map();let addCount=null,handoffApproved=true,reviewSupported=true,accept=true,ambiguous=false,missing=false,ready=false;
  const storage=o=>({async get(k){return Object.fromEntries((Array.isArray(k)?k:[k]).map(x=>[x,o[x]]));},async set(v){Object.assign(o,v);},async remove(k){delete o[k];}});
  const api={runtime:{id:'qa-only',getURL:s=>'chrome-extension://qa-only/'+s,onInstalled:event(),onMessage:event(),sendNativeMessage(host,payload,cb){
    native.push({host,payload:JSON.parse(JSON.stringify(payload))});assert.equal(host,'ir.hamed.downloadmanager');assert.equal('token' in payload,false);
    const error=missing?'Specified native messaging host not found.':ambiguous&&payload.action==='review'?'Native host has exited.':null;
    const r=payload.action==='status'?{status:ready?'ready':'running',reviewDialog:reviewSupported,reviewBatch:reviewSupported}:accept?{success:true,addedCount:addCount??payload.urls.length,cancelled:false,handoffApproved}:{cancelled:true,addedCount:0};
    if(cb){if(error)api.runtime.lastError={message:error};cb(error?undefined:r);delete api.runtime.lastError;}else return error?Promise.reject(Error(error)):Promise.resolve(r);
   }},storage:{local:storage(local),session:storage(session)},permissions:{contains:async p=>p.permissions.every(x=>granted.has(x)),onRemoved:event()},downloads:{onCreated:event(),search:async({id})=>downloadRows.has(id)?[downloadRows.get(id)]:[],cancel:async id=>{cancelledIds.push(id);downloadRows.get(id).state='interrupted';}},action:{setBadgeText:async({text})=>badges.push(text)},contextMenus:{removeAll:cb=>cb?cb():Promise.resolve(),create:x=>menus.push(x),onClicked:event()}};
  const context={console,URL,AbortController,setTimeout,clearTimeout,fetch:async(url,options)=>{
   http.push({url,body:options.body});assert.equal(options.credentials,'omit');assert.equal(options.redirect,'error');assert.equal(options.headers['X-DMH-Api-Token'],'fixture-secret');
   if(url.endsWith('/status/'))return{ok:true,json:async()=>({status:'running',reviewDialog:true,reviewBatch:true})};
   assert.equal(url,'http://127.0.0.1:24680/add/');assert.equal(JSON.parse(options.body).type,'review');
   return{ok:true,json:async()=>({success:true,addedCount:JSON.parse(options.body).links.length})};
  },chrome:api};
  if(b==='Firefox')context.browser=api;
  const sandbox=vm.createContext(context);vm.runInContext(fs.readFileSync(path.join(base,b,'bridge.js'),'utf8'),sandbox);sandbox.importScripts=()=>{};vm.runInContext(fs.readFileSync(path.join(base,b,'background.js'),'utf8'),sandbox);
  await new Promise(resolve=>setImmediate(resolve));await api.runtime.onInstalled.emit();assert.equal(menus[0].id,'dmh-review-link');
  await api.downloads.onCreated.emit({url:'https://example.com/disabled.zip'});assert(!session.dmhPending);
  await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/review.zip'});
  assert(session.dmhPending);assert.equal(native.length,0);assert.equal(http.length,0,'legacy key must not imply fallback');
  await vm.runInContext('clearPending()',sandbox);granted.add('downloads');granted.add('nativeMessaging');local.watchDownloads=true;
  await vm.runInContext('loadWatch()',sandbox);
  await api.downloads.onCreated.emit({url:'https://example.com/private.zip',incognito:true});assert(!session.dmhPending);
  await api.downloads.onCreated.emit({url:'https://example.com/public.zip'});assert.equal(session.dmhPending.url,'https://example.com/public.zip');assert.equal(native.length,0);
  await vm.runInContext('clearPending()',sandbox);local.autoOpen=true;
  for(const item of [{url:'https://example.com/private.zip?token=secret'},{url:'https://localhost/private.zip'},{url:'https://example.com/danger.zip',danger:'dangerous'},{url:'https://example.com/incognito.zip',incognito:true}])await api.downloads.onCreated.emit(item);
  assert.equal(native.length,0);assert.equal(http.length,0);
  await api.downloads.onCreated.emit({url:'https://example.com/auto.zip'});assert.equal(native.length,2);assert.equal(native.at(-1).payload.urls[0],'https://example.com/auto.zip');assert(!session.dmhPending);
  let nextId=10;
  async function detected(name,changes={},currentChanges={}){
   const item={id:nextId++,url:'https://example.com/'+name+'.zip',state:'in_progress',paused:false,danger:'safe',...changes};
   downloadRows.set(item.id,{...item,...currentChanges});
   await api.downloads.onCreated.emit(item);return item;
  }
  await detected('default-off');assert.deepEqual(cancelledIds,[]);
  local.confirmedHandoff=true;
  const accepted=await detected('accepted');assert.deepEqual(cancelledIds,[accepted.id]);assert.equal(downloadRows.get(accepted.id).state,'interrupted');
  handoffApproved=false;await detected('edited-or-not-durable');handoffApproved=undefined;await detected('missing-approval');handoffApproved=true;
  accept=false;await detected('declined');accept=true;
  addCount=0;await detected('zero-accepted');addCount=null;
  await detected('completed',{}, {state:'complete'});
  await detected('paused',{}, {paused:true});
  await detected('url-changed',{}, {url:'https://example.com/other.zip'});
  await detected('id-changed',{}, {id:999});
  await detected('failed',{}, {state:'interrupted',error:'NETWORK_FAILED'});
  await detected('unsafe',{url:'https://example.com/r.zip?token=secret'});
  missing=true;await detected('missing');missing=false;
  ambiguous=true;await detected('uncertain');ambiguous=false;assert(session.dmhPending.uncertain);await vm.runInContext('clearPending()',sandbox);
  local.bridgeMode='legacy';await detected('legacy');local.bridgeMode='native';
  local.autoOpen=false;await detected('auto-off');local.autoOpen=true;
  local.watchDownloads=false;await detected('watch-off');local.watchDownloads=true;
  assert.deepEqual(cancelledIds,[accepted.id],'only accepted exact active item may be cancelled');
  await vm.runInContext('clearPending()',sandbox);
  const previous=native.length;ready=true;await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-selection',selectionText:'https://example.com/a.zip https://example.com/b.zip'},{id:42});assert.equal(native.length,previous+2);assert.equal(native.at(-1).payload.urls.length,2);assert(!session.dmhPending);
  accept=false;await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/cancel.zip'});assert(!session.dmhPending,'native cancellation is not a retry');
  accept=true;reviewSupported=false;const pre=native.length;await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/unsupported.zip'});assert.equal(native.length,pre+1);assert(session.dmhPending&&!session.dmhPending.uncertain);assert.equal(http.length,0);
  reviewSupported=true;ambiguous=true;await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/uncertain.zip'});assert(session.dmhPending.uncertain);assert.equal(badges.at(-1),'!');const uncertainCount=native.length;
  local.bridgeMode='legacy';await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/uncertain.zip'});assert.equal(native.length,uncertainCount);assert.equal(http.length,0,'no fallback after ambiguous review');
  await vm.runInContext('clearPending()',sandbox);ambiguous=false;local.autoOpen=true;
  await api.downloads.onCreated.emit({url:'https://example.com/fallback-auto.zip'});assert.equal(http.length,0,'legacy auto-open prohibited');
  await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/manual.zip'});assert.equal(http.length,2);assert(!session.dmhPending);assert.equal(JSON.parse(http.at(-1).body).links[0].url,'https://example.com/manual.zip');
  local.bridgeMode='native';missing=true;const preHttp=http.length;await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/missing.zip'});assert(session.dmhPending&&!session.dmhPending.uncertain);assert.equal(http.length,preHttp);missing=false;
  granted.delete('nativeMessaging');await api.permissions.onRemoved.emit({permissions:['nativeMessaging']});assert.equal(local.autoOpen,false);assert.equal(local.confirmedHandoff,false);assert.equal(local.bridgeMode,'native');
  granted.delete('downloads');await api.permissions.onRemoved.emit({permissions:['downloads']});assert.equal(local.watchDownloads,false);
  console.log('PASS',b,'user consent; native auto opt-in/public-only; cancellation; ambiguous lock; no automatic fallback; revocation');
 }
})().catch(e=>{console.error(e);process.exitCode=1;});
