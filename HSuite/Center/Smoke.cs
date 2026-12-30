using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Threading;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
namespace H.Center;
internal static class Smoke
{
 internal static async Task Run(){
    ReconnectSmoke.Run();
    if(Environment.GetEnvironmentVariable("HSUITE_RECONNECT_SMOKE_ONLY")=="1")return;
    await RemoteClipboardSmoke.Run();
    if(Environment.GetEnvironmentVariable("HSUITE_CLIPBOARD_SMOKE_ONLY")=="1")return;
    await DownloadCenterSmoke.Run();
    if(Environment.GetEnvironmentVariable("HSUITE_DOWNLOAD_CENTER_SMOKE_ONLY")=="1")return;
    await DropFlowSmoke.Run();
    await RemoteTransferSmoke.Run();
    if(Environment.GetEnvironmentVariable("HSUITE_REMOTE_TRANSFER_SMOKE_ONLY")=="1")return;
    await SharedAudioSmoke.Run();
    if(Environment.GetEnvironmentVariable("HSUITE_MEDIA_SMOKE_ONLY")=="1")return;
    // Pure discovery checks: no LAN listener, no real device traffic, no firewall changes.
    var scope=new LanDiscovery.Scope(IPAddress.Parse("192.168.31.10"),24,7);
    byte[] query=System.Text.Encoding.ASCII.GetBytes(LanDiscovery.Query);
    byte[]? Reply(string source,string destination,int index,byte[]? raw=null)
        =>LanDiscovery.Reply(scope,IPAddress.Parse(source),IPAddress.Parse(destination),index,raw??query);
    void Accepted(string destination){
        var response=Reply("192.168.31.14",destination,7);
        if(response==null||System.Text.Encoding.ASCII.GetString(response)!="HSUITE_FOUND_1|192.168.31.10|17484")
            throw new Exception("Discovery exact response");
    }
    Accepted("192.168.31.10");Accepted("192.168.31.255");Accepted("255.255.255.255");
    foreach(var source in new[]{"192.168.31.0","192.168.31.255","192.168.31.10","192.168.32.11","8.8.8.8","127.0.0.1","::1"})
        if(Reply(source,"192.168.31.10",7)!=null)throw new Exception("Discovery rejected source");
    if(Reply("192.168.31.14","192.168.31.10",8)!=null ||
       Reply("192.168.31.14","192.168.31.11",7)!=null ||
       Reply("192.168.31.14","192.168.31.10",7,Array.Empty<byte>())!=null ||
       Reply("192.168.31.14","192.168.31.10",7,query.Concat(new byte[]{0}).ToArray())!=null)
        throw new Exception("Discovery scope or request");
    var narrow=new LanDiscovery.Scope(IPAddress.Parse("10.13.42.50"),27,3);
    if(!narrow.Accepts(IPAddress.Parse("10.13.42.55"),IPAddress.Parse("10.13.42.63"),3) ||
       narrow.Accepts(IPAddress.Parse("10.13.42.65"),IPAddress.Parse("10.13.42.63"),3))
        throw new Exception("Discovery non /24 subnet");
    var rate=new LanDiscovery.Rate();
    var one=IPAddress.Parse("192.168.31.14");var two=IPAddress.Parse("192.168.31.15");
    if(!rate.Allow(one,0)||rate.Allow(two,1)||rate.Allow(one,150)||!rate.Allow(two,150)||rate.Allow(one,740)||!rate.Allow(one,750))
        throw new Exception("Discovery rate limit");
    var folder=Directory.CreateTempSubdirectory();
    try{
        string file=Path.Combine(folder.FullName,"one.txt");
        await File.WriteAllTextAsync(file,"test");
        var result=Storage.Scan(folder.FullName,CancellationToken.None);
        if(result.files!=1 || result.bytes!=4)throw new Exception("Storage scan");
        string photo=Path.Combine(folder.FullName,"one.png");
        byte[] image=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jR7sAAAAASUVORK5CYII=");
        await File.WriteAllBytesAsync(photo,image);
        using var rsa=RSA.Create(2048);
        var req=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        var san=new SubjectAlternativeNameBuilder();san.AddDnsName("localhost");san.AddIpAddress(IPAddress.Loopback);req.CertificateExtensions.Add(san.Build());
        using var generated=req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddMinutes(10));
        using var tls=X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pfx),null,X509KeyStorageFlags.UserKeySet);
        foreach(var mode in new[]{"drop","clipboard","gallery","remote","dashboard"}){
            var dest=Path.Combine(folder.FullName,"saved.bin");
            Task<string?> Approve(string a,string v)=>Task.FromResult<string?>(a=="file"?dest:a=="read"?"test":null);
            await using var app=LinkWindow.Create(mode,new[]{file,photo},"sample",IPAddress.Loopback,tls,Approve,()=>"music-player");
            await app.StartAsync();
            try{
                using var handler=new HttpClientHandler{UseCookies=true,CookieContainer=new CookieContainer(),ServerCertificateCustomValidationCallback=(_,cert,_,errors)=>cert!=null && cert.GetCertHashString()==tls.GetCertHashString() && (errors & ~(System.Net.Security.SslPolicyErrors.RemoteCertificateChainErrors))==0};
                using var http=new HttpClient(handler){BaseAddress=new Uri("https://127.0.0.1:17484")};
                http.DefaultRequestHeaders.Add("X-HSuite","1");
                async Task Check(Task<HttpResponseMessage> task,int code){
                    using var response=await task;
                    if((int)response.StatusCode!=code)throw new Exception(mode+" "+response.RequestMessage+" "+response.StatusCode);
                }
                await Check(http.GetAsync("/status"),403);
                await Check(http.GetAsync("/session"),403);
                await Check(http.GetAsync("/file/0"),403);
                http.DefaultRequestHeaders.Add("X-Code","wrong");
                await Check(http.PostAsync("/pair",null),401);
                http.DefaultRequestHeaders.Remove("X-Code");
                http.DefaultRequestHeaders.Add("X-Code","sample");
                using var paired=await http.PostAsync("/pair",null);paired.EnsureSuccessStatusCode();
                if(!paired.Headers.GetValues("Set-Cookie").Any(x=>x.Contains("secure",StringComparison.OrdinalIgnoreCase)&&x.Contains("httponly",StringComparison.OrdinalIgnoreCase)))throw new Exception("Missing secure cookie flags");
                await Check(http.PostAsync("/pair",null),401);
                using(var resume=await http.GetAsync("/session")){resume.EnsureSuccessStatusCode();if(!(await resume.Content.ReadAsStringAsync()).Contains(mode))throw new Exception("Session resume");}
                using(var cross=new HttpRequestMessage(HttpMethod.Get,"/session")){cross.Headers.Add("Sec-Fetch-Site","cross-site");await Check(http.SendAsync(cross),403);}
                if(mode=="drop"){
                    await Check(http.GetAsync("/file/0"),200);
                    await Check(http.PostAsync("/upload",new StringContent("data")),200);
                    if(File.ReadAllText(dest)!="data")throw new Exception("Upload failed");
                }else if(mode=="gallery"){
                    await Check(http.GetAsync("/file/0"),404);
                    using(var img=await http.GetAsync("/file/1")){img.EnsureSuccessStatusCode();if(img.Content.Headers.ContentType?.MediaType!="image/png" || !(await img.Content.ReadAsByteArrayAsync()).SequenceEqual(image))throw new Exception("Gallery bytes");}
                    await Check(http.GetAsync("/file/2"),404);
                }else if(mode=="clipboard"){
                    if(await (await http.PostAsync("/clip/read",new StringContent(""))).Content.ReadAsStringAsync()!="test")throw new Exception("Clipboard contents");
                    await Check(http.PostAsync("/clip/write",new StringContent("no")),403);
                }else if(mode=="dashboard"){
                    if(await http.GetStringAsync("/status")!="music-player")throw new Exception("Dashboard");
                    await Check(http.PostAsync("/control/1",null),404);
                    await Check(http.GetAsync("/file/0"),404);
                }else await Check(http.PostAsync("/control/9",null),400);
                if(mode!="drop")await Check(http.PostAsync("/upload",new StringContent("data")),404);
            }finally{await app.StopAsync();}
        }
        // Native pairing certificate and desktop confirmation. Only loopback is bound in tests.
        using(var native=LinkWindow.CreateNativeCertificate(IPAddress.Loopback)){
            if(native.GetCertHashString(HashAlgorithmName.SHA256).Length!=64 ||
               native.NotAfter.ToUniversalTime()-native.NotBefore.ToUniversalTime()>TimeSpan.FromMinutes(17) ||
               native.Extensions.OfType<X509EnhancedKeyUsageExtension>().Single().EnhancedKeyUsages.Cast<Oid>().All(o=>o.Value!="1.3.6.1.5.5.7.3.1"))
                throw new Exception("Native certificate contract");
            using var phone=ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var deviceKey=phone.ExportSubjectPublicKeyInfo();
            string deviceIdExpected=Convert.ToHexString(SHA256.HashData(deviceKey));
            bool yes=false;
            int confirmCount=0;
            async Task NativePair(bool approved,bool nearby=false){
                yes=approved;
                var key=new string('A',48);
                await using var nativeApp=LinkWindow.Create("dashboard",Array.Empty<string>(),key,IPAddress.Loopback,native,(_,_)=>Task.FromResult<string?>(null),()=>"synthetic",()=>{confirmCount++;return Task.FromResult(yes);},
                    confirmNearby:(mark,deviceId,_)=>{
                        var input=native.GetCertHashString(HashAlgorithmName.SHA256)+new string('B',48);
                        var expected=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(input)))[..12];
                        if(mark.Replace("-","")!=expected)throw new Exception("Nearby mark");
                        if(deviceId!=deviceIdExpected)throw new Exception("Nearby device ID");
                        confirmCount++;
                        return Task.FromResult(yes);
                    });
                await nativeApp.StartAsync();
                try{
                    using var handler=new HttpClientHandler{UseCookies=true,CookieContainer=new CookieContainer(),AllowAutoRedirect=false,ServerCertificateCustomValidationCallback=(_,cert,_,errors)=>cert!=null && cert.GetCertHashString(HashAlgorithmName.SHA256)==native.GetCertHashString(HashAlgorithmName.SHA256) && (errors & ~(System.Net.Security.SslPolicyErrors.RemoteCertificateChainErrors))==0};
                    using var http=new HttpClient(handler){BaseAddress=new Uri("https://127.0.0.1:17484")};
                    http.DefaultRequestHeaders.Add("X-HSuite","1");
                    if(nearby){
                        http.DefaultRequestHeaders.Add("X-HSuite-Nearby","invalid");
                        using var invalid=await http.PostAsync("/pair",null);
                        if((int)invalid.StatusCode!=401)throw new Exception("Invalid nearby request");
                        http.DefaultRequestHeaders.Remove("X-HSuite-Nearby");
                        string challenge=new string('B',48);
                        http.DefaultRequestHeaders.Add("X-HSuite-Nearby",challenge);
                        http.DefaultRequestHeaders.Add("X-HSuite-Device",Convert.ToBase64String(deviceKey));
                        http.DefaultRequestHeaders.Add("X-HSuite-Device-Proof","AA==");
                        using var invalidProof=await http.PostAsync("/pair",null);
                        if((int)invalidProof.StatusCode!=401)throw new Exception("Invalid device proof accepted");
                        http.DefaultRequestHeaders.Remove("X-HSuite-Device-Proof");
                        string pin=native.GetCertHashString(HashAlgorithmName.SHA256);
                        byte[] message=System.Text.Encoding.ASCII.GetBytes($"HSuite device v1|{pin}|{challenge}");
                        http.DefaultRequestHeaders.Add("X-HSuite-Device-Proof",Convert.ToBase64String(
                            phone.SignData(message,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence)));
                    }else http.DefaultRequestHeaders.Add("X-Code",key);
                    using var pair=await http.PostAsync("/pair",null);
                    if((int)pair.StatusCode!=(approved?200:403))throw new Exception("Desktop approval");
                    using var replay=await http.PostAsync("/pair",null);
                    if((int)replay.StatusCode!=401)throw new Exception("Native replay");
                    using var check=await http.GetAsync("/status");
                    if((int)check.StatusCode!=(approved?200:403))throw new Exception("Native session");
                    using var unpaired=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=handler.ServerCertificateCustomValidationCallback}){BaseAddress=http.BaseAddress};
                    using var refused=await unpaired.GetAsync("/status");
                    if((int)refused.StatusCode!=403)throw new Exception("Missing cookie");
                }finally{await nativeApp.StopAsync();}
            }
            await NativePair(false);await NativePair(true);
            await NativePair(false,true);await NativePair(true,true);
            if(confirmCount!=4)throw new Exception("Native confirm count");
            string? java=Environment.GetEnvironmentVariable("HSUITE_NATIVE_INTEROP_JAVA"), cp=Environment.GetEnvironmentVariable("HSUITE_NATIVE_INTEROP_CP");
            if(!string.IsNullOrEmpty(java) && !string.IsNullOrEmpty(cp)){
                string synthetic=new string('A',48);
                await using var nativeApp=LinkWindow.Create("dashboard",Array.Empty<string>(),synthetic,IPAddress.Loopback,native,(_,_)=>Task.FromResult<string?>(null),()=>"synthetic",()=>Task.FromResult(true));
                await nativeApp.StartAsync();
                try{
                    var psi=new System.Diagnostics.ProcessStartInfo(java){UseShellExecute=false,CreateNoWindow=true};
                    foreach(string arg in new[]{"-cp",cp,"ir.hsuite.companion.InteropProbe",native.GetCertHashString(HashAlgorithmName.SHA256),synthetic})psi.ArgumentList.Add(arg);
                    using var proc=System.Diagnostics.Process.Start(psi)??throw new Exception("Java probe unavailable");
                    using var deadline=new CancellationTokenSource(30000);
                    try{await proc.WaitForExitAsync(deadline.Token);}catch(OperationCanceledException){proc.Kill();throw;}
                    if(proc.ExitCode!=0)throw new Exception("Java native protocol probe failed");
                }finally{await nativeApp.StopAsync();}
            }
        }
    }finally{folder.Delete(true);}
 }
}