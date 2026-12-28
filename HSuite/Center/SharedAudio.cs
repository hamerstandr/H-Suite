using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace H.Center;

// The selection is opened read-only once (one file, one session). Range streams
// have independent positions and read only this same handle, not a path supplied by a phone.
internal sealed class SharedAudio : IDisposable
{
    internal const long Limit=256L*1024*1024;
    readonly FileStream file;
    public string Name { get; }
    public string ContentType { get; }
    public long Length { get; }
    SharedAudio(FileStream opened,string name,string type){
        file=opened;Name=name;ContentType=type;Length=opened.Length;
    }
    internal static string? Mime(string path)=>Path.GetExtension(path).ToLowerInvariant() switch {
        ".mp3"=>"audio/mpeg", ".wav"=>"audio/wav", ".flac"=>"audio/flac", ".ogg" or ".oga"=>"audio/ogg",
        ".m4a" or ".m4b"=>"audio/mp4", ".aac"=>"audio/aac", _=>null
    };
    public static SharedAudio Select(string path){
        if(!Path.IsPathFullyQualified(path))throw new IOException("Choose a local audio file.");
        path=Path.GetFullPath(path);
        string? type=Mime(path);
        if(type==null || path.StartsWith(@"\\",StringComparison.Ordinal) ||
            new DriveInfo(Path.GetPathRoot(path)!).DriveType is not (DriveType.Fixed or DriveType.Removable) ||
            (File.GetAttributes(path)&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)
            throw new IOException("Choose an ordinary local MP3, WAV, FLAC, OGG, M4A or AAC file.");
        var opened=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.Asynchronous|FileOptions.RandomAccess);
        try{
            if(opened.Length<=0 || opened.Length>Limit)throw new IOException("Audio file is empty or larger than 256 MiB.");
            return new SharedAudio(opened,Path.GetFileName(path),type);
        }catch{opened.Dispose();throw;}
    }
    public Stream OpenRange()=>new RangeReader(file.SafeFileHandle,Length);
    public void Dispose()=>file.Dispose();

    sealed class RangeReader(SafeFileHandle handle,long size) : Stream
    {
        long offset;bool disposed;
        void Check(){if(disposed)throw new ObjectDisposedException(nameof(RangeReader));}
        public override bool CanRead=>!disposed;
        public override bool CanSeek=>!disposed;
        public override bool CanWrite=>false;
        public override long Length{get{Check();return size;}}
        public override long Position{get{Check();return offset;}set{Check();if(value<0)throw new ArgumentOutOfRangeException(nameof(value));offset=value;}}
        public override long Seek(long n,SeekOrigin origin){
            Position=origin switch{SeekOrigin.Begin=>n,SeekOrigin.Current=>checked(offset+n),SeekOrigin.End=>checked(size+n),_=>throw new ArgumentException(nameof(origin))};return offset;
        }
        int Bound(int requested)=>(int)Math.Min(requested,Math.Max(0,size-offset));
        public override int Read(byte[] buffer,int start,int count)=>Read(buffer.AsSpan(start,count));
        public override int Read(Span<byte> buffer){Check();int n=Bound(buffer.Length);if(n==0)return 0;int got=RandomAccess.Read(handle,buffer[..n],offset);offset+=got;return got;}
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken cancel=default){
            Check();int n=Bound(buffer.Length);if(n==0)return 0;int got=await RandomAccess.ReadAsync(handle,buffer[..n],offset,cancel).ConfigureAwait(false);offset+=got;return got;
        }
        public override Task<int> ReadAsync(byte[] buffer,int start,int count,CancellationToken cancel)=>ReadAsync(buffer.AsMemory(start,count),cancel).AsTask();
        protected override void Dispose(bool disposing){disposed=true;base.Dispose(disposing);}
        public override void Flush(){Check();}
        public override void SetLength(long value)=>throw new NotSupportedException();
        public override void Write(byte[] buffer,int start,int count)=>throw new NotSupportedException();
    }
}