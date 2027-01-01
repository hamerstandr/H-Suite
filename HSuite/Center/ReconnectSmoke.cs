using System;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Net.Http;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
namespace H.Center;
internal static class ReconnectSmoke
{
    internal static void Run(){
        static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException("Reconnect: "+name);}
        var host=IPAddress.Parse("192.168.3.2");
        Check(ReconnectGrant.SameSubnet(host,IPAddress.Parse("192.168.3.99"),24),"same subnet");
        Check(!ReconnectGrant.SameSubnet(host,IPAddress.Parse("192.168.4.99"),24),"different private subnet");
        Check(!ReconnectGrant.SameSubnet(host,IPAddress.Parse("8.8.8.8"),8),"public peer");
        using var key=RSA.Create(2048);
        using var cert=LinkWindow.CreateCertificate(host,key);
        using var another=LinkWindow.CreateCertificate(host,key);
        using var stranger=RSA.Create(2048);
        using var wrong=LinkWindow.CreateCertificate(host,stranger);
        var pin=ReconnectGrant.KeyPin(cert);
        Check(pin==ReconnectGrant.KeyPin(another),"stable SPKI across certificate rotation");
        Check(pin!=ReconnectGrant.KeyPin(wrong),"distinct PC");
        var now=DateTimeOffset.UtcNow;var issued=new ReconnectChallenge();
        string first=issued.Issue(now)!;
        using var phone=ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string publicKey=Convert.ToBase64String(phone.ExportSubjectPublicKeyInfo());
        string Sign(string p,string n)=>Convert.ToBase64String(phone.SignData(
            Encoding.ASCII.GetBytes("HSuite device v1|"+p+"|"+n),HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence));
        var proof=Sign(pin,first);
        Check(TrustedPhones.VerifiedId(publicKey,proof,pin,first)!=null,"signed challenge");
        Check(TrustedPhones.VerifiedId(publicKey,proof,ReconnectGrant.KeyPin(wrong),first)==null,"wrong PC");
        Check(TrustedPhones.VerifiedId(publicKey,proof,pin,issued.Issue(now)!)==null,"wrong challenge");
        Check(issued.Consume(first,now),"first consumption");
        Check(!issued.Consume(first,now),"challenge replay");
        string late=issued.Issue(now)!;Check(!issued.Consume(late,now.AddSeconds(60)),"challenge expiry");
        var flood=new ReconnectChallenge();for(int i=0;i<64;i++)Check(flood.Issue(now)!=null,"bounded challenge");
        Check(flood.Issue(now)==null,"rate bound");Check(flood.Issue(now.AddSeconds(60))!=null,"rate recovery");
        var grant=new ReconnectGrant(new string('A',64),host.ToString(),"synthetic-adapter",true,true,false,Guid.NewGuid().ToString("N"));
        Check(grant!=grant with {Generation=Guid.NewGuid().ToString("N")},"revoked and re-enrolled generation differs");
        // Legacy approval must not silently widen to full download control.
        foreach(string action in new[]{"dc_enqueue","dc_receive","dc_stream","dc_pause","dc_resume","dc_rename","dc_remove","dc_delete"})
            Check(!DownloadApprovalPolicy.CanSkip(grant,grant.Device,true,true,action),"legacy mode requires PC per action");
        Check(DownloadApprovalPolicy.ChangeMode(grant,true,false,true)==null,"full mode explicit local confirmation");
        Check(DownloadApprovalPolicy.ChangeMode(grant,true,true,false)==null,"full mode requires active network");
        Check(DownloadApprovalPolicy.ChangeMode(grant with{Downloads=false},true,true,true)==null,"cannot enable new download scope");
        var full=DownloadApprovalPolicy.ChangeMode(grant,true,true,true)!;
        Check(full.FullDownloadsApproved&&!full.PhoneDownloads&&full.Generation!=grant.Generation,"full mode fresh generation");
        foreach(string action in new[]{"dc_enqueue","dc_receive","dc_stream","dc_pause","dc_resume","dc_rename","dc_remove","dc_delete"}){
            Check(DownloadApprovalPolicy.CanSkip(full,full.Device,true,true,action),"explicit full mode");
            Check(!DownloadApprovalPolicy.CanSkip(full,null,true,true,action),"no paired device");
            Check(!DownloadApprovalPolicy.CanSkip(full,new string('B',64),true,true,action),"unknown device");
            Check(!DownloadApprovalPolicy.CanSkip(full,full.Device,false,true,action),"revoked/disconnected grant");
            Check(!DownloadApprovalPolicy.CanSkip(full,full.Device,true,false,action),"scope disabled");
        }
        Check(DownloadApprovalPolicy.CanStartManager(full,full.Device,true,true,true),"trusted manager restart scope");
        Check(!DownloadApprovalPolicy.CanStartManager(full,full.Device,true,true,false),"bus disabled prevents start");
        Check(!DownloadApprovalPolicy.CanStartManager(grant,grant.Device,true,true,true),"legacy grant cannot start manager");
        Check(!DownloadApprovalPolicy.CanStartManager(full,full.Device,false,true,true),"revocation prevents start");
        foreach(string action in new[]{"read","write","file","download","dc_unknown","dc_permanent_delete"})
            Check(!DownloadApprovalPolicy.CanSkip(full,full.Device,true,true,action),"no other scope or permanent removal");
        var granular=DownloadApprovalPolicy.ChangeMode(full,false,true,false)!;
        Check(!granular.FullDownloadsApproved&&granular.Generation!=full.Generation&&
            !DownloadApprovalPolicy.CanSkip(granular,granular.Device,true,true,"dc_delete"),"return to granular and invalidate prior session");
        var oldClipboard=grant with {Clipboard=true};
        Check(!ClipboardApprovalPolicy.CanSkip(oldClipboard,oldClipboard.Device,true,true,"read"),"legacy clipboard requires separate approval");
        Check(ClipboardApprovalPolicy.ChangeMode(grant,true,true,true)==null,"cannot add clipboard scope");
        Check(ClipboardApprovalPolicy.ChangeMode(oldClipboard,true,false,true)==null,"local approval required");
        Check(ClipboardApprovalPolicy.ChangeMode(oldClipboard,true,true,false)==null,"active private network required");
        var directClipboard=ClipboardApprovalPolicy.ChangeMode(oldClipboard,true,true,true)!;
        Check(directClipboard.Generation!=oldClipboard.Generation&&!directClipboard.FullDownloadsApproved,"new generation, no download scope expansion");
        foreach(var action in new[]{"read","write"}){
            Check(ClipboardApprovalPolicy.CanSkip(directClipboard,directClipboard.Device,true,true,action),"explicit clipboard action");
            Check(!ClipboardApprovalPolicy.CanSkip(directClipboard,null,true,true,action),"no pinned device");
            Check(!ClipboardApprovalPolicy.CanSkip(directClipboard,new string('B',64),true,true,action),"untrusted device");
            Check(!ClipboardApprovalPolicy.CanSkip(directClipboard,directClipboard.Device,false,true,action),"revoked or disconnected");
            Check(!ClipboardApprovalPolicy.CanSkip(directClipboard,directClipboard.Device,true,false,action),"scope disabled");
        }
        foreach(var action in new[]{"file","download","dc_delete","poll","screen","admin"})
            Check(!ClipboardApprovalPolicy.CanSkip(directClipboard,directClipboard.Device,true,true,action),"no unrelated action");
        var oldMode=ClipboardApprovalPolicy.ChangeMode(directClipboard,false,true,false)!;
        Check(!oldMode.FullClipboardApproved&&oldMode.Generation!=directClipboard.Generation,"return to granular");
        TrustedFileExchangeSmoke.Run(grant).GetAwaiter().GetResult();
        RunCngTls().GetAwaiter().GetResult();
    }
    // Random test-only named key, with the same no-export/signing policy as production.
    // .NET attaches persisted CNG keys by provider/name; ephemeral keys require export.
    // This test never opens the production key, and deletes the synthetic key in finally.
    // This checks the actual Kestrel HTTPS stack after the CNG wrappers are disposed.
    static async Task RunCngTls(){
        string name="H Suite reconnect probe "+Guid.NewGuid().ToString("N");
        var provider=CngProvider.MicrosoftSoftwareKeyStorageProvider;
        try{
        X509Certificate2 cert;
        using(var cng=CngKey.Create(CngAlgorithm.Rsa,name,ReconnectGrant.KeyParameters()))
        using(var rsa=new RSACng(cng)){
            if(cng.ExportPolicy!=CngExportPolicies.None||rsa.KeySize<2048)throw new InvalidOperationException("Nonexportable RSA-2048 policy missing");
            cert=LinkWindow.CreateCertificate(IPAddress.Loopback,rsa);
        }
        using(cert){
            if(!cert.HasPrivateKey)throw new InvalidOperationException("CNG certificate missing private key");
            var pin=ReconnectGrant.KeyPin(cert);
            var builder=WebApplication.CreateSlimBuilder(Array.Empty<string>());
            builder.Logging.ClearProviders();
            builder.WebHost.ConfigureKestrel(o=>o.Listen(IPAddress.Loopback,0,p=>p.UseHttps(cert)));
            await using var app=builder.Build();
            app.MapGet("/probe",()=>Results.Text("trusted-test"));
            await app.StartAsync();
            try {
                using var handler=new HttpClientHandler{
                    ServerCertificateCustomValidationCallback=(request,presented,chain,errors)=>
                        presented!=null&&ReconnectGrant.KeyPin(presented)==pin&&
                        (errors&System.Net.Security.SslPolicyErrors.RemoteCertificateNameMismatch)==0
                };
                using var client=new HttpClient(handler);
                client.Timeout=TimeSpan.FromSeconds(10);
                if(await client.GetStringAsync(app.Urls.Single()+"/probe")!="trusted-test")
                    throw new InvalidOperationException("CNG TLS probe failed");
            }finally{await app.StopAsync();}
        }
        }finally{
            if(CngKey.Exists(name,provider)){using var cleanup=CngKey.Open(name,provider);cleanup.Delete();}
        }
    }
}
