using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace H.Center;

internal sealed record Release(Version Version,string Notes,Uri Url,long Size,string Hash);
internal static class Updater
{
    const string Repo="hamerstandr/H-Suite";
    const string Name="H-Suite-Setup.exe";
    const long Limit=1024L*1024*1024;
    internal static readonly Version Current=Version.Parse(typeof(Updater).Assembly.GetName().Version!.ToString(3));
    internal static readonly string? Pin=typeof(Updater).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .SingleOrDefault(x=>x.Key=="UpdateCertificateSHA256")?.Value;
    internal static bool Configured=>Pin!=null && Regex.IsMatch(Pin,@"\A[A-Fa-f0-9]{64}\z");
    internal static HttpClient Client()
    {
        var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})
            {Timeout=TimeSpan.FromSeconds(25),MaxResponseContentBufferSize=1024*1024};
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"HSuite/{Current}");
        return client;
    }

    internal static async Task<Release?> Check(HttpClient client,CancellationToken token)
    {
        using var response=await client.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest",token);
        response.EnsureSuccessStatusCode();
        using var json=JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
        var root=json.RootElement;
        string tag=root.GetProperty("tag_name").GetString()!;
        if(root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean() ||
           !Regex.IsMatch(tag,@"\Av[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z") ||
           !Version.TryParse(tag[1..],out var v) || "v"+v!=tag || v.Major>65534 || v.Minor>65534 || v.Build>65534)
            throw new InvalidDataException();
        if(v<=Current)return null;
        var asset=root.GetProperty("assets").EnumerateArray().Single(a=>a.GetProperty("name").GetString()==Name);
        var url=$"https://github.com/{Repo}/releases/download/{tag}/{Name}";
        var size=asset.GetProperty("size").GetInt64();
        var digest=asset.GetProperty("digest").GetString()??"";
        if(asset.GetProperty("browser_download_url").GetString()!=url || size is <=0 or >Limit ||
           asset.GetProperty("state").GetString()!="uploaded" ||
           asset.GetProperty("content_type").GetString() is not ("application/octet-stream" or "application/x-msdownload" or "application/vnd.microsoft.portable-executable") ||
           !Regex.IsMatch(digest,@"\Asha256:[0-9a-fA-F]{64}\z"))throw new InvalidDataException();
        var notes=root.GetProperty("body").GetString()??"";
        return new(v,notes[..Math.Min(12000,notes.Length)],new Uri(url),size,digest[7..]);
    }

    internal static async Task Fetch(HttpClient client,Release release,Stream output,IProgress<int> progress,CancellationToken token)
    {
        var url=release.Url;
        for(int i=0;i<4;i++)
        {
            using var response=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
            if(response.StatusCode is HttpStatusCode.Found or HttpStatusCode.TemporaryRedirect or HttpStatusCode.MovedPermanently)
            {
                url=response.Headers.Location??throw new InvalidDataException();
                if(!url.IsAbsoluteUri || url.Scheme!="https" || !url.IsDefaultPort || url.UserInfo!="" || url.Fragment!="" ||
                   url.Host is not ("release-assets.githubusercontent.com" or "objects.githubusercontent.com"))throw new InvalidDataException();
                continue;
            }
            if(response.StatusCode!=HttpStatusCode.OK)throw new HttpRequestException();
            if(response.Content.Headers.ContentLength is long size && size!=release.Size)throw new InvalidDataException();
            using var source=await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer=new byte[131072];long count=0;int last=-1;
            while(true)
            {
                int n=await source.ReadAsync(buffer,token).ConfigureAwait(false);
                if(n==0)break;
                count+=n;
                if(count>release.Size)throw new InvalidDataException();
                hash.AppendData(buffer,0,n);
                await output.WriteAsync(buffer.AsMemory(0,n),token).ConfigureAwait(false);
                int percent=(int)(100*count/release.Size);
                if(last!=percent)progress.Report(last=percent);
            }
            if(count!=release.Size || !Convert.ToHexString(hash.GetHashAndReset()).Equals(release.Hash,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            return;
        }
        throw new InvalidDataException();
    }

    // Use the system Authenticode provider. No certificate from the download is added to trust.
    internal static async Task VerifyPublisher(string path,string pin,CancellationToken token)
    {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"))
            {UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Environment.SystemDirectory};
        info.Environment["HSUITE_VERIFICATION_FILE"]=path;
        info.Environment["PSModulePath"]=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\Modules");
        foreach(var arg in new[]{"-NoProfile","-NonInteractive","-Command",
            "$ErrorActionPreference='Stop'; $s=Microsoft.PowerShell.Security\\Get-AuthenticodeSignature -LiteralPath $env:HSUITE_VERIFICATION_FILE; "+
            "if($s.Status -ne 'Valid' -or $s.SignatureType -ne 'Authenticode' -or $s.SignerCertificate.Subject -eq $s.SignerCertificate.Issuer){exit 2}; "+
            "[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($s.SignerCertificate.RawData)).Replace('-','')"})
            info.ArgumentList.Add(arg);
        using var process=Process.Start(info)??throw new InvalidDataException();
        await process.WaitForExitAsync(token);
        if(process.ExitCode!=0 || !Regex.IsMatch(pin,@"\A[0-9A-Fa-f]{64}\z") ||
           !string.Equals((await process.StandardOutput.ReadToEndAsync(token)).Trim(),pin,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException();
    }

    internal static void VerifyIdentity(FileVersionInfo info,Version target)
    {
        if(target<=Current || info.ProductName?.TrimEnd(' ')!="H Suite" || info.FileDescription?.TrimEnd(' ')!="H Suite Windows x64 Installer" ||
           info.IsDebug || info.IsPreRelease || info.IsPrivateBuild ||
           new Version(info.FileMajorPart,info.FileMinorPart,info.FileBuildPart,info.FilePrivatePart)!=new Version(target.Major,target.Minor,target.Build,0))
            throw new InvalidDataException();
    }

    internal static async Task Install(HttpClient client,Release release,IProgress<int> progress,
        Func<bool> consent,CancellationToken token)
    {
        if(!Configured || release.Version<=Current)throw new InvalidDataException();
        var folder=Directory.CreateTempSubdirectory("HSuite-update-");
        var path=Path.Combine(folder.FullName,Name);
        bool started=false;
        try
        {
            await using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true))
                await Fetch(client,release,file,progress,token);
            using var guard=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            if(!Convert.ToHexString(await SHA256.HashDataAsync(guard,token)).Equals(release.Hash,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            await VerifyPublisher(path,Pin!,token);
            VerifyIdentity(FileVersionInfo.GetVersionInfo(path),release.Version);
            token.ThrowIfCancellationRequested();
            if(!consent())return;
            token.ThrowIfCancellationRequested();
            var root=Directory.GetParent(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))!.FullName;
            var start=new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=folder.FullName};
            start.ArgumentList.Add("/NORESTART");
            start.ArgumentList.Add("/DIR="+root);
            start.ArgumentList.Add("/HSUITEUPDATE");
            using var installer=Process.Start(start)??throw new InvalidDataException();
            started=true;
            System.Windows.Application.Current.Shutdown();
        }
        finally
        {
            if(!started)try{File.Delete(path);folder.Delete();}catch(IOException){}
        }
    }
}
