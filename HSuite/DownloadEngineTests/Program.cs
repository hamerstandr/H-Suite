using System.IO;
using System.Net;
using System.Security.Cryptography;
using DownloadManagerH.Models;
using DownloadManagerH.Models.Logging;
// View-state contract: a filename search never modifies the queue; taskbar actions
// enable only on the explicit selected and resumable transfer.
var activeView = new DownloadItem { FileName="Archive-example.ZIP", Group="نمونه", Status=DownloadStatus.Downloading, TotalBytes=100, DownloadedBytes=50, CanResume=true };
var activeLarge = new DownloadItem { FileName="Second.bin", Status=DownloadStatus.Downloading, TotalBytes=300, DownloadedBytes=75, CanResume=false };
var pausedView = new DownloadItem { FileName="Frozen.txt", Status=DownloadStatus.Paused, TotalBytes=50, DownloadedBytes=25, CanResume=true };
var completedView = new DownloadItem { FileName="Done.txt", Status=DownloadStatus.Completed, TotalBytes=4000, DownloadedBytes=4000 };
if(!QueuePresentation.Matches(activeView,"active","archive") || !QueuePresentation.Matches(activeView,"all","نمونه") || QueuePresentation.Matches(activeView,"complete","") || QueuePresentation.Matches(completedView,"all","archive") || !QueuePresentation.Matches(pausedView,"paused","Frozen")) throw new Exception("queue view filters failed");
var states=new[]{activeView,activeLarge,pausedView,completedView};
var taskbar=QueuePresentation.Taskbar(states,activeView);
if(taskbar.State!=System.Windows.Shell.TaskbarItemProgressState.Normal || Math.Abs(taskbar.Progress-0.3125)>1e-8 || !taskbar.CanPause || taskbar.CanResume)throw new Exception("weighted taskbar progress failed");
if(QueuePresentation.Taskbar(states,activeLarge).CanPause || QueuePresentation.Taskbar(states,null).CanPause || QueuePresentation.Taskbar(states,null).CanResume)throw new Exception("taskbar unsafe selection");
var pausedState=QueuePresentation.Taskbar(new[]{pausedView,completedView},pausedView);
if(pausedState.State!=System.Windows.Shell.TaskbarItemProgressState.Paused || pausedState.Progress!=0.5 || !pausedState.CanResume)throw new Exception("paused taskbar state failed");
activeLarge.IsLengthUnknown=true;
if(QueuePresentation.Taskbar(states,activeLarge).State!=System.Windows.Shell.TaskbarItemProgressState.Indeterminate || QueuePresentation.Taskbar(new[]{completedView},completedView).State!=System.Windows.Shell.TaskbarItemProgressState.None)throw new Exception("unknown/completed taskbar states failed");
Console.WriteLine("PASS queue search/status filtering, taskbar aggregate progress, unknown/paused/completed states and selection safety");
if(ClipboardMonitor.FilterClipboardText("http://127.0.0.1:24682/")!="" || ClipboardMonitor.FilterClipboardText("https://example.com/article")!="" || ClipboardMonitor.FilterClipboardText("https://example.com/archive.zip?token=abc")!="" || ClipboardMonitor.FilterClipboardText("https://example.com/archive.zip")!="https://example.com/archive.zip" || ClipboardMonitor.FilterClipboardText("https://example.com/a.zip\nhttps://example.com/b.pdf").Split(Environment.NewLine).Length!=2) throw new Exception("clipboard navigation filter failed");
Console.WriteLine("PASS opt-in clipboard recognized public file links only; navigation and token URLs ignored");
string sampleExt="abcdefghijklmnopabcdefghijklmnop";
if(!NativeBrowserRegistration.ValidId("chrome",sampleExt)||NativeBrowserRegistration.ValidId("edge","*")||NativeBrowserRegistration.ValidId("firefox","wrong@id"))throw new Exception("registration ID validation failed");
using(var chromeManifest=System.Text.Json.JsonDocument.Parse(NativeBrowserRegistration.BuildManifest("chrome",sampleExt,@"C:\fixture\H.BrowserHost.exe"))){var root=chromeManifest.RootElement;if(root.GetProperty("name").GetString()!="ir.hamed.downloadmanager"||root.GetProperty("type").GetString()!="stdio"||root.GetProperty("allowed_origins").GetArrayLength()!=1||root.GetProperty("allowed_origins")[0].GetString()!=$"chrome-extension://{sampleExt}/"||root.TryGetProperty("allowed_extensions",out _))throw new Exception("Chrome host manifest wrong");}
using(var firefoxManifest=System.Text.Json.JsonDocument.Parse(NativeBrowserRegistration.BuildManifest("firefox",NativeBrowserRegistration.FirefoxId,@"C:\fixture\H.BrowserHost.exe"))){var root=firefoxManifest.RootElement;if(root.GetProperty("allowed_extensions").GetArrayLength()!=1||root.GetProperty("allowed_extensions")[0].GetString()!=NativeBrowserRegistration.FirefoxId||root.TryGetProperty("allowed_origins",out _))throw new Exception("Firefox host manifest wrong");}
Console.WriteLine("PASS per-browser native host manifests, exact allowlisted extension IDs and no wildcard");
if(!QueuePresentation.SameDownloadUrl("https://example.com/archive.zip","https://example.com/archive.zip")||QueuePresentation.SameDownloadUrl("https://example.com/archive.zip","https://example.com/different.zip")||QueuePresentation.SameDownloadUrl("https://example.com/archive.zip?x=1","https://example.com/archive.zip?x=2"))throw new Exception("handoff URL equality failed");
Console.WriteLine("PASS transfer handoff requires same original URL, including exact query");
var data=new byte[512*1024]; new Random(41).NextBytes(data);
using var listener=new HttpListener(); listener.Prefixes.Add("http://127.0.0.1:24681/"); listener.Start();
var loop=Task.Run(async()=>{while(listener.IsListening){HttpListenerContext ctx;try{ctx=await listener.GetContextAsync();}catch{break;}_=Task.Run(async()=>{
 try{
  string? route=ctx.Request.Url?.AbsolutePath;
  bool slow=route=="/slow-ranges"; bool ranges=slow||route=="/ranges";
  bool chunked=route is "/chunked" or "/slow-chunked" or "/empty-chunked";
  if(route=="/unknown-range"){
    ctx.Response.StatusCode=206;ctx.Response.Headers["Content-Range"]="bytes 0-0/*";ctx.Response.ContentLength64=1;
    await ctx.Response.OutputStream.WriteAsync(data.AsMemory(0,1));return;
  }
  long start=0,end=data.Length-1;string? header=ctx.Request.Headers["Range"];
  if(ranges&&header?.StartsWith("bytes=")==true){var parts=header[6..].Split('-');start=long.Parse(parts[0]);end=string.IsNullOrEmpty(parts[1])?end:long.Parse(parts[1]);ctx.Response.StatusCode=206;ctx.Response.Headers["Content-Range"]=$"bytes {start}-{end}/{data.Length}";}
  if(chunked)ctx.Response.SendChunked=true;else ctx.Response.ContentLength64=end-start+1;ctx.Response.Headers["ETag"]="\"fixture-v1\"";if(ranges)ctx.Response.Headers["Accept-Ranges"]="bytes";
  if(ctx.Request.HttpMethod!="HEAD"){
    if(route=="/empty-chunked")return;
    if(route=="/slow-chunked"){for(long offset=start;offset<=end;){int count=(int)Math.Min(8192,end-offset+1);await ctx.Response.OutputStream.WriteAsync(data.AsMemory((int)offset,count));await ctx.Response.OutputStream.FlushAsync();offset+=count;await Task.Delay(45);}}
    else if(!slow)await ctx.Response.OutputStream.WriteAsync(data.AsMemory((int)start,(int)(end-start+1)));
    else for(long offset=start;offset<=end;){int count=(int)Math.Min(8192,end-offset+1);await ctx.Response.OutputStream.WriteAsync(data.AsMemory((int)offset,count));await ctx.Response.OutputStream.FlushAsync();offset+=count;await Task.Delay(45);}
  }
 }catch{}finally{ctx.Response.Close();}
 });}});
DownloadManagerH.App.appName="HSuite-EngineQA-"+Guid.NewGuid().ToString("N");Settings.DefaultDownloadPath=Path.Combine(Settings.DataDirectory,"downloads");using var manager=new DownloadManagerH.Models.DownloadManager(LoggerFactory.CreateMemoryLogger());
try{
 foreach(var mode in new[]{"ranges","no-ranges"}){
  var item=new DownloadItem{Url="http://127.0.0.1:24681/"+mode,FileName=mode+".bin",SavePath=Settings.DefaultDownloadPath,ParallelParts=4};manager.AddDownload(item);
  bool ok=await manager.StartDownloadAsync(item);var file=Path.Combine(item.SavePath,item.FileName);bool integrity=File.Exists(file)&&SHA256.HashData(File.ReadAllBytes(file)).SequenceEqual(SHA256.HashData(data));
  Console.WriteLine($"{mode} completed={ok} status={item.Status} downloaded={item.DownloadedBytes} expected={data.Length} integrity={integrity} parts={item.Parts.Count}");
  if(!ok||!integrity||item.DownloadedBytes!=data.Length)Environment.ExitCode=1;
 }
 DownloadItem Fixture(string route,string fileName){
  var item=new DownloadItem{Url="http://127.0.0.1:24681/"+route,FileName=fileName,SavePath=Settings.DefaultDownloadPath,ParallelParts=4};manager.AddDownload(item);return item;
 }
 string Target(DownloadItem item)=>Path.Combine(item.SavePath,item.FileName);
 bool Exact(DownloadItem item)=>File.Exists(Target(item))&&SHA256.HashData(File.ReadAllBytes(Target(item))).SequenceEqual(SHA256.HashData(data));
 string Part(DownloadItem item)=>Path.Combine(Settings.TempDirectory,$"{item.TransferId:N}.part");
 var chunk=Fixture("chunked","unknown.bin");
 if(!await manager.StartDownloadAsync(chunk)||!Exact(chunk)||chunk.TotalBytes!=data.Length||chunk.DownloadedBytes!=data.Length||
    chunk.IsLengthUnknown||chunk.CanResume||chunk.Progress!=100||File.Exists(Part(chunk)))throw new Exception("chunked complete exact bytes");
 var unknown=Fixture("slow-chunked","cancel-unknown.bin");
 var pending=manager.StartDownloadAsync(unknown);
 for(int i=0;i<200&&unknown.DownloadedBytes==0;i++)await Task.Delay(20);
 if(unknown.DownloadedBytes<=0||!unknown.IsLengthUnknown||unknown.TotalBytes!=0||unknown.Progress!=0||unknown.CanResume||unknown.ProgressText.Contains("%"))
    throw new Exception("Unknown size/progress must not fabricate total");
 manager.PauseDownload(unknown);
 if(await pending.WaitAsync(TimeSpan.FromSeconds(10))||unknown.Status!=DownloadStatus.Stopped||File.Exists(Target(unknown))||
    File.Exists(Part(unknown)))throw new Exception("Unknown cancellation did not discard partial");
 if(!await manager.StartDownloadAsync(unknown)||!Exact(unknown)||unknown.TotalBytes!=data.Length)
    throw new Exception("Unknown retry did not restart from byte zero");
 var protectedTarget=Fixture("slow-chunked","existing-race.bin");
 var firstUnknown=manager.StartDownloadAsync(protectedTarget);
 for(int i=0;i<200&&protectedTarget.DownloadedBytes==0;i++)await Task.Delay(20);
 if(protectedTarget.DownloadedBytes<=0)throw new Exception("Could not observe race fixture");
 byte[] original="preexisting-content"u8.ToArray();
 await File.WriteAllBytesAsync(Target(protectedTarget),original);
 if(await firstUnknown||!File.ReadAllBytes(Target(protectedTarget)).SequenceEqual(original)||File.Exists(Part(protectedTarget))||
    Directory.EnumerateFiles(protectedTarget.SavePath,".hsuite-*.part").Any())throw new Exception("Unknown race overwrote existing target or left staging");
 var alreadyExists=Fixture("chunked","existing-before.bin");await File.WriteAllBytesAsync(Target(alreadyExists),original);
 if(await manager.StartDownloadAsync(alreadyExists)||!File.ReadAllBytes(Target(alreadyExists)).SequenceEqual(original))
    throw new Exception("Preexisting target overwritten without approval");
 foreach(var invalid in new[]{ "unknown-range","empty-chunked" }){
  var item=Fixture(invalid,invalid+".bin");
  if(await manager.StartDownloadAsync(item)||File.Exists(Target(item))||File.Exists(Part(item)))throw new Exception("Malformed/empty download accepted: "+invalid);
 }
 // Raw HTTP/1.1 fixture deliberately terminates mid-chunk; no clean terminal zero chunk.
 using(var raw=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0)){
  raw.Start();int rawPort=((IPEndPoint)raw.LocalEndpoint).Port;
  var send=Task.Run(async()=>{
    using var peer=await raw.AcceptTcpClientAsync();
    using var socket=peer.GetStream();
    byte[] request=new byte[4096];int read=await socket.ReadAsync(request);
    if(read<=0)throw new Exception("No request");
    await socket.WriteAsync(System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nTransfer-Encoding: chunked\r\nConnection: close\r\n\r\n10000\r\n"));
    await socket.WriteAsync(data.AsMemory(0,1024));await socket.FlushAsync();
  });
  var truncated=Fixture("truncated","truncated.bin");truncated.Url="http://127.0.0.1:"+rawPort+"/truncated";
  if(await manager.StartDownloadAsync(truncated).WaitAsync(TimeSpan.FromSeconds(15))||File.Exists(Target(truncated))||File.Exists(Part(truncated)))
    throw new Exception("Broken chunk was promoted");
  await send.WaitAsync(TimeSpan.FromSeconds(5));
 }
 Console.WriteLine("PASS chunked unknown length, honest progress, stop/restart, truncated/empty/malformed 206 rejection, existing target preservation");
 var paused=new DownloadItem{Url="http://127.0.0.1:24681/slow-ranges",FileName="pause.bin",SavePath=Settings.DefaultDownloadPath,ParallelParts=4};manager.AddDownload(paused);
 var first=manager.StartDownloadAsync(paused);
 for(int i=0;i<100&&paused.DownloadedBytes==0;i++)await Task.Delay(20);
 if(paused.DownloadedBytes<=0||paused.DownloadedBytes>=data.Length)throw new Exception("Could not observe partial download");
 var duplicate=await manager.StartDownloadAsync(paused);if(duplicate)throw new Exception("Duplicate start accepted");
 manager.PauseDownload(paused);if(await first)throw new Exception("Paused transfer reported success");
 if(paused.Status!=DownloadStatus.Paused||paused.DownloadedBytes<=0||paused.DownloadedBytes>=data.Length)throw new Exception("Pause state invalid");
 var partial=paused.DownloadedBytes;bool resumed=await manager.StartDownloadAsync(paused);
 var finished=Path.Combine(paused.SavePath,paused.FileName);
 bool resumedIntegrity=File.Exists(finished)&&SHA256.HashData(File.ReadAllBytes(finished)).SequenceEqual(SHA256.HashData(data));
 if(!resumed||!resumedIntegrity||paused.DownloadedBytes!=data.Length)throw new Exception("Resume integrity failed");
 Console.WriteLine($"PASS pause at {partial} bytes; duplicate start rejected; resumed SHA-256 verified");
 // Both known ranged and unknown-size streams must share one aggregate budget.
 Settings.GlobalSpeedLimitKiB=256;
 try{
  var limitedRange=Fixture("ranges","limited-ranges.bin");
  var limitedChunk=Fixture("chunked","limited-chunked.bin");
  var pace=System.Diagnostics.Stopwatch.StartNew();
  var results=await Task.WhenAll(manager.StartDownloadAsync(limitedRange),manager.StartDownloadAsync(limitedChunk)).WaitAsync(TimeSpan.FromSeconds(25));
  if(results.Any(x=>!x)||!Exact(limitedRange)||!Exact(limitedChunk)||pace.Elapsed.TotalSeconds<3.75)
   throw new Exception($"Aggregate limiter or integrity failed: {pace.Elapsed.TotalSeconds:F2}s");
  Console.WriteLine($"PASS aggregate 256 KiB/s limit for range + chunked, 1 MiB in {pace.Elapsed.TotalSeconds:F2}s; SHA-256 verified");
  var limiter=new AggregateSpeedLimiter();using var cancel=new CancellationTokenSource(100);
  try{await limiter.WaitAsync(65536,()=>1024,()=>false,cancel.Token);throw new Exception("Cancellation failed");}
  catch(OperationCanceledException){}
  if(!await limiter.WaitAsync(65536,()=>0,()=>false))throw new Exception("Unlimited mode failed");
  Settings.BrowserBridgeEnabled=true;Settings.Save();Settings.GlobalSpeedLimitKiB=0;Settings.BrowserBridgeEnabled=false;Settings.Load();if(!Settings.BrowserBridgeEnabled)throw new Exception("Opt-in bridge preference did not persist");Settings.BrowserBridgeEnabled=false;
  if(Settings.GlobalSpeedLimitKiB!=256)throw new Exception("Limit persistence failed");
  Console.WriteLine("PASS limiter cancellation, unlimited mode and persisted preference");
 }finally{Settings.GlobalSpeedLimitKiB=0;}
 var now=DateTime.Now;
 if(!DownloadSchedule.TryParseLocal(now.Date.AddDays(1),"۲۳:۳۰",now,out var parsed)||parsed.Hour!=23||
    DownloadSchedule.TryParseLocal(now.Date.AddDays(-1),"23:30",now,out _)||
    DownloadSchedule.TryParseLocal(now.Date.AddDays(1),"24:01",now,out _))
    throw new Exception("Schedule validation failed");
 var scheduled=Fixture("ranges","scheduled.bin");scheduled.ScheduledTime=DateTime.Now.AddSeconds(3);manager.SaveDownloads();
 await Task.Delay(1000);
 if(scheduled.Status!=DownloadStatus.Pending||File.Exists(Target(scheduled)))throw new Exception("Schedule started early");
 for(int n=0;n<150&&scheduled.Status!=DownloadStatus.Completed;n++)await Task.Delay(200);
 if(scheduled.Status!=DownloadStatus.Completed||!Exact(scheduled))throw new Exception("Scheduler did not run at due time");
 Console.WriteLine("PASS Persian digit schedule validation, no early start, timer completion and SHA-256 integrity");

}finally{listener.Stop();await loop;}
