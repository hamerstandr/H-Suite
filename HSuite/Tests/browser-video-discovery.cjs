'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const base=path.join(__dirname,'../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions');
const direct='https://example.com/media/creator.mp4';
const json=value=>JSON.parse(JSON.stringify(value));
function element({href,hidden=false,offscreen=false,opacity=1}={}){
 const e={href,closest(){return hidden?{}:null;},getBoundingClientRect(){return offscreen?{left:900,right:950,top:0,bottom:40,width:50,height:40}:{left:0,right:60,top:0,bottom:40,width:60,height:40}},style:{display:'inline',visibility:'visible',opacity:String(opacity)}};
 for(const field of ['src','currentSrc','srcObject','poster'])Object.defineProperty(e,field,{get(){throw Error('player source was read');}});
 return e;
}
(async()=>{
 for(const browser of ['Chrome','Edge','Firefox']){
  const dir=path.join(base,browser),script=fs.readFileSync(path.join(dir,'video-discovery.js'),'utf8'),manifest=JSON.parse(fs.readFileSync(path.join(dir,'manifest.json')));
  assert.deepEqual(manifest.permissions,['storage','contextMenus']);assert.deepEqual(manifest.optional_permissions,['downloads','activeTab','scripting','nativeMessaging']);assert.deepEqual(manifest.host_permissions,['http://127.0.0.1:24680/*']);assert(!manifest.content_scripts);
  const {classifyYouTubeUrl,directVideoLinks}=require(path.join(dir,'video-discovery.js'));
  for(const u of ['https://youtube.com/watch?v=abc','https://m.youtube.com/watch?v=abc','https://youtu.be/abc','https://www.youtube-nocookie.com/embed/abc','https://a.googlevideo.com/videoplayback','https://i.ytimg.com/abc','https://youtubei.googleapis.com/path'])assert(classifyYouTubeUrl(u));
  for(const u of ['https://youtube.com.example.org/watch','https://notyoutube.com/','file:///youtube.com'])assert(!classifyYouTubeUrl(u));
  const invalid=['https://example.com/video.mp4?token=secret','https://example.com/video.mp4#part','https://user:pass@example.com/clip.mp4','https://other.example.com/clip.mp4','https://example.com/a.m3u8','https://example.com/a.mpd','blob:https://example.com/id','https://example.com/music.mp3','https://example.com/foo%2Fclip.mp4','https://example.com/con.mp4','https://example.com/bad%00.mp4','https://example.com/data.html','https://example.com:8080/clip.mp4'];
  assert.deepEqual(directVideoLinks([direct,...invalid,direct],'https://example.com'),[direct]);
  for(const origin of ['http://example.com','https://127.0.0.1','https://localhost','https://test.local','https://youtube.com','https://test.internal','https://example.com:8080'])assert.deepEqual(directVideoLinks([origin+'/sample.mp4'],origin),[]);
  let page='https://www.youtube.com/watch?v=private-id',queries=[];
  const media=[element(),element({hidden:true}),element({offscreen:true}),element({opacity:0})];
  const ordinaryDoc={querySelectorAll(sel){queries.push(sel);assert(['video','audio[controls]','a[download][href]'].includes(sel));return sel==='video'?media:sel==='audio[controls]'?[element()]:[element({href:direct}),element({href:direct}),element({href:'https://example.com/hidden.mp4',hidden:true}),...invalid.map(href=>element({href}))];}};
  const sandbox=vm.createContext({URL,location:{href:page},innerWidth:600,innerHeight:500,getComputedStyle:e=>e.style,document:ordinaryDoc,fetch:()=>{throw Error('network fetch forbidden');}});
  vm.runInContext(script,sandbox);
  const yt=json(vm.runInContext('inspectVisibleMedia()',sandbox));assert.equal(yt.provider,'youtube');assert.equal(yt.kind,'watch');assert.deepEqual(yt.links,[]);assert.deepEqual(queries,[],'no DOM scan on YouTube');assert(!JSON.stringify(yt).includes('private-id'));
  sandbox.location.href='https://example.com/page';const ordinary=json(vm.runInContext('inspectVisibleMedia()',sandbox));assert.equal(ordinary.videos,1);assert.equal(ordinary.audios,1);assert.deepEqual(directVideoLinks(ordinary.links,ordinary.origin),[direct]);assert(!ordinary.links.includes('https://example.com/hidden.mp4'));
  const html=fs.readFileSync(path.join(dir,'panel.html'),'utf8'),ids=[...html.matchAll(/id="([^"]+)"/g)].map(m=>m[1]);
  const els=Object.fromEntries(ids.map(id=>[id,{id,value:'',checked:false,hidden:false,disabled:false,textContent:''}]));
  const buttons=[...html.matchAll(/<button[^>]+id="([^"]+)"/g)].map(m=>els[m[1]]);
  assert(html.includes('src="video-discovery.js"'));for(const official of ['https://studio.youtube.com/','https://takeout.google.com/','https://www.youtube.com/premium','https://support.google.com/youtube/answer/56100/'])assert(html.includes(`href="${official}" target="_blank" rel="noopener noreferrer"`));assert(/<textarea id="video-links"[^>]*readonly/.test(html));
  let granted=false,tab={id:1,url:'https://example.com/page',incognito:false},inject=0,reply=ordinary;const messages=[],storage=[];
  const api={permissions:{contains:async p=>granted&&p.permissions.every(x=>['activeTab','scripting'].includes(x)),request(){throw Error('scan must not request new permissions');}},storage:{local:{get:async()=>({}),set:async value=>storage.push(value)}},runtime:{async sendMessage(m){messages.push(m.type);assert.equal(m.type,'candidate','scan never opens native review');return{candidate:null};}},tabs:{async query(){return[tab];}},scripting:{async executeScript(args){inject++;assert.equal(args.target.tabId,1);assert(!args.target.allFrames);assert.equal(args.func.name,'inspectVisibleMedia');return[{result:reply}];}}};
  const ctx=vm.createContext({URL,console,chrome:api,document:{getElementById:id=>els[id],querySelectorAll:s=>s==='button'?buttons:[]},setTimeout,clearTimeout,fetch(){throw Error('network fetch forbidden');}});if(browser==='Firefox')ctx.browser=api;
  vm.runInContext(fs.readFileSync(path.join(dir,'bridge.js'),'utf8'),ctx);vm.runInContext(script,ctx);vm.runInContext(fs.readFileSync(path.join(dir,'panel.js'),'utf8'),ctx);await new Promise(r=>setImmediate(r));assert.equal(inject,0);
  await els['detect-video'].onclick();assert.equal(inject,0);assert(els.status.textContent.includes('دسترسی انتخابی'));
  granted=true;await els['detect-video'].onclick();assert.equal(inject,1);assert(!els['video-direct'].hidden);assert.equal(els['video-links'].value,direct);assert(els['video-official'].hidden);
  tab={id:1,url:'https://www.youtube.com/watch?v=secret',incognito:false};await els['detect-video'].onclick();assert.equal(inject,1,'known YouTube URL does not inject');assert(!els['video-official'].hidden);assert(els['video-direct'].hidden);assert.equal(els['video-links'].value,'');
  tab={id:1,incognito:false};reply=yt;await els['detect-video'].onclick();assert.equal(inject,2);assert(!els['video-official'].hidden);
  tab={id:1,url:'https://example.com/page',incognito:true};await els['detect-video'].onclick();assert.equal(inject,2);assert(els['video-official'].hidden);
  tab={id:1,url:'chrome://settings/',incognito:false};await els['detect-video'].onclick();assert.equal(inject,2);
  tab={id:1,url:'https://example.com/page',incognito:false};reply={...ordinary,origin:'https://changed.example.com'};await els['detect-video'].onclick();assert.equal(inject,3);assert(els['video-direct'].hidden);assert(els.status.textContent.includes('تغییر'));
  assert.equal(storage.length,0);assert(messages.every(x=>x==='candidate'));console.log('PASS',browser,'explicit top-tab scan; no media/source access, no YouTube injection, no storage/queue/fetch, direct URLs validated, stale/private/block states');
 }
})().catch(error=>{console.error(error);process.exitCode=1;});
