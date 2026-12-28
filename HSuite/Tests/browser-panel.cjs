'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const base=path.join(__dirname,'../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions');
(async()=>{
 for(const b of ['Chrome','Edge','Firefox']){
  const dir=path.join(base,b),ids=[...fs.readFileSync(path.join(dir,'panel.html'),'utf8').matchAll(/id="([^"]+)"/g)].map(m=>m[1]);const els=Object.fromEntries(ids.map(id=>[id,{id,value:'',checked:false,hidden:false,disabled:false,textContent:''}]));
  const buttonIds=[...fs.readFileSync(path.join(dir,'panel.html'),'utf8').matchAll(/<button[^>]+id="([^"]+)"/g)].map(m=>m[1]);const buttons=buttonIds.map(id=>els[id]);
  const local={token:'old-key'},granted=new Set(),messages=[],permissionRequests=[];let permissionGrant=false,candidate=null,confirmDecision=false,connectionOk=true,openOk=true,ready=false;
  const api={permissions:{contains:async p=>p.permissions.every(x=>granted.has(x)),async request(p){permissionRequests.push([...p.permissions]);if(permissionGrant)p.permissions.forEach(x=>granted.add(x));return permissionGrant;},async remove(p){p.permissions.forEach(x=>granted.delete(x));return true;}},storage:{local:{async get(k){return Object.fromEntries((Array.isArray(k)?k:[k]).map(x=>[x,local[x]]));},async set(v){Object.assign(local,v);},async remove(k){delete local[k];}}},runtime:{async sendMessage(m){messages.push(JSON.parse(JSON.stringify(m)));if(m.type==='candidate')return{candidate};if(m.type==='connection')return connectionOk?{ok:true,mode:local.bridgeMode||'native',status:ready?'ready':'running',reviewDialog:true,reviewBatch:true}:{ok:false,error:'رابط بومی ثبت نشده است.'};if(m.type==='clear'){candidate=null;return{ok:true};}if(m.type==='watch')return{ok:true};if(m.type==='open'){if(!openOk){candidate={urls:m.urls,uncertain:true};return{ok:false,error:'نتیجهٔ درخواست نامشخص است.'};}candidate=null;return{ok:true,addedCount:m.urls.length};}throw Error('unexpected message');}},tabs:{async query(){return[{id:1,incognito:false}];}},scripting:{async executeScript(){return[{result:['https://example.com/a','https://example.com/a','file:///x','https://example.com/b']}];}}};
  const context={console,URL,AbortController,setTimeout,clearTimeout,chrome:api,document:{getElementById:id=>els[id],querySelectorAll:s=>s==='button'?buttons:[]},confirm:()=>confirmDecision,fetch:()=>{throw Error('panel must use background transport');}};
  if(b==='Firefox')context.browser=api;
  const sandbox=vm.createContext(context);vm.runInContext(fs.readFileSync(path.join(dir,'bridge.js'),'utf8'),sandbox);vm.runInContext(fs.readFileSync(path.join(dir,'panel.js'),'utf8'),sandbox);await new Promise(r=>setImmediate(r));
  assert.equal(permissionRequests.length,0);assert.equal(messages.filter(x=>x.type==='connection').length,0);assert(els['connection-mode'].textContent.includes('بومی'));
  await els['connect-native'].onclick();assert.deepEqual(permissionRequests,[['nativeMessaging']]);assert.equal(local.bridgeMode,'native');assert.equal(messages.filter(x=>x.type==='connection').length,0);assert(els.status.textContent.includes('مجوز'));
  permissionGrant=true;await els['connect-native'].onclick();assert(granted.has('nativeMessaging'));assert.equal(messages.filter(x=>x.type==='connection').length,1);assert(els.status.textContent.includes('متصل'));ready=true;await els.check.onclick();assert(els.status.textContent.includes('بسته است'));assert(!els.status.textContent.includes('متصل'));ready=false;
  await els['use-legacy'].onclick();assert.equal(local.bridgeMode,'legacy');assert.equal(local.autoOpen,false);assert.equal(els['auto-open'].disabled,true);
  await els.check.onclick();assert.equal(messages.filter(x=>x.type==='connection').length,3);
  connectionOk=false;await els.check.onclick();assert(els.status.textContent.includes('ثبت نشده'));connectionOk=true;
  openOk=false;els.urls.value='https://example.com/a\nhttps://example.com/a';await els.send.onclick();assert.equal(els['use-candidate'].disabled,true);assert.equal(messages.at(-2)?.type,'open');assert.deepEqual(Array.from(candidate.urls),['https://example.com/a']);
  await els.dismiss.onclick();assert(candidate);confirmDecision=true;await els.dismiss.onclick();assert.equal(candidate,null);
  openOk=true;els.urls.value='https://example.com/a\nhttps://example.com/b';await els.send.onclick();assert.equal(els.urls.value,'');assert(els.status.textContent.includes('۲')||els.status.textContent.includes('2'));
  await els['connect-native'].onclick();assert.equal(local.bridgeMode,'native');els.watch.checked=true;await els.watch.onchange();assert(granted.has('downloads'));els['auto-open'].checked=true;await els['auto-open'].onchange();assert.equal(local.autoOpen,true);
  els.selection.checked=true;await els.selection.onchange();await els.collect.onclick();const collected=messages.filter(x=>x.type==='open').at(-1);assert.deepEqual(collected.urls,['https://example.com/a','https://example.com/b']);
  await els['disconnect-native'].onclick();assert(!granted.has('nativeMessaging'));assert.equal(local.autoOpen,false);
  console.log('PASS',b,'panel consent, native/legacy choice, status/error, uncertain dismiss, selection and revocation');
 }
})().catch(e=>{console.error(e);process.exitCode=1;});
