'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const base=path.join(__dirname,'../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions');
function event(){const f=new Set();return {addListener:x=>f.add(x),removeListener:x=>f.delete(x),hasListener:x=>f.has(x),async emit(...args){await Promise.all([...f].map(x=>x(...args)));}}}
(async()=>{
 for(const b of ['Chrome','Edge','Firefox']){
 const local={},session={},granted=new Set(),tabs=[],badges=[],menus=[];
 const storage=o=>({async get(k){return {[k]:o[k]};},async set(v){Object.assign(o,v);},async remove(k){delete o[k];}});
 const api={runtime:{id:'qa-only',getURL:s=>'chrome-extension://qa-only/'+s,onInstalled:event(),onMessage:event()},storage:{local:storage(local),session:storage(session)},permissions:{contains:async p=>p.permissions.every(x=>granted.has(x)),onRemoved:event()},downloads:{onCreated:event()},action:{setBadgeText:async ({text})=>badges.push(text)},contextMenus:{removeAll:cb=>cb?cb():Promise.resolve(),create:x=>menus.push(x),onClicked:event()},tabs:{create:async x=>tabs.push(x)}};
 const context={console,URL,AbortController,setTimeout,clearTimeout,fetch:()=>{throw Error('background may not send')},chrome:api};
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
 assert.equal(session.dmhPending.source,'context');assert.equal(tabs.at(-1).url,'chrome-extension://qa-only/panel.html');
 await vm.runInContext('clearPending()',sandbox);assert(!session.dmhPending);
 await api.downloads.onCreated.emit({url:'file:///private.txt'});assert(!session.dmhPending);
 await api.downloads.onCreated.emit({url:'https://example.com/next.zip'});
 granted.delete('downloads');await api.permissions.onRemoved.emit({permissions:['downloads']});assert(!session.dmhPending);assert.equal(local.watchDownloads,false);
 console.log('PASS candidate lifecycle, permission gating, explicit context review/no background fetch',b);
 }
})().catch(e=>{console.error(e);process.exitCode=1;});
