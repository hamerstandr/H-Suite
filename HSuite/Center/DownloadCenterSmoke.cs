using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using H.Core;

namespace H.Center;

internal static class DownloadCenterSmoke
{
    static void Check(bool condition,string label){if(!condition)throw new IOException("Download center QA: "+label);}
    static int AvailablePort(){using var l=new TcpListener(IPAddress.Loopback,0);l.Start();return ((IPEndPoint)l.LocalEndpoint).Port;}
    internal static async Task Run()
    {
        await RemoteDownloadPolicy.ExerciseSyntheticAsync();
        await DownloadCenterPipe.ExerciseSyntheticAsync();
        var folder=Directory.CreateTempSubdirectory("hsuite-download-center-fixture-");
        string path=Path.Combine(folder.FullName,"fixture.mp4");
        try{
            var data=new byte[160000];new Random(51).NextBytes(data);await File.WriteAllBytesAsync(path,data);
            var media=DownloadCenterFile.Describe(new(Guid.NewGuid(),"fixture.mp4",data.Length,data.Length,"completed",true),path)!;
            Check(media?.Identity!=null,"verified local identity");
            var active=new DownloadCenterEntry(Guid.NewGuid(),"archive.zip",100,20,"downloading",false,CanPause:true);
            var rows=new List<DownloadCenterEntry>{media,active};
            bool allow=true,serviceReady=true,recycleFails=false,staleRename=false,simulatedTrustActive=false;
            var simulatedGrant=new ReconnectGrant(new string((char)65,64),"192.168.0.1","fixture",true,false,false,Guid.NewGuid().ToString("N"),FullDownloadsApproved:true);
            string? simulatedDevice=null;int approvals=0,enqueued=0,removed=0,deleted=0;
            Task<DownloadCenterReply?> Exchange(DownloadCenterRequest q,CancellationToken ct){
                switch(q.Action){
                    case "list":return Task.FromResult<DownloadCenterReply?>(serviceReady?new(true,rows.ToArray()):null);
                    case "enqueue":
                        if(q.Url=="https://example.com/player")return Task.FromResult<DownloadCenterReply?>(new(false,Error:"not-direct"));
                        if(q.Url=="https://example.com/unavailable.zip")return Task.FromResult<DownloadCenterReply?>(new(false,Error:"unreachable"));
                        enqueued++;return Task.FromResult<DownloadCenterReply?>(new(RemoteDownloadPolicy.TryAddress(q.Url,out _)));
                    case "pause":
                        if(q.Key!=active.Key||q.Expected?.State!="downloading")return Task.FromResult<DownloadCenterReply?>(new(false));
                        rows[rows.FindIndex(r=>r.Key==q.Key)]=active with{State="paused",CanPause=false,CanResume=true};return Task.FromResult<DownloadCenterReply?>(new(true));
                    case "resume":
                        if(q.Key!=active.Key||q.Expected?.State!="paused")return Task.FromResult<DownloadCenterReply?>(new(false));
                        rows[rows.FindIndex(r=>r.Key==q.Key)]=active;return Task.FromResult<DownloadCenterReply?>(new(true));
                    case "remove":
                        if(q.Expected==null||!rows.Any(r=>r.Key==q.Key&&r.CanRemove&&DownloadCenterFile.Same(r,q.Expected)))return Task.FromResult<DownloadCenterReply?>(new(false,Error:"stale-row"));
                        removed++;rows.RemoveAll(r=>r.Key==q.Key);return Task.FromResult<DownloadCenterReply?>(new(true));
                    case "rename":
                        if(staleRename)return Task.FromResult<DownloadCenterReply?>(new(false,Error:"stale-row"));
                        var original=rows.SingleOrDefault(r=>r.Key==q.Key);
                        if(original==null||q.Expected==null||q.NewName==null||!DownloadCenterFile.Same(original,q.Expected))
                            return Task.FromResult<DownloadCenterReply?>(new(false,Error:"stale-row"));
                        string? renameError=DownloadCenterFile.RenameVerified(original,q.NewName,out var renamed);
                        if(renameError!=null||renamed==null)return Task.FromResult<DownloadCenterReply?>(new(false,Error:renameError??"rename-failed"));
                        rows[rows.IndexOf(original)]=renamed;
                        return Task.FromResult<DownloadCenterReply?>(new(true));
                    case "delete":
                        if(recycleFails)return Task.FromResult<DownloadCenterReply?>(new(false,Error:"recycle-failed"));
                        deleted++;return Task.FromResult<DownloadCenterReply?>(new(q.Expected!=null&&DownloadCenterFile.Same(media,q.Expected)));
                    default:return Task.FromResult<DownloadCenterReply?>(new(false));
                }
            }
            using var cert=LinkWindow.CreateNativeCertificate(IPAddress.Loopback);
            string pin=cert.GetCertHashString(HashAlgorithmName.SHA256),key=new('A',48);int port=AvailablePort();
            await using var app=LinkWindow.Create("remote",[],key,IPAddress.Loopback,cert,(action,value)=>{
                if(DownloadApprovalPolicy.CanSkip(simulatedGrant,simulatedDevice,simulatedTrustActive,true,action))return Task.FromResult<string?>("OK");
                approvals++;return Task.FromResult<string?>(allow?"OK":null);
            },confirmPair:()=>Task.FromResult(true),port:port,remoteDownloadCenterEnabled:true,downloadCenterExchange:Exchange);
            await app.StartAsync();
            try{
                using var handler=new HttpClientHandler{UseCookies=true,CookieContainer=new CookieContainer(),AllowAutoRedirect=false,
                    ServerCertificateCustomValidationCallback=(_,peer,_,errors)=>peer!=null&&peer.GetCertHashString(HashAlgorithmName.SHA256)==pin&&
                    (errors&~System.Net.Security.SslPolicyErrors.RemoteCertificateChainErrors)==0};
                using var client=new HttpClient(handler){BaseAddress=new Uri("https://127.0.0.1:"+port)};
                client.DefaultRequestHeaders.Add("X-HSuite","1");
                async Task Status(Task<HttpResponseMessage> task,HttpStatusCode expected){using var response=await task;Check(response.StatusCode==expected,expected+" vs "+response.StatusCode+" at "+response.RequestMessage?.RequestUri?.AbsolutePath);}
                await Status(client.GetAsync("/download-center"),HttpStatusCode.Forbidden);
                client.DefaultRequestHeaders.Add("X-Code",key);
                using(var res=await client.PostAsync("/pair",null)){using var info=JsonDocument.Parse(await res.Content.ReadAsStringAsync());Check(info.RootElement.GetProperty("downloadCenterEnabled").GetBoolean(),"session capability");}
                client.DefaultRequestHeaders.Remove("X-Code");
                int mediaId,activeId;
                async Task<string> GetList()=>await client.GetStringAsync("/download-center");
                string raw=await GetList();Check(!raw.Contains(folder.FullName,StringComparison.OrdinalIgnoreCase)&&!raw.Contains("LocalPath",StringComparison.OrdinalIgnoreCase)&&!raw.Contains("identity",StringComparison.OrdinalIgnoreCase),"metadata privacy");
                using(var list=JsonDocument.Parse(raw)){
                    var one=list.RootElement[0];mediaId=one.GetProperty("id").GetInt32();activeId=list.RootElement[1].GetProperty("id").GetInt32();
                    Check(one.GetProperty("canStream").GetBoolean()&&one.GetProperty("canReceive").GetBoolean()&&one.GetProperty("canDelete").GetBoolean()&&!list.RootElement[1].GetProperty("canRemove").GetBoolean(),"action availability");
                }
                allow=false;
                await Status(client.PostAsync("/download-center/"+activeId+"/pause",new StringContent("")),HttpStatusCode.Forbidden);
                allow=true;
                await Status(client.PostAsync("/download-center/"+activeId+"/resume",new StringContent("")),HttpStatusCode.Conflict);
                await Status(client.PostAsync("/download-center/"+activeId+"/pause",new StringContent("")),HttpStatusCode.OK);
                await Status(client.PostAsync("/download-center/"+activeId+"/pause",new StringContent("")),HttpStatusCode.Conflict);
                await Status(client.PostAsync("/download-center/"+activeId+"/resume",new StringContent("")),HttpStatusCode.OK);
                rows.Reverse();
                using(var list=JsonDocument.Parse(await GetList()))Check(list.RootElement[1].GetProperty("id").GetInt32()==mediaId,"stable reorder");
                await Status(client.PostAsync("/download-center/"+activeId+"/remove",new StringContent("")),(HttpStatusCode)423);
                await Status(client.PostAsync("/download-center/enqueue",new StringContent("http://127.0.0.1/a")),HttpStatusCode.BadRequest);
                allow=false;
                await Status(client.PostAsync("/download-center/enqueue",new StringContent("https://example.com/archive.zip")),HttpStatusCode.Forbidden);
                await Status(client.GetAsync("/download-center/"+mediaId+"/file"),HttpStatusCode.Forbidden);
                Check(enqueued==0&&removed==0&&deleted==0,"denied operations no mutation");
                allow=true;
                await Status(client.PostAsync("/download-center/enqueue",new StringContent("https://example.com/archive.zip")),HttpStatusCode.OK);
                await Status(client.PostAsync("/download-center/enqueue",new StringContent("https://example.com/player")),(HttpStatusCode)422);
                await Status(client.PostAsync("/download-center/enqueue",new StringContent("https://example.com/unavailable.zip")),HttpStatusCode.BadGateway);
                Check(enqueued==1,"enqueue delegated exactly once; unavailable links never queued");
                using(var response=await client.GetAsync("/download-center/"+mediaId+"/file"))Check(response.StatusCode==HttpStatusCode.OK&&(await response.Content.ReadAsByteArrayAsync()).SequenceEqual(data),"file bytes");
                string token;
                using(var response=await client.PostAsync("/download-center/"+mediaId+"/stream",new StringContent(""))){
                    using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());token=json.RootElement.GetProperty("token").GetString()!;
                    Check(response.StatusCode==HttpStatusCode.OK&&token.Length==48&&json.RootElement.GetProperty("mime").GetString()=="video/mp4","stream token");
                }
                var resource="/download-center/"+mediaId+"/stream/"+token;
                await Status(client.GetAsync(resource),HttpStatusCode.RequestedRangeNotSatisfiable);
                using(var multi=new HttpRequestMessage(HttpMethod.Get,resource)){multi.Headers.Add("Range","bytes=0-1,3-4");await Status(client.SendAsync(multi),HttpStatusCode.RequestedRangeNotSatisfiable);}
                using(var large=new HttpRequestMessage(HttpMethod.Get,resource)){large.Headers.Range=new(0,131072);await Status(client.SendAsync(large),HttpStatusCode.RequestedRangeNotSatisfiable);}
                using(var request=new HttpRequestMessage(HttpMethod.Get,resource)){
                    request.Headers.Range=new(10,131081);using var res=await client.SendAsync(request);
                    Check(res.StatusCode==HttpStatusCode.PartialContent&&res.Content.Headers.ContentRange?.Length==data.Length&&
                        (await res.Content.ReadAsByteArrayAsync()).SequenceEqual(data.Skip(10).Take(131072)),"exact bounded stream");
                }
                using(var request=new HttpRequestMessage(HttpMethod.Get,"/download-center/"+activeId+"/stream/"+token)){
                    request.Headers.Range=new(0,1);await Status(client.SendAsync(request),HttpStatusCode.NotFound);
                }
                allow=false;
                await Status(client.PostAsync("/download-center/"+mediaId+"/delete",new StringContent("")),HttpStatusCode.Forbidden);
                Check(deleted==0&&File.Exists(path),"delete denial untouched");
                allow=true;
                recycleFails=true;
                await Status(client.PostAsync("/download-center/"+mediaId+"/delete",new StringContent("")),(HttpStatusCode)422);
                Check(deleted==0&&rows.Count==2&&File.Exists(path),"failed recycle leaves list and source untouched");
                serviceReady=false;
                await Status(client.PostAsync("/download-center/"+mediaId+"/remove",new StringContent("")),HttpStatusCode.ServiceUnavailable);
                serviceReady=true;
                recycleFails=false;
                await Status(client.PostAsync("/download-center/"+mediaId+"/delete",new StringContent("")),HttpStatusCode.OK);
                Check(deleted==1&&rows.Count==2,"delete command distinct from remove (synthetic provider; no shell deletion)");
                using(var request=new HttpRequestMessage(HttpMethod.Get,resource)){request.Headers.Range=new(0,1);await Status(client.SendAsync(request),HttpStatusCode.NotFound);}
                await Status(client.PostAsync("/download-center/"+mediaId+"/remove",new StringContent("")),HttpStatusCode.OK);
                Check(removed==1&&File.Exists(path),"list-only leaves file");
                // A completed, freshly advertised row can be removed directly
                // from history without ever issuing a recycle command.
                var history=media with{Key=Guid.NewGuid()};
                rows.Add(history);
                int historyId;
                using(var list=JsonDocument.Parse(await GetList()))historyId=list.RootElement[1].GetProperty("id").GetInt32();
                await Status(client.PostAsync("/download-center/"+historyId+"/remove",new StringContent("")),HttpStatusCode.OK);
                Check(removed==2&&deleted==1&&File.Exists(path)&&(await File.ReadAllBytesAsync(path)).SequenceEqual(data),"independent history removal preserves exact file");
                await Status(client.GetAsync("/download-center/"+mediaId+"/file"),HttpStatusCode.NotFound);
                File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddMinutes(10));
                using var stale=DownloadCenterFile.OpenVerified(media);Check(stale==null,"changed file fails identity check");
                string renamePath=Path.Combine(folder.FullName,"rename-fixture.txt"),newPath=Path.Combine(folder.FullName,"renamed-fixture.txt");
                string conflictPath=Path.Combine(folder.FullName,"existing-fixture.txt");
                byte[] renameBytes=[8,2,5,1];await File.WriteAllBytesAsync(renamePath,renameBytes);await File.WriteAllBytesAsync(conflictPath,[9,9]);
                var renameFixture=DownloadCenterFile.Describe(new(Guid.NewGuid(),"rename-fixture.txt",4,4,"completed",true,CanRename:true),renamePath)!;
                rows.Add(renameFixture);
                int renameId;
                using(var list=JsonDocument.Parse(await GetList())){
                    var entry=list.RootElement.EnumerateArray().Single(row=>row.GetProperty("name").GetString()=="rename-fixture.txt");
                    renameId=entry.GetProperty("id").GetInt32();Check(entry.GetProperty("canRename").GetBoolean(),"rename capability");
                }
                string renameRoute="/download-center/"+renameId+"/rename";
                await Status(client.PostAsync(renameRoute,new StringContent("../escape.txt")),HttpStatusCode.BadRequest);
                await Status(client.PostAsync(renameRoute,new StringContent("rename-fixture.exe")),HttpStatusCode.BadRequest);
                await Status(client.PostAsync(renameRoute,new StringContent("CON.txt")),HttpStatusCode.BadRequest);
                allow=false;
                await Status(client.PostAsync(renameRoute,new StringContent("renamed-fixture.txt")),HttpStatusCode.Forbidden);
                allow=true;
                await Status(client.PostAsync(renameRoute,new StringContent("existing-fixture.txt")),HttpStatusCode.Conflict);
                Check(File.Exists(renamePath)&&(await File.ReadAllBytesAsync(conflictPath)).SequenceEqual(new byte[]{9,9}),"rename collision/denial leaves files intact");
                await Status(client.PostAsync(renameRoute,new StringContent("renamed-fixture.txt")),HttpStatusCode.OK);
                Check(!File.Exists(renamePath)&&(await File.ReadAllBytesAsync(newPath)).SequenceEqual(renameBytes),"native rename exact bytes");
                Check(rows.Single(x=>x.Key==renameFixture.Key).Identity==renameFixture.Identity,"stable file identity");
                await Status(client.PostAsync(renameRoute,new StringContent("renamed-fixture.txt")),HttpStatusCode.Conflict);
                Check(approvals==18,"approval counts "+approvals);
                // Exercise the exact endpoint with the same scoped policy.
                // No real trust/registry or production data is involved.
                allow=false;simulatedDevice=simulatedGrant.Device;simulatedTrustActive=true;
                string fullPath=Path.Combine(folder.FullName,"trusted-fixture.txt");
                staleRename=true;
                await Status(client.PostAsync(renameRoute,new StringContent("trusted-fixture.txt")),(HttpStatusCode)412);
                staleRename=false;
                Check(File.Exists(newPath)&&!File.Exists(fullPath)&&approvals==18,"full mode still refuses stale rows");
                await Status(client.PostAsync(renameRoute,new StringContent("../escape.txt")),HttpStatusCode.BadRequest);
                await Status(client.PostAsync(renameRoute,new StringContent("trusted-fixture.txt")),HttpStatusCode.OK);
                Check(!File.Exists(newPath)&&(await File.ReadAllBytesAsync(fullPath)).SequenceEqual(renameBytes)&&approvals==18,"full mode exact rename without repeated PC prompt");
                simulatedDevice=new string('B',64);
                await Status(client.PostAsync(renameRoute,new StringContent("untrusted-fixture.txt")),HttpStatusCode.Forbidden);
                simulatedDevice=simulatedGrant.Device;simulatedTrustActive=false;
                await Status(client.PostAsync(renameRoute,new StringContent("revoked-fixture.txt")),HttpStatusCode.Forbidden);
                simulatedGrant=DownloadApprovalPolicy.ChangeMode(simulatedGrant,false,true,false)!;simulatedTrustActive=true;
                await Status(client.PostAsync(renameRoute,new StringContent("granular-fixture.txt")),HttpStatusCode.Forbidden);
                Check(File.Exists(fullPath)&&approvals==21,"unknown/revoked/granular never bypass approval");
            }finally{await app.StopAsync();}
            Console.WriteLine("Download Center QA PASS: direct URL/DNS/redirect policy, same-user Studio relay, paired live list, stable IDs, file bytes, bounded ranges, denial, distinct remove/delete, stale identity.");
        }finally{folder.Delete(true);}
    }
}
