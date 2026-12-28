'use strict';
const api=typeof browser!=='undefined'?browser:chrome;
const $=id=>document.getElementById(id);
const show=text=>{$('status').textContent=text;};
let candidate=null;
async function run(action){const buttons=[...document.querySelectorAll('button')];buttons.forEach(b=>b.disabled=true);try{await action();}catch(e){show('ناموفق: '+e.message);}finally{buttons.forEach(b=>b.disabled=false);}}
async function render(){
 const {candidate:item}=await api.runtime.sendMessage({type:'candidate'});candidate=item||null;
 $('candidate').hidden=!candidate;
 if(candidate){$('candidate-url').textContent=candidate.url;$('candidate-note').textContent=candidate.source==='download'?'مرورگر دانلودی را آغاز کرده است؛ در صورت تمایل آن را جداگانه به برنامه بفرستید. دانلود مرورگر لغو نمی‌شود.':'پیوند انتخاب‌شده برای بررسی؛ هنوز ارسال نشده است.';}
 const state=await api.storage.local.get(['watchDownloads','autoOpen']);
 $('watch').checked=state.watchDownloads===true&&await api.permissions.contains({permissions:['downloads']});
 $('auto-open').checked=state.autoOpen===true&&$('watch').checked; $('auto-open').disabled=!$('watch').checked; $('selection').checked=await api.permissions.contains({permissions:['activeTab','scripting']});
}
$('save').onclick=()=>run(async()=>{const token=$('token').value.trim();if(!token)throw new Error('کلید خالی است');await api.storage.local.set({token});$('token').value='';show('کلید فقط در حافظهٔ افزونه ذخیره شد.');});
$('forget').onclick=()=>run(async()=>{await api.storage.local.remove('token');show('کلید حذف شد.');});
$('check').onclick=()=>run(async()=>{const {token}=await api.storage.local.get('token');await request('status',token);show('متصل به مدیر دانلود حامد');});
$('send').onclick=()=>run(async()=>{const urls=cleanLinks($('urls').value.split(/\r?\n/));if(!urls.length)throw new Error('پیوند معتبر وارد کنید');if(!confirm('ارسال '+urls.length+' پیوند به مدیر دانلود حامد؟ فقط پیوندها ارسال می‌شوند.'))return;const {token}=await api.storage.local.get('token');const result=await request('add',token,urls);show('پذیرفته شد: '+result.addedCount+' دانلود');});
$('use-candidate').onclick=()=>run(async()=>{if(!candidate)return;const urls=cleanLinks([...$('urls').value.split(/\r?\n/),candidate.url]);$('urls').value=urls.join('\n');await api.runtime.sendMessage({type:'clear'});await render();show('پیوند برای بررسی اضافه شد؛ ارسال هنوز انجام نشده است.');});
$('dismiss').onclick=()=>run(async()=>{await api.runtime.sendMessage({type:'clear'});await render();show('پیشنهاد حذف شد.');});
$('watch').onchange=async()=>{
 const enable=$('watch').checked;
 try{const granted=enable?await api.permissions.request({permissions:['downloads']}):false;
  if(!enable)await api.permissions.remove({permissions:['downloads']});
  await api.storage.local.set(granted?{watchDownloads:true}:{watchDownloads:false,autoOpen:false});
  await api.runtime.sendMessage({type:'watch'});
  if(!granted)await api.runtime.sendMessage({type:'clear'});
  show(granted?'پیشنهاد خودکار فعال شد؛ هیچ پیوندی خودکار ارسال یا لغو نمی‌شود.':'پیشنهاد خودکار خاموش است.');
 }catch(e){show('ناموفق: '+e.message);}await render();
};
$('auto-open').onchange=async()=>{
 const enable=$('auto-open').checked&&await api.permissions.contains({permissions:['downloads']});
 await api.storage.local.set({autoOpen:enable});
 show(enable?'پنجرهٔ دانلود برای لینک‌های عمومی به‌صورت خودکار باز می‌شود.':'باز شدن خودکار خاموش شد.');
 await render();
};
$('selection').onchange=async()=>{
 try{const enable=$('selection').checked; const granted=enable?await api.permissions.request({permissions:['activeTab','scripting']}):false;
  if(!enable)await api.permissions.remove({permissions:['activeTab','scripting']});
  show(granted?'دسترسی انتخاب پیوند فعال شد؛ افزونه را در زبانهٔ مورد نظر دوباره باز کنید.':'دسترسی انتخاب پیوند غیرفعال است.');
 }catch(e){show('ناموفق: '+e.message);}await render();
};
$('collect').onclick=()=>run(async()=>{
 if(!await api.permissions.contains({permissions:['activeTab','scripting']}))throw new Error('ابتدا دسترسی انتخاب پیوند را فعال کنید');
 const [tab]=await api.tabs.query({active:true,currentWindow:true});if(!tab?.id||tab.incognito)throw new Error('زبانهٔ معتبر پیدا نشد');
 const [{result}]=await api.scripting.executeScript({target:{tabId:tab.id},func:()=>{
   const selection=window.getSelection();if(!selection||selection.isCollapsed)return [];
   const result=new Set();for(const a of document.querySelectorAll('a[href]')){
    for(let i=0;i<selection.rangeCount;i++){if(selection.getRangeAt(i).intersectsNode(a)){result.add(a.href);break;}}
    if(result.size>=50)break;
   }return [...result];
 }});
 const urls=cleanLinks([...$('urls').value.split(/\r?\n/),...(result||[])]);
 $('urls').value=urls.join('\n');show(result?.length?'پیوندهای انتخابی آمادهٔ بررسی هستند؛ هنوز ارسال نشده‌اند.':'ابتدا متن یا پیوندهای صفحه را انتخاب کنید.');
});
render().catch(e=>show('ناموفق: '+e.message));
