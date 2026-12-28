'use strict';
importScripts('bridge.js');
const api=typeof browser!=='undefined'?browser:chrome;
api.runtime.onInstalled.addListener(()=>{api.contextMenus.removeAll(()=>{api.contextMenus.create({id:'hsuite-send',title:'ارسال لینک به H Suite',contexts:['link']});});});
api.contextMenus.onClicked.addListener(async info=>{
 if(info.menuItemId!=='hsuite-send'||!info.linkUrl)return;
 try{const {token}=await api.storage.local.get('token');await request('add',token,[info.linkUrl]);await api.action.setBadgeText({text:'OK'});}catch{await api.action.setBadgeText({text:'!'});}
});
