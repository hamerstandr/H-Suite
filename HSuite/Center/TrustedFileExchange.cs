using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using H.Core;
using Microsoft.Win32.SafeHandles;

namespace H.Center;

// The phone never supplies a PC path. Only files deliberately placed in these
// two app-owned directories are eligible; no remote delete or directory traversal.
internal sealed class TrustedFileExchange
{
    const long Limit=268435456;
    internal static string Root=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite","TrustedExchange");
    internal static string Inbox=>Path.Combine(Root,"Inbox");
    internal static string Outbox=>Path.Combine(Root,"Outbox");
    readonly string inbox,outbox;
    readonly object gate=new();
    Dictionary<int,DownloadCenterEntry> selected=new();
    internal TrustedFileExchange():this(Inbox,Outbox){}
    internal TrustedFileExchange(string inbox,string outbox){this.inbox=inbox;this.outbox=outbox;}
    internal static bool Allowed(ReconnectGrant? grant,string? device,bool active)
        =>active&&grant is {FullFilesApproved:true}&&device!=null&&device==grant.Device;
    internal static ReconnectGrant? ChangeMode(ReconnectGrant? grant,bool full,bool approved,bool network)
        =>grant!=null&&approved&&(!full||network)?grant with{FullFilesApproved=full,Generation=Guid.NewGuid().ToString("N")}:null;
    internal static bool Prepare(){
        try{
            if(!ReceiveFiles.SafeDirectory(Inbox,false)||!ReceiveFiles.SafeDirectory(Outbox,false))return false;
            Directory.CreateDirectory(Inbox);Directory.CreateDirectory(Outbox);
            using var left=Pin(Inbox);using var right=Pin(Outbox);
            return left!=null&&right!=null;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){return false;}
    }
    // Strict basename validation includes Windows reserved devices, both
    // ASCII and superscript forms, and rejects hidden/staging names.
    internal static bool ValidName(string? name)=>name!=null&&name.Length>0&&name.Length<=140&&
        ReceiveFiles.SafeName(name)==name&&DownloadCenterFile.ValidRename(name,name)&&
        !name.EndsWith(".part",StringComparison.OrdinalIgnoreCase);
    internal sealed record Item(int Id,string Name,long Size);
    internal Item[] List(Func<bool> valid){
        lock(gate){
            selected.Clear();
            using var pin=Pin(outbox);
            if(pin==null||!valid())return Array.Empty<Item>();
            var list=new List<Item>();
            try{
                foreach(string path in Directory.EnumerateFiles(outbox).Take(512)){
                    if(!valid()||list.Count>=80)break;
                    string name=Path.GetFileName(path);
                    if(!ValidName(name))continue;
                    try{
                        var info=new FileInfo(path);long size=info.Length;if(size<=0||size>Limit)continue;
                        var row=DownloadCenterFile.Describe(new(Guid.NewGuid(),name,size,size,"completed",false),path);
                        if(row==null)continue;
                        int id;do{id=RandomNumberGenerator.GetInt32(1,int.MaxValue);}while(selected.ContainsKey(id));
                        selected.Add(id,row);list.Add(new(id,name,size));
                    }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){}
                }
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){selected.Clear();return Array.Empty<Item>();}
            if(!valid()){selected.Clear();return Array.Empty<Item>();}
            return list.ToArray();
        }
    }
    internal Stream? Open(int id,Func<bool> valid){
        lock(gate){
            if(!valid()||!selected.TryGetValue(id,out var row)||Path.GetDirectoryName(row.LocalPath)!=outbox)return null;
            var pin=Pin(outbox);if(pin==null)return null;
            try{
                var source=DownloadCenterFile.OpenVerified(row);
                if(source==null||!valid()){source?.Dispose();return null;}
                // Verify path on actual handle, not just the directory name.
                if(!Exact(source.SafeFileHandle,row.LocalPath!)){source.Dispose();return null;}
                var result=new GuardedSource(source,pin,valid);pin=null;return result;
            }finally{pin?.Dispose();}
        }
    }
    internal async Task<bool> Receive(string name,long length,Stream body,Func<bool> valid,Action<long>? progress,CancellationToken cancellation){
        if(!ValidName(name)||length<=0||length>Limit||!valid())return false;
        using var pin=Pin(inbox);if(pin==null)return false;
        string target=Path.Combine(inbox,name),temporary=Path.Combine(inbox,Guid.NewGuid().ToString("N")+".part");
        if(File.Exists(target)||Directory.Exists(target))return false;
        SafeFileHandle? handle=null;bool renamed=false;
        try{
            // CREATE_NEW, no sharing, write+delete on this new staging file.
            handle=CreateFileW(temporary,0x40000000|0x10000|0x80,0,IntPtr.Zero,1,0x00200000|0x40000000,IntPtr.Zero);
            if(handle.IsInvalid||!Exact(handle,temporary))return false;
            await using(var stream=new FileStream(handle,FileAccess.Write,65536,true)){
                try{
                    await ReceiveFiles.Copy(body,stream,length,bytes=>{if(!valid())throw new OperationCanceledException();progress?.Invoke(bytes);},cancellation);
                    await stream.FlushAsync(cancellation);stream.Flush(true);
                    if(!valid()||cancellation.IsCancellationRequested||!Exact(handle,temporary))return false;
                    renamed=Rename(handle,target);
                    return renamed&&Exact(handle,target);
                }finally{if(!renamed)DiscardTemporary(handle,temporary);}
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or OperationCanceledException or ArgumentException){return false;}
        finally{handle?.Dispose();}
    }
    static bool Rename(SafeFileHandle handle,string target){
        byte[] bytes=Encoding.Unicode.GetBytes(target);
        int rootOffset=IntPtr.Size==8?8:4,lengthOffset=rootOffset+IntPtr.Size,nameOffset=lengthOffset+4,size=nameOffset+bytes.Length+2;
        IntPtr data=Marshal.AllocHGlobal(size);
        try{Marshal.Copy(new byte[size],0,data,size);Marshal.WriteInt32(data,lengthOffset,bytes.Length);Marshal.Copy(bytes,0,data+nameOffset,bytes.Length);
            return SetFileInformationByHandle(handle,3,data,(uint)size);
        }finally{Marshal.FreeHGlobal(data);}
    }
    static void DiscardTemporary(SafeFileHandle handle,string temporary){
        // Only the exact newly created staging handle can be removed. Never
        // delete a named existing file or fall back to path deletion.
        if(!Exact(handle,temporary))return;
        IntPtr data=Marshal.AllocHGlobal(1);
        try{Marshal.WriteByte(data,1);SetFileInformationByHandle(handle,4,data,1);}finally{Marshal.FreeHGlobal(data);}
    }
    sealed class Pins:IDisposable{
        internal readonly List<SafeFileHandle> Handles=new();
        public void Dispose(){foreach(var h in Handles)h.Dispose();}
    }
    static Pins? Pin(string path){
        var pins=new Pins();
        try{
            if(!ReceiveFiles.SafeDirectory(path,true)||new DriveInfo(Path.GetPathRoot(path)!).DriveType!=DriveType.Fixed)return null;
            for(string? dir=path;dir!=null;dir=Path.GetDirectoryName(dir)){
                var h=CreateFileW(dir,0x80,3,IntPtr.Zero,3,0x02000000|0x00200000,IntPtr.Zero);
                if(h.IsInvalid||!Exact(h,dir)||!GetFileInformationByHandle(h,out var info)||
                    (info.Attributes&0x400)!=0||(info.Attributes&0x10)==0){h.Dispose();return null;}
                pins.Handles.Add(h);
            }
            var result=pins;pins=null!;return result;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){return null;}
        finally{pins?.Dispose();}
    }
    static bool Exact(SafeFileHandle h,string path){
        if(h.IsInvalid)return false;
        var buffer=new StringBuilder(2048);uint n=GetFinalPathNameByHandleW(h,buffer,(uint)buffer.Capacity,0);
        return n>0&&n<buffer.Capacity&&string.Equals(buffer.ToString(),@"\\?\"+path,StringComparison.OrdinalIgnoreCase);
    }
    [StructLayout(LayoutKind.Sequential)]struct NativeInfo{
        public uint Attributes;public System.Runtime.InteropServices.ComTypes.FILETIME Created,Accessed,Written;
        public uint Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetFileInformationByHandle(SafeFileHandle file,out NativeInfo info);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern uint GetFinalPathNameByHandleW(SafeFileHandle file,StringBuilder path,uint size,uint flags);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetFileInformationByHandle(SafeFileHandle file,int informationClass,IntPtr info,uint size);
    sealed class GuardedSource:Stream{
        readonly Stream inner;readonly IDisposable pin;readonly Func<bool> valid;
        internal GuardedSource(Stream inner,IDisposable pin,Func<bool> valid){this.inner=inner;this.pin=pin;this.valid=valid;}
        void Check(){if(!valid())throw new IOException("Trust expired");}
        public override bool CanRead=>true;public override bool CanSeek=>false;public override bool CanWrite=>false;
        public override long Length=>inner.Length;public override long Position{get=>inner.Position;set=>throw new NotSupportedException();}
        public override int Read(byte[] b,int o,int c){Check();return inner.Read(b,o,c);}
        public override async ValueTask<int> ReadAsync(Memory<byte> b,CancellationToken ct=default){Check();return await inner.ReadAsync(b,ct);}
        public override long Seek(long o,SeekOrigin s)=>throw new NotSupportedException();
        public override void SetLength(long l)=>throw new NotSupportedException();
        public override void Write(byte[] b,int o,int c)=>throw new NotSupportedException();
        public override void Flush()=>throw new NotSupportedException();
        protected override void Dispose(bool d){if(d){inner.Dispose();pin.Dispose();}base.Dispose(d);}
    }
}