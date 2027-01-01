using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace H.Core;

// Identity is checked on the opened handle, not just a path and guessed size.
// Reparse points, network/virtual disks, alternate data streams, hard links and
// nonordinary files are not eligible for remote transfer or recycle.
public static class DownloadCenterFile
{
    [StructLayout(LayoutKind.Sequential)]
    struct FileInfoNative
    {
        public uint Attributes;public System.Runtime.InteropServices.ComTypes.FILETIME Created,Accessed,Written;
        public uint Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;
    }
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetFileInformationByHandle(SafeFileHandle file,out FileInfoNative info);
    static long FileTime(System.Runtime.InteropServices.ComTypes.FILETIME f)=>
        DateTime.FromFileTimeUtc(((long)(uint)f.dwHighDateTime<<32)|(uint)f.dwLowDateTime).Ticks;
    static string Identity(FileInfoNative i)=>$"{i.Volume:X8}:{i.IndexHigh:X8}{i.IndexLow:X8}";
    static bool Local(string path)
    {
        if(!Path.IsPathFullyQualified(path)||path.StartsWith(@"\\",StringComparison.Ordinal)||path.Length>1024||
            !string.Equals(path,Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase))return false;
        string root=Path.GetPathRoot(path)!;
        if(root.Length!=3||new DriveInfo(root).DriveType!=DriveType.Fixed||path[root.Length..].Contains(':'))return false;
        if((File.GetAttributes(path)&(FileAttributes.ReparsePoint|FileAttributes.Directory|FileAttributes.Device))!=0)return false;
        for(var dir=Path.GetDirectoryName(path);dir!=null&&!dir.Equals(root,StringComparison.OrdinalIgnoreCase);dir=Path.GetDirectoryName(dir))
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return false;
        return true;
    }
    static FileStream? Open(string path)
    {
        if(!Local(path))return null;
        return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.Asynchronous|FileOptions.RandomAccess);
    }
    public static DownloadCenterEntry? Describe(DownloadCenterEntry row,string path)
    {
        try{
            if(!ManagedDownloadPipe.ValidName(row.Name)||!Path.GetFileName(path).Equals(row.Name,StringComparison.Ordinal))return null;
            using var file=Open(path);
            if(file==null||file.Length!=row.Size||row.Size!=row.Received||
                !GetFileInformationByHandle(file.SafeFileHandle,out var i)||
                (i.Attributes & ((uint)FileAttributes.ReparsePoint|(uint)FileAttributes.Device|(uint)FileAttributes.Directory))!=0||i.Links!=1)return null;
            return row with{LocalPath=path,Identity=Identity(i),LastWriteTicks=FileTime(i.Written),CreationTicks=FileTime(i.Created),CanDelete=true};
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){return null;}
    }
    public static FileStream? OpenVerified(DownloadCenterEntry row)
    {
        if(row.State!="completed"||string.IsNullOrEmpty(row.LocalPath)||string.IsNullOrEmpty(row.Identity))return null;
        try{
            if(!Path.GetFileName(row.LocalPath).Equals(row.Name,StringComparison.Ordinal))return null;
            var file=Open(row.LocalPath);
            if(file==null)return null;
            try{
                if(file.Length==row.Size&&row.Received==row.Size&&GetFileInformationByHandle(file.SafeFileHandle,out var i)&&
                    i.Links==1&&Identity(i)==row.Identity&&FileTime(i.Written)==row.LastWriteTicks&&FileTime(i.Created)==row.CreationTicks&&
                    (i.Attributes & ((uint)FileAttributes.ReparsePoint|(uint)FileAttributes.Device|(uint)FileAttributes.Directory))==0)return file;
            }catch{file.Dispose();throw;}
            file.Dispose();
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){}
        return null;
    }
    public static bool Same(DownloadCenterEntry a,DownloadCenterEntry b)=>a.Key==b.Key&&a.State=="completed"&&b.State=="completed"&&
        a.Name==b.Name&&a.Size==b.Size&&a.Received==b.Received&&a.Identity!=null&&a.Identity==b.Identity&&
        a.LastWriteTicks==b.LastWriteTicks&&a.CreationTicks==b.CreationTicks&&
        string.Equals(a.LocalPath,b.LocalPath,StringComparison.OrdinalIgnoreCase);
    // Remote rename accepts a single filename, never a path or extension change.
    public static bool ValidRename(string original,string? name)
    {
        if(!ManagedDownloadPipe.ValidName(name)||name!.Length>160||name!=name.Trim()||name.StartsWith('.')||
            name.Any(ch=>char.GetUnicodeCategory(ch)==System.Globalization.UnicodeCategory.Format&&ch!='\u200c')||
            !string.Equals(Path.GetExtension(original),Path.GetExtension(name),StringComparison.Ordinal))return false;
        string device=name.Split('.')[0].TrimEnd(' ','.').ToUpperInvariant();
        return device is not ("CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" or
            "COM1" or "COM2" or "COM3" or "COM4" or "COM5" or "COM6" or "COM7" or "COM8" or "COM9" or
            "LPT1" or "LPT2" or "LPT3" or "LPT4" or "LPT5" or "LPT6" or "LPT7" or "LPT8" or "LPT9" or
            "COM¹" or "COM²" or "COM³" or "LPT¹" or "LPT²" or "LPT³");
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool SetFileInformationByHandle(SafeFileHandle file,int informationClass,IntPtr info,uint size);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern uint GetFinalPathNameByHandleW(SafeFileHandle file,System.Text.StringBuilder path,uint size,uint flags);
    static bool ExactPath(SafeFileHandle handle,string path)
    {
        var buffer=new System.Text.StringBuilder(2048);
        uint n=GetFinalPathNameByHandleW(handle,buffer,(uint)buffer.Capacity,0);
        return n>0&&n<buffer.Capacity&&string.Equals(buffer.ToString(),@"\\?\"+path,StringComparison.OrdinalIgnoreCase);
    }
    static bool VerifiedHandle(SafeFileHandle file,DownloadCenterEntry row)
    {
        return !file.IsInvalid&&GetFileInformationByHandle(file,out var i)&&i.Links==1&&
            Identity(i)==row.Identity&&FileTime(i.Written)==row.LastWriteTicks&&FileTime(i.Created)==row.CreationTicks&&
            (((long)i.SizeHigh<<32)|i.SizeLow)==row.Size&&row.Received==row.Size&&
            (i.Attributes&((uint)FileAttributes.ReparsePoint|(uint)FileAttributes.Device|(uint)FileAttributes.Directory))==0;
    }
    // Windows rename by verified file handle. Pin every destination ancestor
    // against replacement/deletion; ReplaceIfExists=FALSE, no fallback.
    public static string? RenameVerified(DownloadCenterEntry row,string name,out DownloadCenterEntry? renamed)
    {
        renamed=null;
        if(row.State!="completed"||row.LocalPath==null||row.Identity==null||!ValidRename(row.Name,name))return "invalid-name";
        if(string.Equals(row.Name,name,StringComparison.OrdinalIgnoreCase))return "same-name";
        var ancestors=new System.Collections.Generic.List<SafeFileHandle>();
        try{
            if(!File.Exists(row.LocalPath)||!Local(row.LocalPath)||!Path.GetFileName(row.LocalPath).Equals(row.Name,StringComparison.Ordinal))return "stale-row";
            string folder=Path.GetDirectoryName(row.LocalPath)!;
            string target=Path.Combine(folder,name);
            if(target.Length>1024||File.Exists(target)||Directory.Exists(target))return "name-conflict";
            // Keep every ancestor open without delete sharing so the verified
            // absolute target cannot be redirected by a parent-directory swap.
            for(string? directory=folder;directory!=null;directory=Path.GetDirectoryName(directory)){
                var parent=CreateFileW(directory,0x80,3,IntPtr.Zero,3,0x02000000|0x00200000,IntPtr.Zero);
                if(parent.IsInvalid||!ExactPath(parent,directory)||!GetFileInformationByHandle(parent,out var dir)||
                    (dir.Attributes&(uint)FileAttributes.ReparsePoint)!=0||(dir.Attributes&(uint)FileAttributes.Directory)==0){parent.Dispose();return "stale-row";}
                ancestors.Add(parent);
            }
            // DELETE | FILE_READ_ATTRIBUTES, no write/delete sharing.
            using var source=CreateFileW(row.LocalPath,0x10000|0x80,1,IntPtr.Zero,3,0x00200000,IntPtr.Zero);
            if(source.IsInvalid||!ExactPath(source,row.LocalPath)||!VerifiedHandle(source,row))return "stale-row";
            // Win32 FILE_RENAME_INFO with RootDirectory NULL accepts an absolute
            // path; some Windows builds reject non-null same-parent handles.
            byte[] bytes=System.Text.Encoding.Unicode.GetBytes(target);
            int rootOffset=IntPtr.Size==8?8:4,lengthOffset=rootOffset+IntPtr.Size,nameOffset=lengthOffset+4;
            int size=nameOffset+bytes.Length+2;
            IntPtr data=Marshal.AllocHGlobal(size);
            try{
                Marshal.Copy(new byte[size],0,data,size);
                Marshal.WriteInt32(data,lengthOffset,bytes.Length);
                Marshal.Copy(bytes,0,data+nameOffset,bytes.Length);
                if(!SetFileInformationByHandle(source,3,data,(uint)size)){
                    int error=Marshal.GetLastWin32Error();return error is 80 or 183?"name-conflict":"rename-failed";
                }
            }finally{Marshal.FreeHGlobal(data);}
            if(!GetFileInformationByHandle(source,out var after)||Identity(after)!=row.Identity||
                !ExactPath(source,target))return "rename-recovery";
            renamed=row with{Name=name,LocalPath=target,LastWriteTicks=FileTime(after.Written),CreationTicks=FileTime(after.Created)};
            return null;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){return "rename-failed";}
        finally{foreach(var directory in ancestors)directory.Dispose();}
    }
    public static string? MediaType(string name)=>Path.GetExtension(name).ToLowerInvariant() switch{
        ".mp3"=>"audio/mpeg",".wav"=>"audio/wav",".flac"=>"audio/flac",".ogg" or ".oga"=>"audio/ogg",
        ".m4a" or ".m4b"=>"audio/mp4",".aac"=>"audio/aac",".mp4" or ".m4v"=>"video/mp4",
        ".webm"=>"video/webm",".3gp"=>"video/3gpp",".mov"=>"video/quicktime",_=>null};
}
