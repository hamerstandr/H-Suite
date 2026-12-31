using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using H.Core;

namespace H.Center;

internal static class RemoteTransferSmoke
{
    static int AvailablePort(){using var l=new TcpListener(IPAddress.Loopback,0);l.Start();return ((IPEndPoint)l.LocalEndpoint).Port;}
    static void Check(bool ok,string context){if(!ok)throw new IOException("Remote transfer QA: "+context);}
    internal static async Task Run(){
        await ManagedDownloadPipe.ExerciseSyntheticAsync();
        var folder=Directory.CreateTempSubdirectory("hsuite-remote-fixture-");
        try{
            string selected=Path.Combine(folder.FullName,"منتخب.bin"),finished=Path.Combine(folder.FullName,"کامل.bin"),
                changed=Path.Combine(folder.FullName,"changed.bin"),music=Path.Combine(folder.FullName,"silent.wav"),received=Path.Combine(folder.FullName,"received.bin");
            byte[] data=Enumerable.Range(0,18504).Select(i=>(byte)(i%251)).ToArray();
            byte[] wav=new byte[32044]; // protocol-only synthetic audio body
            await File.WriteAllBytesAsync(selected,data);await File.WriteAllBytesAsync(finished,data);
            await File.WriteAllBytesAsync(changed,data);await File.WriteAllBytesAsync(music,wav);
            var completed=new[]{
                new ManagedDownloadEntry("کامل.bin",data.Length,finished),
                new ManagedDownloadEntry("changed.bin",data.Length,changed),
                new ManagedDownloadEntry("wrong.bin",data.Length,"C:\\NO-SUCH-FIXTURE\\wrong.bin"),
                new ManagedDownloadEntry("../forbidden.bin",data.Length,selected),
                new ManagedDownloadEntry("منتخب.bin",data.Length+1,selected)
            };
            using var audio=SharedAudio.Select(music);
            using var cert=LinkWindow.CreateNativeCertificate(IPAddress.Loopback);
            string pin=cert.GetCertHashString(HashAlgorithmName.SHA256);
            string key=new string('A',48);
            int downloads=0,uploads=0,pairs=0;
            async Task Test(bool native,bool enabled,bool allow){
                var entered=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                var release=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                int port=AvailablePort();
                await using var app=LinkWindow.Create("remote",new[]{selected},key,IPAddress.Loopback,cert,async (action,value)=>{
                    if(action=="file"){uploads++;return value==data.Length.ToString()?received:null;}
                    if(action=="download"){downloads++;entered.TrySetResult(true);await release.Task;return allow?"OK":null;}
                    return null;
                },snapshot:()=>"synthetic-suite-status",confirmPair:native?()=>{pairs++;return Task.FromResult(true);}:null,audio:audio,port:port,
                  remoteFilesEnabled:enabled,completedDownloads:enabled?completed:null);
                await app.StartAsync();
                try{
                    using var handler=new HttpClientHandler{UseCookies=true,CookieContainer=new CookieContainer(),AllowAutoRedirect=false,
                    ServerCertificateCustomValidationCallback=(_,peer,_,errors)=>peer!=null&&peer.GetCertHashString(HashAlgorithmName.SHA256)==pin&&
                    (errors&~System.Net.Security.SslPolicyErrors.RemoteCertificateChainErrors)==0};
                    using var client=new HttpClient(handler){BaseAddress=new Uri("https://127.0.0.1:"+port)};
                    client.DefaultRequestHeaders.Add("X-HSuite","1");
                    async Task Status(Task<HttpResponseMessage> request,HttpStatusCode expected){
                        using var response=await request;Check(response.StatusCode==expected,expected+" vs "+response.StatusCode+" "+response.RequestMessage);
                    }
                    await Status(client.GetAsync("/status"),HttpStatusCode.Forbidden);
                    await Status(client.GetAsync("/downloads"),HttpStatusCode.Forbidden);
                    await Status(client.GetAsync("/download/0"),HttpStatusCode.Forbidden);
                    await Status(client.PostAsync("/upload",new ByteArrayContent(data)),HttpStatusCode.Forbidden);
                    client.DefaultRequestHeaders.Add("X-Code",key);
                    using(var pair=await client.PostAsync("/pair",null)){
                        Check(pair.StatusCode==HttpStatusCode.OK,"pair");
                        var raw=await pair.Content.ReadAsStringAsync();
                        using var info=JsonDocument.Parse(raw);
                        Check(info.RootElement.GetProperty("filesEnabled").GetBoolean()==(native&&enabled)&&
                          info.RootElement.GetProperty("downloadsEnabled").GetBoolean()==(native&&enabled),"metadata gate");
                        Check(info.RootElement.GetProperty("names").GetArrayLength()==(native&&enabled?1:0),"selected-name scope");
                        Check(!raw.Contains(folder.FullName,StringComparison.OrdinalIgnoreCase),"no path in pair metadata");
                        Check(info.RootElement.GetProperty("statusEnabled").GetBoolean()==native,"status feature gate");
                    }
                    client.DefaultRequestHeaders.Remove("X-Code");
                    // Returning from screens uses the same paired cookie, never another invitation.
                    for(int i=0;i<6;i++)await Status(client.GetAsync("/session"),HttpStatusCode.OK);
                    if(native)Check(await client.GetStringAsync("/status")=="synthetic-suite-status","status through remote");
                    else await Status(client.GetAsync("/status"),HttpStatusCode.NotFound);
                    client.DefaultRequestHeaders.Add("X-Code",key);
                    await Status(client.PostAsync("/pair",null),HttpStatusCode.Unauthorized);
                    client.DefaultRequestHeaders.Remove("X-Code");
                    if(!native||!enabled){
                        await Status(client.GetAsync("/downloads"),HttpStatusCode.NotFound);
                        await Status(client.GetAsync("/download/0"),HttpStatusCode.NotFound);
                        await Status(client.GetAsync("/file/0"),HttpStatusCode.NotFound);
                        await Status(client.PostAsync("/upload",new ByteArrayContent(data)),HttpStatusCode.NotFound);
                        return;
                    }
                    using(var get=await client.GetAsync("/downloads")){
                        Check(get.StatusCode==HttpStatusCode.OK,"download list");
                        string raw=await get.Content.ReadAsStringAsync();
                        Check(!raw.Contains(folder.FullName,StringComparison.OrdinalIgnoreCase)&&!raw.Contains("localPath",StringComparison.OrdinalIgnoreCase)&&!raw.Contains("url",StringComparison.OrdinalIgnoreCase),"manifest contains only safe metadata");
                        using var list=JsonDocument.Parse(raw);
                        Check(list.RootElement.GetArrayLength()==2,"only existing exact-size managed candidates");
                        var item=list.RootElement[0];
                        Check(item.GetProperty("id").GetInt32()==0&&item.GetProperty("name").GetString()=="کامل.bin"&&item.GetProperty("size").GetInt64()==data.Length&&item.GetProperty("state").GetString()=="completed","manifest id/name/size/state");
                    }
                    await Status(client.GetAsync("/download/99"),HttpStatusCode.NotFound);
                    File.SetLastWriteTimeUtc(changed,DateTime.UtcNow.AddMinutes(2+downloads));
                    await Status(client.GetAsync("/download/1"),HttpStatusCode.NotFound);
                    using(var cross=new HttpRequestMessage(HttpMethod.Get,"/downloads")){
                        cross.Headers.Add("Sec-Fetch-Site","cross-site");await Status(client.SendAsync(cross),HttpStatusCode.Forbidden);
                    }
                    using(var range=new HttpRequestMessage(HttpMethod.Get,"/download/0")){
                        range.Headers.Range=new RangeHeaderValue(0,1);await Status(client.SendAsync(range),HttpStatusCode.RequestedRangeNotSatisfiable);
                    }
                    var wanted=client.GetAsync("/download/0");
                    await entered.Task.WaitAsync(TimeSpan.FromSeconds(4));
                    Check(!wanted.IsCompleted,"file transfer waits for desktop confirmation");
                    await Status(client.PostAsync("/upload",new ByteArrayContent(data)),HttpStatusCode.BadRequest);
                    using(var track=await client.GetAsync("/audio")){
                        Check(track.StatusCode==HttpStatusCode.OK&&(await track.Content.ReadAsByteArrayAsync()).SequenceEqual(wav),"audio while download approval pending");
                    }
                    using(var manual=await client.GetAsync("/file/0")){
                        Check(manual.StatusCode==HttpStatusCode.OK&&manual.Content.Headers.ContentLength==data.Length&&(await manual.Content.ReadAsByteArrayAsync()).SequenceEqual(data),"remote selected-file receive");
                    }
                    release.TrySetResult(true);
                    using(var response=await wanted){
                        if(allow)Check(response.StatusCode==HttpStatusCode.OK&&response.Content.Headers.ContentLength==data.Length&&(await response.Content.ReadAsByteArrayAsync()).SequenceEqual(data),"approved managed download");
                        else Check(response.StatusCode==HttpStatusCode.Forbidden,"desktop denial");
                    }
                    if(allow){
                        await Status(client.PostAsync("/upload",new ByteArrayContent(data)),HttpStatusCode.OK);
                        Check((await File.ReadAllBytesAsync(received)).SequenceEqual(data),"approved remote upload exact bytes");
                        await Status(client.PostAsync("/upload",new ByteArrayContent(new byte[8])),HttpStatusCode.Forbidden);
                        Check((await File.ReadAllBytesAsync(received)).SequenceEqual(data),"denied upload preserves destination");
                    }
                }finally{release.TrySetResult(true);await app.StopAsync();}
            }
            await Test(true,true,true);await Test(true,true,false);await Test(true,false,false);await Test(false,true,false);
            Check(pairs==3&&downloads==2&&uploads==2,"approval counts");
            Console.WriteLine("Remote transfer QA PASS: isolated manifest pipe, safe session snapshot, denied unpaired/browser/opt-out/cross-site/range, verified selected file and managed file approval, changed-file rejection, approved upload, audio coexistence.");
        }finally{foreach(var file in folder.GetFiles())file.Delete();folder.Delete(false);}
    }
}