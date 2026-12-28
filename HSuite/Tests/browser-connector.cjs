'use strict';
const assert=require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path');
const base=path.join(__dirname,'../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions');
(async()=>{
 for(const b of ['Chrome','Edge','Firefox']){
  const dir=path.join(base,b),m=JSON.parse(fs.readFileSync(path.join(dir,'manifest.json')));
  assert.deepEqual(m.permissions,['storage','contextMenus']);
  assert.deepEqual(m.optional_permissions,['downloads','activeTab','scripting']);
  assert.equal(m.incognito,'not_allowed');
  assert.equal(m.version,'3.2.2');
  assert(m.name.startsWith('DownloadManagerH'));
  const background=fs.readFileSync(path.join(dir,'background.js'),'utf8');
  assert(background.includes('autoReviewUrl')&&!background.includes('downloads.cancel')&&!background.includes('tabs.create')&&background.includes('setPending')&&background.includes('incognito'));
  assert(fs.readFileSync(path.join(dir,'panel.js'),'utf8').includes("type:'open'"));
  assert.deepEqual(m.host_permissions,['http://127.0.0.1:24680/*']);
  assert(!m.content_scripts && !m.web_accessible_resources);
  const {cleanLinks,request}=require(path.join(dir,'bridge.js'));
  assert.deepEqual(cleanLinks(['https://example.com/a','https://example.com/a','file:///c:/test','http://name:password@example.com/']),['https://example.com/a']);
  assert.equal(cleanLinks(Array.from({length:60},(_,i)=>'https://example.com/'+i)).length,50);
  let calls=0;
  global.fetch=async (url,options)=>{
   calls++;assert.equal(url,'http://127.0.0.1:24680/add/');
   assert.equal(options.headers['X-DMH-Api-Token'],'fixture-secret');
   assert.equal(options.credentials,'omit');assert.equal(options.redirect,'error');
   assert.deepEqual(JSON.parse(options.body).links,[{url:'https://example.com/a'}]);
   return {ok:true,json:async()=>({success:true,addedCount:1})};
  };
  assert.equal((await request('add','fixture-secret',['https://example.com/a'])).addedCount,1);
  await assert.rejects(request('add','',['https://example.com/a']));
  await assert.rejects(request('add','fixture-secret',['file:///a']));
  assert.equal(calls,1);
  global.fetch=async()=>({ok:true,json:async()=>({success:false,addedCount:0})});
  await assert.rejects(request('add','fixture-secret',['https://example.com/a']));
  assert.equal((await request('add','fixture-secret',['https://example.com/a'],true)).addedCount,0);
  global.fetch=async()=>({ok:false,status:401});
  await assert.rejects(request('status','fixture-secret'),/401/);
  global.fetch=async()=>({ok:true,json:async()=>({status:'running'})});
  assert.equal((await request('status','fixture-secret')).status,'running');
  console.log('PASS',b,'manifest permissions, dedup/limit, auth, payload, rejected queue and status');
 }
})().catch(e=>{console.error(e);process.exitCode=1;});
