using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace H.Center;

internal static class DropFlowSmoke
{
    static void Check(bool value,string label){if(!value)throw new IOException("Drop QA: "+label);}
    static int AvailablePort(){using var l=new TcpListener(IPAddress.Loopback,0);l.Start();return ((IPEndPoint)l.LocalEndpoint).Port;}
    internal static async Task Run(){
        var dir=Directory.CreateTempSubdirectory("hsuite-drop-test-");
        try{
            string config=Path.Combine(dir.FullName,"prefs.json"),source=Path.Combine(dir.FullName,"original.bin"),name="گزارش.txt";
            var bytes=Enumerable.Range(0,193521).Select(i=>(byte)(i%251)).ToArray();
            await File.WriteAllBytesAsync(source,bytes);
            Check(ReceivePreferences.Load(config).AskName,"prompt default on");
            var prefs=new ReceivePreferences(dir.FullName,false);prefs.Save(config);
            Check(ReceivePreferences.Load(config)==prefs,"folder and prompt persist");
            Check(ReceiveFiles.HeaderName(Uri.EscapeDataString(name))==name,"Unicode name preserved");
            foreach(var bad in new[]{"../foo","..\\foo","C:\\bad.txt","NUL.txt","a:b","a\u202eb","file.","."})
                Check(ReceiveFiles.HeaderName(Uri.EscapeDataString(bad))=="received.bin","untrusted name rejected");
            string existing=Path.Combine(dir.FullName,name);File.WriteAllText(existing,"keep");
            Check(Path.GetFileName(ReceiveFiles.NextPath(dir.FullName,name))=="گزارش (1).txt","collision gets suffix");
            Check(!ReceiveFiles.SafeTarget(existing),"existing file is never overwritten");
            using var cert=LinkWindow.CreateNativeCertificate(IPAddress.Loopback);
            string key=new string('A',48);int approvals=0;
            foreach(string direction in new[]{"send","receive"}){
                ConcurrentQueue<TransferUpdate> updates=new();
                var port=AvailablePort();
                await using var app=LinkWindow.Create("drop",new[]{source},key,IPAddress.Loopback,cert,(_,_)=>Task.FromResult<string?>(null),confirmPair:()=>Task.FromResult(true),port:port,
                    dropDirection:direction,receiveApproval:request=>{
                        approvals++;
                        Check(request.Size==bytes.Length,"exact declared size");
                        return Task.FromResult(request.Name=="denied.txt"?null:ReceiveFiles.NextPath(dir.FullName,request.Name));
                    },progress:updates.Enqueue);
                await app.StartAsync();
                try{
                    using var handler=new HttpClientHandler{UseCookies=true,CookieContainer=new CookieContainer(),AllowAutoRedirect=false,
                        ServerCertificateCustomValidationCallback=(_,peer,_,errors)=>peer!=null&&peer.GetCertHashString(HashAlgorithmName.SHA256)==cert.GetCertHashString(HashAlgorithmName.SHA256)&&
                        (errors&~System.Net.Security.SslPolicyErrors.RemoteCertificateChainErrors)==0};
                    using var client=new HttpClient(handler){BaseAddress=new Uri("https://127.0.0.1:"+port)};
                    client.DefaultRequestHeaders.Add("X-HSuite","1");
                    using(var unpaired=await client.PostAsync("/upload",new ByteArrayContent(bytes)))Check(unpaired.StatusCode==HttpStatusCode.Forbidden,"unpaired upload blocked");
                    client.DefaultRequestHeaders.Add("X-Code",key);
                    using(var paired=await client.PostAsync("/pair",null)){
                        paired.EnsureSuccessStatusCode();using var info=JsonDocument.Parse(await paired.Content.ReadAsStringAsync());
                        Check(info.RootElement.GetProperty("uploadEnabled").GetBoolean()==(direction=="receive"),"direction upload");
                        Check(info.RootElement.GetProperty("downloadSelectedEnabled").GetBoolean()==(direction=="send"),"direction selected download");
                        Check(info.RootElement.GetProperty("names").GetArrayLength()==(direction=="send"?1:0),"direction hides files");
                    }
                    client.DefaultRequestHeaders.Remove("X-Code");
                    async Task<HttpStatusCode> Upload(string filename){
                        using var request=new HttpRequestMessage(HttpMethod.Post,"/upload"){Content=new ByteArrayContent(bytes)};
                        request.Headers.Add("X-HSuite-File-Name",Uri.EscapeDataString(filename));
                        using var response=await client.SendAsync(request);return response.StatusCode;
                    }
                    if(direction=="send"){
                        using var download=await client.GetAsync("/file/0");
                        Check(download.StatusCode==HttpStatusCode.OK&&(await download.Content.ReadAsByteArrayAsync()).SequenceEqual(bytes),"select send yields exact bytes");
                        Check(await Upload(name)==HttpStatusCode.NotFound,"send mode cannot receive");
                        await Task.Delay(200);
                        Check(updates.Any(r=>r.Direction=="send"&&r.Phase=="sent"&&r.Bytes==bytes.Length),"send bytes progress");
                    }else{
                        using var blocked=await client.GetAsync("/file/0");Check(blocked.StatusCode==HttpStatusCode.NotFound,"receive mode cannot expose files");
                        Check(await Upload("denied.txt")==HttpStatusCode.Forbidden,"approval cannot be bypassed");
                        Check(await Upload(name)==HttpStatusCode.OK,"receive approved");
                        Check((await File.ReadAllBytesAsync(Path.Combine(dir.FullName,"گزارش (1).txt"))).SequenceEqual(bytes),"real filename, collision and exact bytes");
                        Check(File.ReadAllText(existing)=="keep","existing preserved");
                        Check(updates.Any(r=>r.Phase=="waiting")&&updates.Any(r=>r.Phase=="transfer"&&r.Bytes>0)&&updates.Any(r=>r.Phase=="received"&&r.Bytes==bytes.Length),"receive progress and completion");
                    }
                }finally{await app.StopAsync();}
            }
            Check(approvals==2,"approval per incoming file, none in send mode");
            using(var src=new MemoryStream(bytes,0,bytes.Length-1))using(var dst=new MemoryStream()){
                try{await ReceiveFiles.Copy(src,dst,bytes.Length,null,default);throw new Exception("incomplete accepted");}catch(IOException){}
            }
            Console.WriteLine("Drop flow PASS: directions, real Unicode filename, safe defaults, collision, consent, exact transfer, progress, malformed-name and partial rejection.");
        }finally{foreach(var file in dir.GetFiles())file.Delete();dir.Delete(false);}
    }
}
