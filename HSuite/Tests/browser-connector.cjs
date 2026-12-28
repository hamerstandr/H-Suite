'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const base=path.join(__dirname,'../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions');
(async()=>{
 for(const b of ['Chrome','Edge','Firefox']){
  const dir=path.join(base,b),m=JSON.parse(fs.readFileSync(path.join(dir,'manifest.json')));
  assert.deepEqual(m.permissions,['storage','contextMenus']);assert.deepEqual(m.optional_permissions,['downloads','activeTab','scripting','nativeMessaging']);
  assert.equal(m.incognito,'not_allowed');assert.equal(m.version,'3.3.0');assert(m.name.startsWith('DownloadManagerH'));
  assert.deepEqual(m.host_permissions,['http://127.0.0.1:24680/*']);assert(!m.content_scripts&&!m.web_accessible_resources);
  const background=fs.readFileSync(path.join(dir,'background.js'),'utf8');assert(background.includes('autoReviewUrl')&&background.includes('downloads.cancel(item.id)')&&!background.includes('downloads.erase')&&!background.includes('downloads.removeFile')&&!background.includes('downloads.pause')&&!background.includes('tabs.create'));
  const panel=fs.readFileSync(path.join(dir,'panel.js'),'utf8');assert(panel.includes("permissions.request({permissions:['nativeMessaging']})")&&panel.includes("bridgeMode:'legacy'")&&panel.includes('candidate.uncertain'));
  const html=fs.readFileSync(path.join(dir,'panel.html'),'utf8');assert(html.includes('id="connect-native"')&&html.includes('id="use-legacy"')&&html.includes('src="bridge.js"'));
  const {cleanLinks,request,nativeRequest,NATIVE_HOST}=require(path.join(dir,'bridge.js'));
  assert.equal(NATIVE_HOST,'ir.hamed.downloadmanager');assert.deepEqual(cleanLinks(['https://example.com/a','https://example.com/a','file:///c:/test','http://name:password@example.com/']),['https://example.com/a']);assert.equal(cleanLinks(Array.from({length:60},(_,i)=>'https://example.com/'+i)).length,50);
  let granted=false,calls=[],response={status:'running',reviewDialog:true,reviewBatch:true};
  const api={permissions:{contains:async()=>granted},runtime:{sendNativeMessage(host,payload,cb){calls.push({host,payload});if(cb)cb(response);else return Promise.resolve(response);}}};
  await assert.rejects(nativeRequest(api,'status',[],b==='Firefox'),e=>e.code==='permission');assert.equal(calls.length,0);
  granted=true;assert.equal((await nativeRequest(api,'status',[],b==='Firefox')).status,'running');
  assert.deepEqual(calls.at(-1),{host:NATIVE_HOST,payload:{version:1,action:'status',urls:[]}});
  response={status:'ready',reviewDialog:true,reviewBatch:true,transport:'native',version:1};assert.equal((await nativeRequest(api,'status',[],b==='Firefox')).status,'ready');
  response={success:true,addedCount:2,cancelled:false};
  assert.equal((await nativeRequest(api,'review',['https://example.com/a','https://example.com/a','https://example.com/b','file:///x'],b==='Firefox')).addedCount,2);
  assert.deepEqual(calls.at(-1).payload,{version:1,action:'review',urls:['https://example.com/a','https://example.com/b']});
  assert.equal('token' in calls.at(-1).payload,false);
  response={cancelled:true,addedCount:0};assert.equal((await nativeRequest(api,'review',['https://example.com/a'],b==='Firefox')).cancelled,true);
  response={error:'server rejected'};await assert.rejects(nativeRequest(api,'review',['https://example.com/a'],b==='Firefox'),e=>e.code==='host-rejected');
  response={success:true,addedCount:5};await assert.rejects(nativeRequest(api,'review',['https://example.com/a'],b==='Firefox'),e=>e.code==='bad-response');
  const previous=calls.length;await assert.rejects(nativeRequest(api,'review',['file:///x'],b==='Firefox'));assert.equal(calls.length,previous);
  api.runtime.sendNativeMessage=(host,payload,cb)=>{if(cb){api.runtime.lastError={message:'Specified native messaging host not found.'};cb();delete api.runtime.lastError;}else return Promise.reject(Error('Specified native messaging host not found.'));};
  await assert.rejects(nativeRequest(api,'status',[],b==='Firefox'),e=>e.code==='not-registered');
  let http=0;global.fetch=async(url,options)=>{http++;assert.equal(url,'http://127.0.0.1:24680/add/');assert.equal(options.headers['X-DMH-Api-Token'],'fixture-secret');assert.equal(options.credentials,'omit');assert.equal(options.redirect,'error');assert.deepEqual(JSON.parse(options.body),{links:[{url:'https://example.com/a'}],type:'review',extensionVersion:'3.3.0'});return{ok:true,json:async()=>({success:true,addedCount:1})};};
  assert.equal((await request('add','fixture-secret',['https://example.com/a'],true)).addedCount,1);await assert.rejects(request('add','',['https://example.com/a'],true));assert.equal(http,1);
  console.log('PASS',b,'least permissions; native status/review/cancel/missing-host; exact data; explicit local review');
 }
})().catch(e=>{console.error(e);process.exitCode=1;});
