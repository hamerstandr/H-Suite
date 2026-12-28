using System.IO;
using System.Net;
using System.Security.Cryptography;
using DownloadManagerH.Models;
using DownloadManagerH.Models.Logging;
var data=new byte[512*1024]; new Random(41).NextBytes(data);
using var listener=new HttpListener(); listener.Prefixes.Add("http://127.0.0.1:24681/"); listener.Start();
var loop=Task.Run(async()=>{while(listener.IsListening){HttpListenerContext ctx;try{ctx=await listener.GetContextAsync();}catch{break;}_=Task.Run(async()=>{
 try{
  bool slow=ctx.Request.Url?.AbsolutePath=="/slow-ranges"; bool ranges=slow||ctx.Request.Url?.AbsolutePath=="/ranges";
  long start=0,end=data.Length-1;string? header=ctx.Request.Headers["Range"];
  if(ranges&&header?.StartsWith("bytes=")==true){var parts=header[6..].Split('-');start=long.Parse(parts[0]);end=string.IsNullOrEmpty(parts[1])?end:long.Parse(parts[1]);ctx.Response.StatusCode=206;ctx.Response.Headers["Content-Range"]=$"bytes {start}-{end}/{data.Length}";}
  ctx.Response.ContentLength64=end-start+1;ctx.Response.Headers["ETag"]="\"fixture-v1\"";if(ranges)ctx.Response.Headers["Accept-Ranges"]="bytes";
  if(ctx.Request.HttpMethod!="HEAD"){
    if(!slow)await ctx.Response.OutputStream.WriteAsync(data.AsMemory((int)start,(int)(end-start+1)));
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

}finally{listener.Stop();await loop;}
