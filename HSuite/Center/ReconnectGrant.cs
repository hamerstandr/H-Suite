using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Win32;

namespace H.Center;

// Separate from temporary "remember this phone". No trust is migrated implicitly.
internal sealed record ReconnectGrant(string Device, string Ip, string Network, bool Downloads, bool PhoneDownloads,bool Clipboard,string Generation,bool FullDownloadsApproved=false,bool FullClipboardApproved=false,bool FullFilesApproved=false)
{
    const string RegistryPath=@"Software\HSuite\Reconnect";
    public static string? NetworkAt(IPAddress ip)=>NetworkInterface.GetAllNetworkInterfaces()
        .Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType is NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet)
        .Where(n=>n.GetIPProperties().UnicastAddresses.Any(a=>a.Address.Equals(ip)))
        .Select(n=>n.Id).FirstOrDefault();
    public static ReconnectGrant? Load(){
        try {
            using var key=Registry.CurrentUser.OpenSubKey(RegistryPath);
            if(key?.GetValue("grant") is not string raw)return null;
            var value=System.Text.Json.JsonSerializer.Deserialize<ReconnectGrant>(raw);
            return value!=null && value.Device?.Length==64 && Guid.TryParseExact(value.Generation,"N",out _) && value.Device.All(char.IsAsciiHexDigitUpper)
                && IPAddress.TryParse(value.Ip,out var ip) && LinkWindow.PrivateIPv4(ip)
                && !string.IsNullOrEmpty(value.Network) ? value : null;
        }catch(Exception e) when(e is System.IO.IOException or UnauthorizedAccessException or System.Security.SecurityException or System.Text.Json.JsonException){return null;}
    }
    public void Save(){using var key=Registry.CurrentUser.CreateSubKey(RegistryPath);key.SetValue("grant",System.Text.Json.JsonSerializer.Serialize(this));}
    public static void Revoke(){using var key=Registry.CurrentUser.OpenSubKey(RegistryPath,true);key?.DeleteValue("grant",false);}
    public static bool LocalPeer(IPAddress host,IPAddress? peer){
        if(peer==null)return false;
        if(peer.IsIPv4MappedToIPv6)peer=peer.MapToIPv4();
        if(!LinkWindow.PrivateIPv4(peer))return false;
        var candidate=NetworkInterface.GetAllNetworkInterfaces()
            .Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType is NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet)
            .SelectMany(n=>n.GetIPProperties().UnicastAddresses)
            .FirstOrDefault(a=>a.Address.Equals(host));
        if(candidate==null||candidate.PrefixLength<8||candidate.PrefixLength>30)return false;
        return SameSubnet(host,peer,candidate.PrefixLength);
    }
    public static bool SameSubnet(IPAddress left,IPAddress right,int prefix){
        var a=left.GetAddressBytes();var b=right.GetAddressBytes();
        if(a.Length!=4||b.Length!=4||prefix<8||prefix>30)return false;
        var mask=uint.MaxValue<<(32-prefix);
        return (System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(a)&mask)==(System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b)&mask);
    }
    public bool Active()=>Equals(Load()) && IPAddress.TryParse(Ip,out var ip) && NetworkAt(ip)==Network;
    internal static CngKeyCreationParameters KeyParameters(){
        var parameters=new CngKeyCreationParameters{Provider=CngProvider.MicrosoftSoftwareKeyStorageProvider,
            ExportPolicy=CngExportPolicies.None,KeyUsage=CngKeyUsages.Signing};
        parameters.Parameters.Add(new CngProperty("Length",BitConverter.GetBytes(2048),CngPropertyOptions.None));
        return parameters;
    }
    public static X509Certificate2 Certificate(IPAddress ip){
        const string name="H Suite reconnect TLS v1";
        using var key=CngKey.Exists(name,CngProvider.MicrosoftSoftwareKeyStorageProvider)
            ? CngKey.Open(name,CngProvider.MicrosoftSoftwareKeyStorageProvider)
            : CngKey.Create(CngAlgorithm.Rsa,name,KeyParameters());
        using var rsa=new RSACng(key);
        if(key.ExportPolicy!=CngExportPolicies.None||rsa.KeySize<2048)throw new CryptographicException("Invalid persistent key policy");
        return LinkWindow.CreateCertificate(ip,rsa);
    }
    public static string KeyPin(X509Certificate2 cert){
        using var rsa=cert.GetRSAPublicKey()??throw new CryptographicException();
        return Convert.ToHexString(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()));
    }
}
internal sealed class ReconnectChallenge {
    readonly object gate=new();
    readonly System.Collections.Generic.Dictionary<string,DateTimeOffset> challenges=new();
    public string? Issue(DateTimeOffset now){
        lock(gate){
            foreach(var key in challenges.Where(p=>p.Value<=now).Select(p=>p.Key).ToArray())challenges.Remove(key);
            if(challenges.Count>=64)return null;
            var nonce=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            challenges[nonce]=now.AddSeconds(60);return nonce;
        }
    }
    public bool Consume(string nonce,DateTimeOffset now){
        lock(gate){return challenges.Remove(nonce,out var until)&&until>now;}
    }
}
