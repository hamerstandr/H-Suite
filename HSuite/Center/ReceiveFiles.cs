using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace H.Center;

internal sealed record IncomingFile(string Name,long Size);
internal sealed record TransferUpdate(string Direction,string Name,long Bytes,long Total,string Phase);

internal sealed record ReceivePreferences(string Folder,bool AskName)
{
    internal static string DefaultFolder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","H Suite");
    static string SettingsFile=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite","transfer-settings.json");
    internal static ReceivePreferences Load(string? path=null){
        try{
            var saved=JsonSerializer.Deserialize<ReceivePreferences>(File.ReadAllText(path??SettingsFile));
            if(saved!=null&&ReceiveFiles.SafeDirectory(saved.Folder,false))return saved;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException){}
        return new(DefaultFolder,true);
    }
    internal void Save(string? path=null){
        if(!ReceiveFiles.SafeDirectory(Folder,false))throw new IOException("Invalid receive folder");
        var target=path??SettingsFile;Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        string temporary=target+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temporary,JsonSerializer.Serialize(this));File.Move(temporary,target,true);}
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
}

internal static class ReceiveFiles
{
    static readonly HashSet<string> Reserved=new(StringComparer.OrdinalIgnoreCase){"CON","PRN","AUX","NUL","COM1","COM2","COM3","COM4","COM5","COM6","COM7","COM8","COM9","LPT1","LPT2","LPT3","LPT4","LPT5","LPT6","LPT7","LPT8","LPT9","CLOCK$"};
    internal static string SafeName(string? value){
        if(string.IsNullOrWhiteSpace(value))return "received.bin";
        try{
            var name=value.Normalize(NormalizationForm.FormC).Trim();
            if(name.Length>140||name is "." or ".."||name.EndsWith(".")||name.EndsWith(" ")||
               name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.Contains('/')||name.Contains('\\')||name.Contains(':')||
               name.Any(c=>char.IsControl(c)||c is '\u202a' or '\u202b' or '\u202c' or '\u202d' or '\u202e' or '\u2066' or '\u2067' or '\u2068' or '\u2069')||
               Reserved.Contains(name.Split('.')[0].TrimEnd()))return "received.bin";
            return name;
        }catch(ArgumentException){return "received.bin";}
    }
    internal static string HeaderName(string? encoded){
        if(string.IsNullOrWhiteSpace(encoded)||encoded.Length>1800)return "received.bin";
        try{return SafeName(Uri.UnescapeDataString(encoded));}catch(UriFormatException){return "received.bin";}
    }
    // A remote filename is never a path. Reject network locations and every
    // existing reparse-point ancestor before allowing a user-selected folder.
    internal static bool SafeDirectory(string? folder,bool mustExist){
        try{
            if(string.IsNullOrWhiteSpace(folder)||!Path.IsPathFullyQualified(folder)||folder.StartsWith(@"\\",StringComparison.Ordinal))return false;
            var full=Path.GetFullPath(folder);var root=Path.GetPathRoot(full)!;
            if(new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable))return false;
            if(mustExist&&!Directory.Exists(full))return false;
            for(var current=full;current!=null;current=Path.GetDirectoryName(current)){
                if(File.Exists(current))return false;
                if(Directory.Exists(current)&&(File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)return false;
                if(current.Equals(root,StringComparison.OrdinalIgnoreCase))break;
            }
            return true;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){return false;}
    }
    internal static bool SafeTarget(string target){
        try{
            return Path.IsPathFullyQualified(target)&&!File.Exists(target)&&!Directory.Exists(target)&&
                SafeDirectory(Path.GetDirectoryName(target),true)&&SafeName(Path.GetFileName(target))==Path.GetFileName(target);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){return false;}
    }
    internal static string? NextPath(string folder,string name){
        if(!SafeDirectory(folder,false))return null;
        Directory.CreateDirectory(folder);
        if(!SafeDirectory(folder,true))return null;
        name=SafeName(name);
        string stem=Path.GetFileNameWithoutExtension(name),ext=Path.GetExtension(name);
        for(int i=0;i<1000;i++){
            string target=Path.Combine(folder,i==0?name:stem+" ("+i+")"+ext);
            if(SafeTarget(target))return target;
        }
        return null;
    }
    internal static async Task<long> Copy(Stream source,Stream target,long total,Action<long>? report,CancellationToken cancel){
        byte[] buffer=new byte[65536];long count=0;int n;long previous=-1;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        while((n=await source.ReadAsync(buffer.AsMemory(0,buffer.Length),cancel))!=0){
            count+=n;if(count>total)throw new IOException("Incoming file exceeds advertised size");
            await target.WriteAsync(buffer.AsMemory(0,n),cancel);
            if(count==total||previous<0||clock.ElapsedMilliseconds>=125){report?.Invoke(count);previous=count;clock.Restart();}
        }
        if(count!=total)throw new IOException("Incomplete incoming file");
        return count;
    }
}

// Transparent seekable stream: preserve the framework's ordinary HTTP Range
// handling and report bytes actually read, never declare partial ranges complete.
internal sealed class ProgressReadStream:Stream
{
    readonly Stream inner;readonly string name;readonly Action<TransferUpdate> report;
    long sent;long last;bool disposed;readonly long size;
    internal ProgressReadStream(Stream source,string name,Action<TransferUpdate> callback){inner=source;this.name=name;report=callback;size=source.Length;report(new("send",name,0,size,"transfer"));}
    void Count(int n){if(n<=0)return;sent+=n;long now=Environment.TickCount64;if(sent>=size||now-last>=125){last=now;report(new("send",name,Math.Min(sent,size),size,"transfer"));}}
    public override bool CanRead=>inner.CanRead;public override bool CanSeek=>inner.CanSeek;public override bool CanWrite=>false;
    public override long Length=>inner.Length;public override long Position{get=>inner.Position;set=>inner.Position=value;}
    public override int Read(byte[] buffer,int offset,int count){int n=inner.Read(buffer,offset,count);Count(n);return n;}
    public override int Read(Span<byte> buffer){int n=inner.Read(buffer);Count(n);return n;}
    public override async Task<int> ReadAsync(byte[] buffer,int offset,int count,CancellationToken token){int n=await inner.ReadAsync(buffer.AsMemory(offset,count),token);Count(n);return n;}
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken token=default){int n=await inner.ReadAsync(buffer,token);Count(n);return n;}
    public override long Seek(long offset,SeekOrigin origin)=>inner.Seek(offset,origin);
    public override void Flush()=>throw new NotSupportedException();
    public override void SetLength(long value)=>throw new NotSupportedException();
    public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
    protected override void Dispose(bool disposing){if(disposing&&!disposed){disposed=true;inner.Dispose();report(new("send",name,Math.Min(sent,size),size,sent==size?"sent":"partial"));}base.Dispose(disposing);}
}
