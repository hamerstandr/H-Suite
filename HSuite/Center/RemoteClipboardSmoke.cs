using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;

namespace H.Center;

internal static class RemoteClipboardSmoke
{
    internal static async Task Run()
    {
        using var cert=LinkWindow.CreateNativeCertificate(IPAddress.Loopback);
        foreach (var (mode,enable,native,visible) in new[]{
            ("remote",false,true,false),("remote",true,false,false),("remote",true,true,true),
            ("clipboard",false,false,true),("dashboard",true,true,false),("drop",true,true,false)})
        {
            int calls=0;
            Task<string?> Approve(string action,string value)
            {
                if(!LinkWindow.CurrentRequestCancellation.CanBeCanceled||LinkWindow.CurrentRequestCancellation.IsCancellationRequested)throw new InvalidOperationException("Missing request-scoped cancellation in clipboard callback");
                calls++;
                return Task.FromResult<string?>(action=="read"?"نمونهٔ آزمون":value=="نمونهٔ دوم"?"OK":null);
            }
            Func<Task<bool>>? confirm=native?()=>Task.FromResult(true):null;
            await using var app=LinkWindow.Create(mode,Array.Empty<string>(),"clip-fixture",IPAddress.Loopback,cert,Approve,confirmPair:confirm,port:17487,remoteClipboardEnabled:enable);
            await app.StartAsync();
            try{
                using var handler=new HttpClientHandler{CookieContainer=new CookieContainer(),ServerCertificateCustomValidationCallback=(_,certificate,_,errors)=>certificate!=null&&certificate.GetCertHashString()==cert.GetCertHashString()&&(errors&~System.Net.Security.SslPolicyErrors.RemoteCertificateChainErrors)==0};
                using var http=new HttpClient(handler){BaseAddress=new Uri("https://127.0.0.1:17487")};
                http.DefaultRequestHeaders.Add("X-HSuite","1");
                async Task Check(string path,string body,int expected,string? value=null)
                {
                    using var result=await http.PostAsync(path,new StringContent(body,Encoding.UTF8));
                    if((int)result.StatusCode!=expected)throw new Exception($"clipboard {mode}/{enable}/{native} {path} {result.StatusCode} expected {expected}");
                    if(value!=null&&await result.Content.ReadAsStringAsync()!=value)throw new Exception("clipboard response mismatch");
                }
                await Check("/clip/read","",403);
                http.DefaultRequestHeaders.Add("X-Code","clip-fixture");
                using var pair=await http.PostAsync("/pair",new StringContent(""));
                pair.EnsureSuccessStatusCode();
                using var info=JsonDocument.Parse(await pair.Content.ReadAsStringAsync());
                if(info.RootElement.GetProperty("clipboardEnabled").GetBoolean()!=visible)throw new Exception("clipboard capability mismatch");
                if(!visible){await Check("/clip/read","",404);await Check("/clip/write","نمونهٔ دوم",404);if(calls!=0)throw new Exception("disabled clipboard reached approval");continue;}
                await Check("/clip/read","",200,"نمونهٔ آزمون");
                await Check("/clip/write","نمونهٔ دوم",200,"OK");
                await Check("/clip/write","رد شود",403);
                await Check("/clip/write","",400);
                await Check("/clip/write",new string('x',8193),400);
                await Check("/clip/read","unexpected",400);
                await Check("/clip/invalid","x",400);
                http.DefaultRequestHeaders.Remove("X-HSuite");
                await Check("/clip/read","",403);
                if(calls!=3)throw new Exception("clipboard approval count");
            }finally{await app.StopAsync();}
        }
        Console.WriteLine("PASS isolated clipboard capability, authenticated exchange, per-action approval, denial, limits and legacy mode.");
    }
}
