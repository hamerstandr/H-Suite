package ir.hsuite.companion;
import java.io.*;
import java.nio.charset.StandardCharsets;
import javax.net.ssl.*;
import org.json.*;
final class Session {
 static final int LIMIT=268435456;
 final Pairing pairing;
 private String nearbyNonce;
 private boolean shareDeviceIdentity;
 String comparison(boolean shareIdentity) throws java.security.GeneralSecurityException {
   if(pairing.code!=null||pairing.trusted)return null;
   shareDeviceIdentity=shareIdentity;
   byte[] bytes=new byte[24];
   new java.security.SecureRandom().nextBytes(bytes);
   nearbyNonce=Pairing.hex(bytes);
   return Pairing.comparison(pairing.pin,nearbyNonce);
 }
 private final java.util.function.LongSupplier elapsedNanos;
 private final long createdNanos;
 private volatile long trustedUntil=Long.MAX_VALUE;
 long remainingAudioMillis(){long now=elapsedNanos.getAsLong(); return Math.min(PlaybackPolicy.remainingMillis(createdNanos,now),trustedUntil==Long.MAX_VALUE?Long.MAX_VALUE:Math.max(0,(trustedUntil-now)/1_000_000L));}
 void cancelActiveRequest(){HttpsURLConnection c=active;if(c!=null){Thread cancellation=new Thread(c::disconnect,"H-Suite-disconnect");cancellation.setDaemon(true);cancellation.start();}}
 private volatile String cookie=null,mode=null;private volatile HttpsURLConnection active;private volatile boolean closed,remoteFiles,remoteDownloads,downloadCenter,remoteClipboard,phoneDownloads,phoneClipboard,trustedFiles,dropUpload,dropSelected;
 interface Progress {void update(long bytes,long total);}
 Session(Pairing p){this(p,System::nanoTime);}
 Session(Pairing p,java.util.function.LongSupplier clock){pairing=p;elapsedNanos=clock;createdNanos=clock.getAsLong();}
 void close(){closed=true;cookie=null;HttpsURLConnection c=active;if(c!=null){Thread cancellation=new Thread(c::disconnect,"H-Suite-disconnect");cancellation.setDaemon(true);cancellation.start();}}
 private HttpsURLConnection request(String path,byte[] body,InputStream upload,long length)throws Exception{return request(path,body,upload,length,null);}
 private HttpsURLConnection request(String path,byte[] body,InputStream upload,long length,Runnable awaiting)throws Exception{return request(path,body,upload,length,awaiting,null,null);}
 private HttpsURLConnection request(String path,byte[] body,InputStream upload,long length,Runnable awaiting,String name,Progress progress)throws Exception{
   if(closed)throw new IOException("Session closed");HttpsURLConnection c=pairing.connect(path);active=c;
   if(closed){c.disconnect();throw new IOException("Session closed");}
   try {
     if(cookie!=null)c.setRequestProperty("Cookie",cookie);
     if(path.equals("/pair")){
       if(pairing.trusted){
         if(nearbyNonce==null)throw new IOException("Missing fresh challenge");
         c.setRequestProperty("X-HSuite-Trusted",nearbyNonce);
         DeviceIdentity.prove(pairing.pin,nearbyNonce).addHeaders(c);
       }else if(pairing.code!=null)c.setRequestProperty("X-Code",pairing.code);
       else if(nearbyNonce!=null){
         c.setRequestProperty("X-HSuite-Nearby",nearbyNonce);
         if(shareDeviceIdentity)DeviceIdentity.prove(pairing.pin,nearbyNonce).addHeaders(c);
       }
       else throw new IOException("Missing nearby confirmation");
     }
     if(body!=null||upload!=null){
       c.setRequestMethod("POST");c.setDoOutput(true);c.setRequestProperty("X-HSuite","1");
       long n=upload==null?body.length:length;if(n<0||n>LIMIT)throw new IOException("Invalid length");
       c.setFixedLengthStreamingMode(n);
       if(upload!=null&&name!=null)c.setRequestProperty("X-HSuite-File-Name",java.net.URLEncoder.encode(RemoteDownloadItem.safeName(name,"received.bin"),"UTF-8").replace("+","%20"));
       try(OutputStream out=c.getOutputStream()){if(upload==null)out.write(body);else copy(upload,out,n,true,progress,n);}
     }
     if(awaiting!=null)awaiting.run();
     int response=c.getResponseCode();if(response!=200)throw new ConnectionFailure.Refused(response);
     return c;
   } catch(Exception e){c.disconnect();throw e;}
 }
 JSONObject pair()throws Exception{return pair(null);}
 JSONObject pair(Runnable awaiting)throws Exception{
   if(pairing.trusted){
     HttpsURLConnection challenge=request("/trusted-challenge",null,null,0);
     try{nearbyNonce=text(challenge,256);if(!nearbyNonce.matches("[0-9A-F]{48}"))throw new IOException("Invalid challenge");}
     finally{challenge.disconnect();}
   }
   HttpsURLConnection c=request("/pair",new byte[0],null,0,awaiting);
   try{
     JSONObject info=new JSONObject(text(c,65536));
     String mode=info.getString("mode");
     if(!mode.matches("dashboard|drop|gallery|clipboard|remote"))throw new IOException("Unsupported mode");
     String set=c.getHeaderField("Set-Cookie");
     if(set==null)throw new IOException("Missing session");
     String[] parts=set.split(";");
     if(!parts[0].matches("h_"+mode+"=[0-9A-F]{48}"))throw new IOException("Invalid session cookie");
     boolean secure=false,http=false,strict=false;
     for(String part:parts){String field=part.trim().toLowerCase(java.util.Locale.ROOT);secure|=field.equals("secure");http|=field.equals("httponly");strict|=field.equals("samesite=strict");}
     if(!secure||!http||!strict)throw new IOException("Unsafe cookie");
     this.mode=mode;dropUpload=mode.equals("drop")&&info.optBoolean("uploadEnabled",true);dropSelected=mode.equals("drop")&&info.optBoolean("downloadSelectedEnabled",true);remoteFiles=mode.equals("remote")&&Boolean.TRUE.equals(info.opt("filesEnabled"));remoteDownloads=mode.equals("remote")&&Boolean.TRUE.equals(info.opt("downloadsEnabled"));downloadCenter=mode.equals("remote")&&Boolean.TRUE.equals(info.opt("downloadCenterEnabled"));remoteClipboard=mode.equals("clipboard")||mode.equals("remote")&&Boolean.TRUE.equals(info.opt("clipboardEnabled"));trustedFiles=DownloadApprovalMode.full(mode.equals("remote"),Boolean.TRUE.equals(info.opt("trustedFiles"))?"trusted-full":"granular",true,info.optString("trustedReconnect",""),pairing.observedKeyPin,info.optLong("trustedRemainingMillis",0));phoneClipboard=DownloadApprovalMode.full(remoteClipboard,info.optString("clipboardApprovalMode","granular"),true,info.optString("trustedReconnect",""),pairing.observedKeyPin,info.optLong("trustedRemainingMillis",0));phoneDownloads=DownloadApprovalMode.full(downloadCenter,info.optString("downloadApprovalMode","granular"),Boolean.TRUE.equals(info.opt("phoneDownloads")),info.optString("trustedReconnect",""),pairing.observedKeyPin,info.optLong("trustedRemainingMillis",0));
     if(info.optString("trustedReconnect","").equals(pairing.observedKeyPin)){
       long duration=info.optLong("trustedRemainingMillis",0);
       if(duration>0&&duration<=900000)trustedUntil=elapsedNanos.getAsLong()+duration*1_000_000L;
     }cookie=parts[0];return info;
   }finally{c.disconnect();}
 }
 boolean isClosed(){return closed;}
 // Probe is independent of the active transfer and never sends a command or renews a grant.
 SessionHealth.Result probe(){
   String credential=cookie;
   if(closed||remainingAudioMillis()<=0||credential==null)return SessionHealth.Result.ENDED;
   HttpsURLConnection c=null;
   try{
     c=pairing.connect("/session");c.setConnectTimeout(3500);c.setReadTimeout(3500);
     c.setRequestProperty("Cookie",credential);
     if(closed)return SessionHealth.Result.ENDED;
     return SessionHealth.http(c.getResponseCode());
   }catch(Exception e){
     return "security".equals(ConnectionFailure.classify(e))?SessionHealth.Result.SECURITY:SessionHealth.Result.UNREACHABLE;
   }finally{if(c!=null)c.disconnect();}
 }
 HttpsURLConnection openAudio(int track,long start,long end)throws Exception{
   String credential=cookie;
   if(closed||remainingAudioMillis()<=0||credential==null||!credential.matches("h_remote=[0-9A-F]{48}")||
      start<0||end<start||end-start>=AudioRange.CHUNK||end>=((long)LIMIT+AudioRange.CHUNK))throw new IOException("Audio session unavailable");
   HttpsURLConnection c=pairing.connect(track<0?"/audio":"/audio/"+track);c.setRequestMethod("GET");c.setRequestProperty("Cookie",credential);
   c.setRequestProperty("Range","bytes="+start+"-"+end);c.setRequestProperty("Accept-Encoding","identity");
   c.setReadTimeout(15000);
   if(closed){c.disconnect();throw new IOException("Session closed");}
   return c;
 }
 String get(String path)throws Exception{HttpsURLConnection c=request(path,null,null,0);try{return text(c,65536);}finally{c.disconnect();}}
 String post(String path,String content)throws Exception{HttpsURLConnection c=request(path,content.getBytes(StandardCharsets.UTF_8),null,0);try{return text(c,65536);}finally{c.disconnect();}}
 boolean canTrustedFiles(){return !closed&&trustedFiles&&remainingAudioMillis()>0;}
 boolean canUpload(){return !closed&&(dropUpload||remoteFiles||canTrustedFiles());}
 boolean canReadSelected(){return !closed&&(dropSelected||"gallery".equals(mode)||remoteFiles);}
 boolean canReadDownloads(){return !closed&&(remoteDownloads||downloadCenter);}
 boolean canPhoneManageClipboard(){return !closed&&phoneClipboard&&remainingAudioMillis()>0;}
 boolean canPhoneManageDownloads(){return !closed&&phoneDownloads&&remainingAudioMillis()>0;}
 boolean canManageDownloads(){return !closed&&downloadCenter;}
 boolean canClipboard(){return !closed&&remoteClipboard;}
 void enqueueDownload(String url)throws Exception{if(!canManageDownloads())throw new IOException("Download center unavailable");post("/download-center/enqueue",RemoteLink.direct(url));}
 void controlManaged(RemoteDownloadItem item,boolean pause)throws Exception{
   if(!canManageDownloads()||item==null||(pause?!item.canPause():!item.canResume()))throw new IOException("Action unavailable");
   post("/download-center/"+item.id+(pause?"/pause":"/resume"),"");
 }
 void renameManaged(RemoteDownloadItem item,String name)throws Exception{
   if(!canManageDownloads()||item==null||!item.canRename()||!RenameName.valid(item.name,name)||item.name.equalsIgnoreCase(name))throw new IOException("Action unavailable");
   post("/download-center/"+item.id+"/rename",name);
 }
 void removeManaged(RemoteDownloadItem item,boolean delete)throws Exception{
   if(!canManageDownloads()||item==null||(delete?!item.canDelete():!item.canRemove()))throw new IOException("Action unavailable");
   post("/download-center/"+item.id+(delete?"/delete":"/remove"),"");
 }
 ManagedStreamLease approveStream(RemoteDownloadItem item)throws Exception{
   if(!canManageDownloads()||item==null||!item.canStream())throw new IOException("Stream unavailable");
   return new ManagedStreamLease(item,post("/download-center/"+item.id+"/stream",""));
 }
 HttpsURLConnection openManagedStream(ManagedStreamLease lease,long start,long end)throws Exception {
   String credential=cookie;
   if(!canManageDownloads()||remainingAudioMillis()<=0||lease==null||credential==null||!credential.matches("h_remote=[0-9A-F]{48}")||
      start<0||end<start||end-start>=AudioRange.CHUNK||end>=((long)LIMIT+AudioRange.CHUNK))throw new IOException("Media session unavailable");
   HttpsURLConnection c=pairing.connect(lease.path());c.setRequestMethod("GET");c.setRequestProperty("Cookie",credential);
   c.setRequestProperty("Range","bytes="+start+"-"+end);c.setRequestProperty("Accept-Encoding","identity");c.setReadTimeout(15000);
   if(closed){c.disconnect();throw new IOException("Session closed");}return c;
 }
 void upload(InputStream in,long length)throws Exception{upload(in,length,null,null);}
 void upload(InputStream in,long length,String name,Progress progress)throws Exception{
   if(!canUpload()||length<=0||length>LIMIT)throw new IOException("Upload unavailable");
   HttpsURLConnection c=request(canTrustedFiles()?"/trusted-files/upload":"/upload",null,in,length,null,name,progress);c.disconnect();
 }
 String listDownloads()throws Exception{
   if(!canReadDownloads())throw new IOException("Download list unavailable");
   return get(downloadCenter?"/download-center":"/downloads");
 }
 private final java.util.concurrent.ConcurrentHashMap<Integer,Long> trustedFileSizes=new java.util.concurrent.ConcurrentHashMap<>();
 org.json.JSONArray listTrustedFiles()throws Exception{
   if(!canTrustedFiles())throw new IOException("Trusted exchange unavailable");
   org.json.JSONArray rows=new org.json.JSONArray(get("/trusted-files"));trustedFileSizes.clear();
   if(rows.length()>80)throw new IOException("Oversized file list");
   for(int i=0;i<rows.length();i++){
     org.json.JSONObject item=rows.getJSONObject(i);int id=item.getInt("id");long size=item.getLong("size");
     if(id<=0||size<=0||size>LIMIT||trustedFileSizes.putIfAbsent(id,size)!=null)throw new IOException("Invalid outbox response");
   }
   return rows;
 }
 void download(int id,OutputStream out)throws Exception{download(id,out,null);}
 void download(int id,OutputStream out,Progress progress)throws Exception{
   if(canTrustedFiles()){Long size=trustedFileSizes.get(id);if(size==null)throw new IOException("Refresh outbox");downloadPath("/trusted-files/"+id,size,out,progress);return;}
   if(!canReadSelected()||id<0)throw new IOException("Selected file unavailable");
   downloadPath("/file/"+id,-1,out,progress);
 }
 void downloadManaged(RemoteDownloadItem item,OutputStream out)throws Exception{downloadManaged(item,out,null);}
 void downloadManaged(RemoteDownloadItem item,OutputStream out,Progress progress)throws Exception{
   if(!canReadDownloads()||item==null||!item.canReceive())throw new IOException("Managed file unavailable");
   if(item.center&&!canManageDownloads())throw new IOException("Download center unavailable");
   downloadPath(item.center?"/download-center/"+item.id+"/file":"/download/"+item.id,item.size,out,progress);
 }
 private void downloadPath(String path,long expected,OutputStream out,Progress progress)throws Exception{
   HttpsURLConnection c=request(path,null,null,0);
   try(InputStream in=c.getInputStream()){
     long len=c.getContentLengthLong();
     if(len>LIMIT||(expected>=0&&len>=0&&len!=expected))throw new IOException("File size mismatch");
     long limit=expected>=0?expected:len>=0?len:LIMIT;
     copy(in,out,limit,expected>=0||len>=0,progress,expected>=0?expected:len);
   }finally{c.disconnect();}
 }
 static String text(HttpsURLConnection c,int limit)throws IOException{
   try(InputStream in=c.getInputStream();ByteArrayOutputStream out=new ByteArrayOutputStream()){copy(in,out,limit,false);return out.toString("UTF-8");}
 }
 static void copy(InputStream in,OutputStream out,long max,boolean exact)throws IOException{copy(in,out,max,exact,null,-1);}
 static void copy(InputStream in,OutputStream out,long max,boolean exact,Progress progress,long total)throws IOException{
   byte[] b=new byte[32768];long count=0,last=0;int n;
   while((n=in.read(b))!=-1){
     count+=n;if(count>max)throw new IOException("Transfer exceeds limit");out.write(b,0,n);
     long now=System.nanoTime();if(progress!=null&&(count==total||last==0||now-last>=125000000L)){progress.update(count,total);last=now;}
   }
   if(exact&&count!=max)throw new IOException("Incomplete transfer");
   if(progress!=null)progress.update(count,total>=0?total:count);
 }
}
