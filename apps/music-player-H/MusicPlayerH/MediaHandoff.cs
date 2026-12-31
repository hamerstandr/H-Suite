using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
namespace MusicPlayerH;

// Local explicit selection only; no URLs, file discovery, or execution.
internal static class MediaHandoff
{
    internal static readonly string[] Extensions = { ".mp3",".wav",".flac",".aac",".ogg",".oga",".opus",".wma",".m4a",".m4b",".aiff",".aif",".alac",".ape",".wv",".amr",".ac3",".eac3",".dts",".mp2",".mp4",".avi",".mkv",".mov",".wmv",".flv",".webm",".mpg",".mpeg",".m4v",".ts",".m2ts",".3gp",".ogv" };
    internal static readonly string[] VideoExtensions={".mp4",".avi",".mkv",".mov",".wmv",".flv",".webm",".mpg",".mpeg",".m4v",".ts",".m2ts",".3gp",".ogv"};
    internal static string Filter => string.Join(";", Extensions.Select(x=>"*"+x));
    internal static bool IsMedia(string file) => Extensions.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase);
    internal static bool TryLocal(string file, out string path)
    {
        path="";
        try
        {
            if(string.IsNullOrWhiteSpace(file) || !Path.IsPathFullyQualified(file) || file.StartsWith(@"\\",StringComparison.Ordinal) || file.Length<4 || !char.IsAsciiLetter(file[0]) || file[1]!=':' || file[2]!='\\' || file.AsSpan(2).Contains(':')) return false;
            var full=Path.GetFullPath(file);
            if(!IsMedia(full) || !IsDirectLocal(full)) return false;
            path=full;
            return true;
        }
        catch(ArgumentException) { return false; }
        catch(IOException) { return false; }
        catch(UnauthorizedAccessException) { return false; }
    }
    // Check the volume and every ancestor before touching the selected leaf.
    internal static bool IsDirectLocal(string full)
    {
        try
        {
            string? root=Path.GetPathRoot(full);
            if(root==null || root.Length!=3 || !char.IsAsciiLetter(root[0]) || root[1]!=':' || root[2]!='\\')return false;
            var drive=new DriveInfo(root);
            if(drive.DriveType is DriveType.Network or DriveType.NoRootDirectory or DriveType.Unknown)return false;
            if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)return false;
            var parts=full[root.Length..].Split(Path.DirectorySeparatorChar,StringSplitOptions.RemoveEmptyEntries);
            string cursor=root;
            foreach(var part in parts)
            {
                cursor=Path.Combine(cursor,part);
                if((File.GetAttributes(cursor)&FileAttributes.ReparsePoint)!=0)return false;
            }
            return File.Exists(full);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){return false;}
    }
    static string Name => "HSuite.MediaHandoff.v1."+WindowsIdentity.GetCurrent().User!.Value+"."+System.Diagnostics.Process.GetCurrentProcess().SessionId;
    internal static async Task<bool> SendAsync(string path)
    {
        if(!TryLocal(path,out var full))return false;
        using var limit=new CancellationTokenSource(8000);
        try
        {
            using var pipe=new NamedPipeClientStream(".",Name,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly,TokenImpersonationLevel.Identification);
            // A second launch may arrive before the first player has created its pipe.
            // Wait only for the initial connection; never resend an ambiguously delivered request.
            await pipe.ConnectAsync(6500,limit.Token);
            var bytes=Encoding.UTF8.GetBytes(full);
            if(bytes.Length>8192)return false;
            byte[] count=new byte[4];BinaryPrimitives.WriteInt32LittleEndian(count,bytes.Length);
            await pipe.WriteAsync(count,limit.Token);await pipe.WriteAsync(bytes,limit.Token);
            await pipe.ReadExactlyAsync(count.AsMemory(0,1),limit.Token); return count[0]==1;
        }
        catch(Exception e) when(e is IOException or OperationCanceledException or TimeoutException or UnauthorizedAccessException){return false;}
    }
    internal static async Task ListenAsync(Action<string> offer,CancellationToken stop)
    {
        while(!stop.IsCancellationRequested)
        {
            try
            {
                using var pipe=new NamedPipeServerStream(Name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(stop);
                using var limit=CancellationTokenSource.CreateLinkedTokenSource(stop);limit.CancelAfter(2000);
                byte[] count=new byte[4];await pipe.ReadExactlyAsync(count,limit.Token);
                int n=BinaryPrimitives.ReadInt32LittleEndian(count);
                if(n is <1 or >8192)continue;
                byte[] bytes=new byte[n];await pipe.ReadExactlyAsync(bytes,limit.Token);
                var accepted=TryLocal(Encoding.UTF8.GetString(bytes),out var full);
                await pipe.WriteAsync(new byte[]{(byte)(accepted?1:0)},limit.Token);
                if(accepted && !stop.IsCancellationRequested)offer(full);
            }
            catch(OperationCanceledException) when(stop.IsCancellationRequested){return;}
            catch(Exception e) when(e is IOException or OperationCanceledException or UnauthorizedAccessException)
            {try{await Task.Delay(350,stop);}catch(OperationCanceledException){return;}}
        }
    }
}
