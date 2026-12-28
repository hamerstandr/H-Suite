'use strict';
const api=typeof browser!=='undefined'?browser:chrome;
const $=id=>document.getElementById(id);
const show=text=>{$('status').textContent=text;};
async function run(action){for(const id of ['save','check','send'])$(id).disabled=true;try{await action();}catch(e){show('ناموفق: '+e.message);}finally{for(const id of ['save','check','send'])$(id).disabled=false;}}
$('save').onclick=()=>run(async()=>{const token=$('token').value.trim();if(!token)throw new Error('کلید خالی است');await api.storage.local.set({token});$('token').value='';show('کلید ذخیره شد؛ بررسی اتصال را بزنید.');});
$('check').onclick=()=>run(async()=>{const {token}=await api.storage.local.get('token');await request('status',token);show('متصل به H Suite');});
$('send').onclick=()=>run(async()=>{const {token}=await api.storage.local.get('token');const result=await request('add',token,$('urls').value.split(/\r?\n/));show('تأیید شد: '+result.addedCount+' دانلود');});
