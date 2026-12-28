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
    }finally{folder.Delete(true);}
 }
}