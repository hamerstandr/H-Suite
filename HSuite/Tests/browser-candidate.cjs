'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const base=path.join(__dirname,'../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions');
function event(){const f=new Set();return {addListener:x=>f.add(x),removeListener:x=>f.delete(x),hasListener:x=>f.has(x),async emit(...args){await Promise.all([...f].map(x=>x(...args)));}}}
(async()=>{
 for(const b of ['Chrome','Edge','Firefox']){
 const local={},session={},granted=new Set(),tabs=[],badges=[],menus=[],calls=[];let reviewSupported=true,acceptReview=true;
 const storage=o=>({async get(k){return Object.fromEntries((Array.isArray(k)?k:[k]).map(x=>[x,o[x]]));},async set(v){Object.assign(o,v);},async remove(k){delete o[k];}});
 const api={runtime:{id:'qa-only',getURL:s=>'chrome-extension://qa-only/'+s,onInstalled:event(),onMessage:event()},storage:{local:storage(local),session:storage(session)},permissions:{contains:async p=>p.permissions.every(x=>granted.has(x)),onRemoved:event()},downloads:{onCreated:event()},action:{setBadgeText:async ({text})=>badges.push(text)},contextMenus:{removeAll:cb=>cb?cb():Promise.resolve(),create:x=>menus.push(x),onClicked:event()},tabs:{create:async x=>tabs.push(x)}};
 const context={console,URL,AbortController,setTimeout,clearTimeout,fetch:async(url,options)=>{
   calls.push({url,body:options.body});
   assert.equal(options.credentials,'omit');assert.equal(options.redirect,'error');
   if(url.endsWith('/status/'))return {ok:true,json:async()=>({status:'running',reviewDialog:reviewSupported,reviewBatch:reviewSupported})};
   assert.equal(url,'http://127.0.0.1:24680/add/');
   assert.equal(JSON.parse(options.body).type,'review');
   assert.equal(options.headers['X-DMH-Api-Token'],'fixture-secret');
   return {ok:true,json:async()=>({success:acceptReview,addedCount:acceptReview?JSON.parse(options.body).links.length:0})};
  },chrome:api};
 if(b==='Firefox')context.browser=api;
 const sandbox=vm.createContext(context);
 vm.runInContext(fs.readFileSync(path.join(base,b,'bridge.js'),'utf8'),sandbox);
 sandbox.importScripts=()=>{};
 vm.runInContext(fs.readFileSync(path.join(base,b,'background.js'),'utf8'),sandbox);
 await new Promise(resolve=>setImmediate(resolve));
 await api.runtime.onInstalled.emit();assert.equal(menus[0].id,'dmh-review-link');
 await api.downloads.onCreated.emit({url:'https://example.com/disabled.zip'});assert(!session.dmhPending);
 granted.add('downloads');local.watchDownloads=true;
 await vm.runInContext('loadWatch()',sandbox);
 await api.downloads.onCreated.emit({url:'https://example.com/private.zip',incognito:true});assert(!session.dmhPending);
 await api.downloads.onCreated.emit({url:'https://example.com/public.zip'});assert.equal(session.dmhPending.url,'https://example.com/public.zip');assert.equal(badges.at(-1),'1');
 const result=await vm.runInContext('getPending()',sandbox);assert.equal(result.source,'download');
 await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/review.zip'});
 assert.equal(session.dmhPending.source,'context');assert.equal(tabs.length,0,'no automatic browser intermediary even with no key');
 await vm.runInContext('clearPending()',sandbox);assert(!session.dmhPending);
 await api.downloads.onCreated.emit({url:'file:///private.txt'});assert(!session.dmhPending);
  assert.equal(calls.length,0);
 local.autoOpen=true;local.token='fixture-secret';
 await api.downloads.onCreated.emit({url:'https://example.com/private.zip?token=secret'});assert.equal(calls.length,0);
 await api.downloads.onCreated.emit({url:'https://localhost/private.zip'});assert.equal(calls.length,0);
 await api.downloads.onCreated.emit({url:'https://example.com/danger.zip',danger:'dangerous'});assert.equal(calls.length,0);
 await api.downloads.onCreated.emit({url:'https://example.com/incognito.zip',incognito:true});assert.equal(calls.length,0);
 reviewSupported=false;await api.downloads.onCreated.emit({url:'https://example.com/old-bridge.zip'});assert.equal(calls.length,1);assert(session.dmhPending);
 reviewSupported=true;await api.downloads.onCreated.emit({url:'https://example.com/next.zip'});assert.equal(calls.length,3);assert.equal(JSON.parse(calls.at(-1).body).links[0].url,'https://example.com/next.zip');assert(!session.dmhPending);
 granted.delete('downloads');await api.permissions.onRemoved.emit({permissions:['downloads']});assert(!session.dmhPending);assert.equal(local.watchDownloads,false);assert.equal(local.autoOpen,false);
 // Explicit context single/group opens the native windows even with auto detection off.
 const fallbackCount=tabs.length;const previousCalls=calls.length;
 await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/single.zip'},{id:42});
 assert.equal(calls.length,previousCalls+2);assert.equal(tabs.length,fallbackCount);assert(!session.dmhPending);
 await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-selection',selectionText:'https://example.com/a.zip https://example.com/b.zip'},{id:42});
 assert.equal(JSON.parse(calls.at(-1).body).links.length,2);
 assert.equal(tabs.length,fallbackCount);assert(!session.dmhPending);
 acceptReview=false;
 await api.contextMenus.onClicked.emit({menuItemId:'dmh-review-link',linkUrl:'https://example.com/cancel.zip'},{id:42});
 assert.equal(tabs.length,fallbackCount);assert(!session.dmhPending,'native cancel must not open browser intermediary');
 console.log('PASS candidate lifecycle, permission gating, explicit context / opt-in automatic native review / sensitive URL fallback',b);
 }
})().catch(e=>{console.error(e);process.exitCode=1;});
