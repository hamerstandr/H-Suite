using System;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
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
    }
}
